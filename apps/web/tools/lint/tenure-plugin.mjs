// The local Oxlint plugin `tenure` (06-tooling.md TOOL-15, TOOL-16). Syntactic rules only:
// Oxlint JavaScript plugins cannot use type information. No dependencies.

const posix = (filename) => filename.replaceAll("\\", "/");
const endsWithAny = (filename, suffixes) =>
  suffixes.some((suffix) => posix(filename).endsWith(suffix));

// --- tenure/logical-classes -------------------------------------------------------------------

const physicalClasses = [
  [/^(?:ml|mr)-/, "ms-* / me-*"],
  [/^(?:pl|pr)-/, "ps-* / pe-*"],
  [/^(?:left|right)-/, "start-* / end-* (inset-x-* for both sides)"],
  [/^text-(?:left|right)$/, "text-start / text-end"],
  [/^(?:float|clear)-(?:left|right)$/, "float-start, float-end, clear-start, clear-end"],
  [/^border-[lr](?:-|$)/, "border-s / border-e"],
  [
    /^rounded-(?:l|r|tl|tr|bl|br)(?:-|$)/,
    "rounded-s*, rounded-e*, rounded-ss*, rounded-se*, rounded-es*, rounded-ee*",
  ],
  [/^scroll-(?:ml|mr|pl|pr)-/, "scroll-ms-*, scroll-me-*, scroll-ps-*, scroll-pe-*"],
  [/^origin-(?:.+-)?(?:left|right)$/, "a centred origin, or a direction from the component's side"],
  [/^space-x-/, "gap-* on a flex or grid parent"],
];

// The utility part of a class: variants (`md:`, `group-data-[x]:`), `!` and `-` removed.
function utilityOf(token) {
  let depth = 0;
  let start = 0;
  for (let index = 0; index < token.length; index += 1) {
    const char = token[index];
    if (char === "[") depth += 1;
    else if (char === "]") depth -= 1;
    else if (char === ":" && depth === 0) start = index + 1;
  }
  return token.slice(start).replace(/^!/, "").replace(/!$/, "").replace(/^-/, "");
}

function physicalClassesIn(text) {
  const tokens = text.split(/\s+/).filter(Boolean);
  // `left-1/2` with `-translate-x-1/2` is exact centring and stays allowed (TOOL-15).
  const centring = tokens.some((token) => utilityOf(token) === "translate-x-1/2");
  const found = [];
  for (const token of tokens) {
    const utility = utilityOf(token);
    if (centring && utility === "left-1/2") continue;
    const match = physicalClasses.find(([pattern]) => pattern.test(utility));
    if (match) found.push([token, match[1]]);
  }
  return found;
}

const classFunctions = new Set(["cn", "cva", "clsx"]);

function isClassContext(node) {
  for (let current = node.parent; current; current = current.parent) {
    if (current.type === "JSXAttribute") {
      return current.name?.name === "className";
    }
    if (current.type === "CallExpression" && classFunctions.has(current.callee?.name)) {
      return true;
    }
  }
  return false;
}

const logicalClasses = {
  meta: {
    type: "problem",
    docs: { description: "Logical (right-to-left ready) Tailwind classes only." },
  },
  create(context) {
    const check = (node, text) => {
      if (typeof text !== "string" || !isClassContext(node)) return;
      for (const [token, replacement] of physicalClassesIn(text)) {
        context.report({ node, message: `"${token}" names a physical side; use ${replacement}.` });
      }
    };
    return {
      Literal(node) {
        check(node, node.value);
      },
      TemplateElement(node) {
        check(node, node.value.cooked ?? node.value.raw);
      },
    };
  },
};

// --- tenure/no-process-env --------------------------------------------------------------------

const noProcessEnv = {
  meta: { type: "problem", docs: { description: "Configuration is read only in src/lib/env.ts." } },
  create(context) {
    const filename = posix(context.filename);
    const base = filename.slice(filename.lastIndexOf("/") + 1);
    const allowed =
      filename.endsWith("/src/lib/env.ts") ||
      (base.endsWith(".config.ts") && base !== "next.config.ts");
    if (allowed) return {};
    return {
      MemberExpression(node) {
        const property = node.computed ? node.property.value : node.property.name;
        if (
          node.object.type === "Identifier" &&
          node.object.name === "process" &&
          property === "env"
        ) {
          context.report({ node, message: "Read configuration only in src/lib/env.ts (WEB-42)." });
        }
      },
    };
  },
};

// --- tenure/no-use-server ---------------------------------------------------------------------

const noUseServer = {
  meta: {
    type: "problem",
    docs: { description: "No server actions; every write goes through the API." },
  },
  create(context) {
    return {
      ExpressionStatement(node) {
        if (node.directive === "use server") {
          context.report({
            node,
            message: '"use server" is not used: every write goes through the API (WEB-17).',
          });
        }
      },
    };
  },
};

// --- tenure/no-direct-fetch -------------------------------------------------------------------

const fetchAllowed = [
  "/src/lib/api/fetcher.ts",
  "/src/lib/session/get-session.ts",
  "/src/lib/session/get-instance.ts",
  "/src/app/api/v1/[...path]/route.ts",
];
const globalObjects = new Set(["globalThis", "window", "self"]);

const noDirectFetch = {
  meta: { type: "problem", docs: { description: "fetch only in the files that WEB-17 names." } },
  create(context) {
    if (endsWithAny(context.filename, fetchAllowed)) return {};
    return {
      CallExpression(node) {
        const { callee } = node;
        const direct = callee.type === "Identifier" && callee.name === "fetch";
        const viaGlobal =
          callee.type === "MemberExpression" &&
          callee.object.type === "Identifier" &&
          globalObjects.has(callee.object.name) &&
          callee.property.name === "fetch";
        if (direct || viaGlobal) {
          context.report({
            node,
            message:
              "Use the generated client; fetch is called only in src/lib/api/fetcher.ts (WEB-17).",
          });
        }
      },
    };
  },
};

// --- tenure/disable-needs-reason --------------------------------------------------------------

const disableDirective = /\b(?:oxlint|eslint)-disable(?:-next-line|-line)?\b/;
const reason = /\s--\s*\S/;

const disableNeedsReason = {
  meta: {
    type: "problem",
    docs: { description: "Every disable comment carries a reason after --." },
  },
  create(context) {
    return {
      Program() {
        for (const comment of context.sourceCode.getAllComments()) {
          if (disableDirective.test(comment.value) && !reason.test(comment.value)) {
            context.report({
              loc: comment.loc,
              message: "Give the reason after `--` (06-tooling.md TOOL-08).",
            });
          }
        }
      },
    };
  },
};

export default {
  meta: { name: "tenure" },
  rules: {
    "logical-classes": logicalClasses,
    "no-process-env": noProcessEnv,
    "no-use-server": noUseServer,
    "no-direct-fetch": noDirectFetch,
    "disable-needs-reason": disableNeedsReason,
  },
};
