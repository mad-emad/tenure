// Development database commands (06-tooling.md TOOL-42). They touch only the local development
// database of compose.dev.yaml; deployed instances use the `migrate` service instead.
//   node scripts/db.mjs migrate | reset | seed
import { apiProject, devConnectionString, parseConnectionString } from "./lib/dev-db.mjs";
import { runOrExit } from "./lib/proc.mjs";

const connection = process.env.ConnectionStrings__Tenure || devConnectionString;
const env = { ConnectionStrings__Tenure: connection, ASPNETCORE_ENVIRONMENT: "Development" };
const ef = (command) => runOrExit(`dotnet ef ${command} --project ${apiProject}`, { env });

const migrate = () => ef("database update");

// Reset and seed write a whole demo story, so a connection string left in the shell for another
// database never reaches them.
function refuseUnlessLocal(command) {
  const { host, port = "5432", database } = parseConnectionString(connection);
  const local =
    ["127.0.0.1", "localhost", "::1"].includes(host) && port === "5432" && database === "tenure";
  if (!local) {
    console.error(
      `db: ${command} runs only against the local development database (127.0.0.1:5432/tenure).`,
    );
    process.exit(1);
  }
}

const command = process.argv[2];
if (command === "migrate") {
  await migrate();
} else if (command === "reset") {
  refuseUnlessLocal(command);
  await ef("database drop --force");
  await migrate();
} else if (command === "seed") {
  refuseUnlessLocal(command);
  await runOrExit(`dotnet run --project ${apiProject} --no-launch-profile -- seed`, { env });
} else {
  console.error("usage: node scripts/db.mjs migrate | reset | seed");
  process.exit(2);
}
