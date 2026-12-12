// Keep one property per line for review and scanning. Only indentation outside
// JSON strings is discarded, so decimal limits and escape sequences stay exact.
import { readFileSync, writeFileSync } from "node:fs";
import { fileURLToPath } from "node:url";

const file = fileURLToPath(new URL("../contracts/openapi.json", import.meta.url));
const source = readFileSync(file, "utf8");
const compact = source.replace(/^[ \t]+/gm, "").replaceAll("\r\n", "\n");
if (compact !== source) writeFileSync(file, compact);
