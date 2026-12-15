// Keep one property per line for review and scanning. Only indentation outside
// JSON strings is discarded, so decimal limits and escape sequences stay exact, with one
// exception: a line break inside a description. The compiler writes a multi-line XML comment
// with the line break of the machine that builds (`\r\n` on Windows, `\n` elsewhere), so the
// escaped `\r\n` becomes `\n` and the contract is the same file on every operating system.
import { readFileSync, writeFileSync } from "node:fs";
import { fileURLToPath } from "node:url";

const file = fileURLToPath(new URL("../contracts/openapi.json", import.meta.url));
const source = readFileSync(file, "utf8");
const compact = source
  .replace(/^[ \t]+/gm, "")
  .replaceAll("\r\n", "\n")
  .replaceAll("\\r\\n", "\\n");
if (compact !== source) writeFileSync(file, compact);
