// The three WEB-15 proofs (05-architecture.md), run against the Next.js standalone server:
// cookies pass both ways unchanged, a multipart upload of the largest allowed size (5 MB of file,
// 04-security.md SEC-44) arrives byte for byte, and a ProblemDetails body arrives intact.
// It starts a small echo server in place of the API and the standalone server in front of it.
//   pnpm --filter web build && node scripts/proxy-proof.mjs
import { spawn } from "node:child_process";
import { createHash, randomBytes } from "node:crypto";
import { existsSync } from "node:fs";
import { createServer } from "node:http";
import { join } from "node:path";
import { repoRoot } from "./lib/proc.mjs";

const apiPort = 18080;
const webPort = 13000;
const web = `http://127.0.0.1:${webPort}`;
const sha256 = (bytes) => createHash("sha256").update(bytes).digest("hex");

const setCookies = [
  "tenure_session=abc123; Path=/; HttpOnly; Secure; SameSite=Lax",
  "tenure_hint=1; Path=/; Max-Age=3600; SameSite=Strict",
];
const problem = JSON.stringify({
  type: "https://tenure.example.org/problems/validation",
  title: "One or more fields are invalid.",
  status: 422,
  detail: "Check the highlighted fields.",
  code: "common.validation_failed",
  traceId: "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01",
  errors: { startDate: ["leave.start_after_end"], "items[0].amount": ["common.required"] },
});

// Stands in for the API: echoes what arrived, so each proof compares both ends.
const api = createServer((request, response) => {
  const chunks = [];
  request.on("data", (chunk) => chunks.push(chunk));
  request.on("end", () => {
    const body = Buffer.concat(chunks);
    if (request.url === "/api/v1/proof/cookies") {
      response.setHeader("Set-Cookie", setCookies);
      response.setHeader("Content-Type", "application/json");
      response.end(JSON.stringify({ cookie: request.headers.cookie ?? null }));
    } else if (request.url === "/api/v1/proof/upload") {
      response.setHeader("Content-Type", "application/json");
      response.end(
        JSON.stringify({
          contentType: request.headers["content-type"],
          length: body.length,
          sha256: sha256(body),
        }),
      );
    } else if (request.url === "/api/v1/proof/problem?draft=true") {
      response.statusCode = 422;
      response.setHeader("Content-Type", "application/problem+json");
      response.end(problem);
    } else {
      response.statusCode = 404;
      response.end();
    }
  });
});
await new Promise((resolve) => api.listen(apiPort, "127.0.0.1", resolve));

const serverFile = join(repoRoot, "apps", "web", ".next", "standalone", "apps", "web", "server.js");
if (!existsSync(serverFile)) {
  console.error("proxy-proof: build the web app first (pnpm --filter web build).");
  process.exit(1);
}
const server = spawn(process.execPath, [serverFile], {
  env: {
    ...process.env,
    PORT: String(webPort),
    HOSTNAME: "127.0.0.1",
    API_INTERNAL_URL: `http://127.0.0.1:${apiPort}`,
  },
  stdio: "ignore",
});

async function waitForWeb() {
  for (let attempt = 0; attempt < 100; attempt += 1) {
    try {
      if ((await fetch(`${web}/health`)).ok) return;
    } catch {
      // not listening yet
    }
    await new Promise((resolve) => setTimeout(resolve, 200));
  }
  throw new Error("the standalone server did not start");
}

const results = [];
function record(name, passed, detail) {
  results.push({ name, passed });
  console.log(`${passed ? "✔" : "✖"} ${name}: ${detail}`);
}

try {
  await waitForWeb();

  // 1. Cookies: the Cookie header reaches the API unchanged; every Set-Cookie comes back unchanged.
  const cookie = "tenure_session=abc123; tenure_hint=1";
  const cookieResponse = await fetch(`${web}/api/v1/proof/cookies`, { headers: { cookie } });
  const seen = await cookieResponse.json();
  const returned = cookieResponse.headers.getSetCookie();
  record(
    "cookies",
    seen.cookie === cookie && JSON.stringify(returned) === JSON.stringify(setCookies),
    `Cookie seen by the API ${JSON.stringify(seen.cookie)}; Set-Cookie returned ${JSON.stringify(returned)}`,
  );

  // 2. Upload: a 5 MB file in a multipart body arrives byte for byte with its boundary.
  const file = randomBytes(5 * 1024 * 1024);
  const form = new FormData();
  form.append("description", "Largest allowed upload");
  form.append("file", new Blob([file], { type: "application/pdf" }), "scan.pdf");
  const encoded = new Request("http://localhost/", { method: "POST", body: form });
  const contentType = encoded.headers.get("content-type");
  const bytes = Buffer.from(await encoded.arrayBuffer());
  const uploadStart = performance.now();
  const uploadResponse = await fetch(`${web}/api/v1/proof/upload`, {
    method: "POST",
    headers: { "content-type": contentType },
    body: bytes,
  });
  const upload = await uploadResponse.json();
  record(
    "upload",
    uploadResponse.status === 200 &&
      upload.length === bytes.length &&
      upload.sha256 === sha256(bytes) &&
      upload.contentType === contentType,
    `${bytes.length} bytes sent (file ${file.length}), ${upload.length} received, SHA-256 ${
      upload.sha256 === sha256(bytes) ? "equal" : "different"
    }, boundary ${upload.contentType === contentType ? "kept" : "changed"}, ${(
      performance.now() - uploadStart
    ).toFixed(0)} ms`,
  );

  // 3. ProblemDetails: status, content type and body arrive exactly as the API sent them.
  const problemResponse = await fetch(`${web}/api/v1/proof/problem?draft=true`, {
    method: "POST",
    headers: { "content-type": "application/json" },
    body: "{}",
  });
  const problemBody = await problemResponse.text();
  record(
    "problem details",
    problemResponse.status === 422 &&
      problemResponse.headers.get("content-type") === "application/problem+json" &&
      problemBody === problem,
    `status ${problemResponse.status}, ${problemResponse.headers.get("content-type")}, body ${
      problemBody === problem ? "identical" : "different"
    } (${problemBody.length} bytes)`,
  );
} finally {
  server.kill();
  api.close();
}

process.exit(results.length === 3 && results.every(({ passed }) => passed) ? 0 : 1);
