// What the API accepts for a file (02-rules/cross-cutting.md X-61, 04-security.md SEC-54),
// checked in the browser too so a person learns before uploading. The API decides from the
// content; these checks only read the name's type and the size.

export const maxFileBytes = 5 * 1024 * 1024;

/** The employee import's workbook limit (02-rules/people.md PPL-50). */
const maxWorkbookBytes = 2 * 1024 * 1024;

const xlsxType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

const imageTypes = ["image/png", "image/jpeg", "image/webp"];
const documentTypes = ["application/pdf", ...imageTypes];

/** `xlsx` is only the employee import's workbook (PPL-50); documents and images follow X-61. */
export type FileKind = "image" | "document" | "xlsx";

const rules: Record<
  FileKind,
  {
    types: string[];
    extension?: string;
    maxBytes: number;
    limit: string;
    hint: string;
    noun: string;
  }
> = {
  image: {
    types: imageTypes,
    maxBytes: maxFileBytes,
    limit: "5 MB",
    hint: "PNG, JPEG or WebP, up to 5 MB.",
    noun: "a PNG, JPEG or WebP image",
  },
  document: {
    types: documentTypes,
    maxBytes: maxFileBytes,
    limit: "5 MB",
    hint: "PDF, PNG, JPEG or WebP, up to 5 MB.",
    noun: "a PDF, PNG, JPEG or WebP file",
  },
  xlsx: {
    types: [xlsxType],
    extension: ".xlsx",
    maxBytes: maxWorkbookBytes,
    limit: "2 MB",
    hint: "An Excel workbook (.xlsx), up to 2 MB.",
    noun: "an Excel workbook (.xlsx)",
  },
};

/** The `accept` list of the file input. */
export function acceptedTypes(kind: FileKind): string[] {
  const { types, extension } = rules[kind];
  return extension === undefined ? types : [extension, ...types];
}

/** The hint under an upload: "PDF, PNG, JPEG or WebP, up to 5 MB." */
export function acceptHint(kind: FileKind): string {
  return rules[kind].hint;
}

// A workbook is known by its name too: some systems give an .xlsx file no type.
function hasAcceptedType(file: { name: string; type: string }, kind: FileKind): boolean {
  const { types, extension } = rules[kind];
  return (
    types.includes(file.type) ||
    (extension !== undefined && file.name.toLowerCase().endsWith(extension))
  );
}

/** Why a file cannot be uploaded, or null when it may be. */
export function fileProblem(
  file: { name: string; type: string; size: number },
  kind: FileKind,
): string | null {
  const rule = rules[kind];
  if (!hasAcceptedType(file, kind)) {
    return `${file.name} is not ${rule.noun}.`;
  }
  if (file.size > rule.maxBytes) {
    return `${file.name} is larger than ${rule.limit}.`;
  }
  if (file.size === 0) {
    return `${file.name} is empty.`;
  }
  return null;
}

/** 1.2 MB, 340 KB, 12 bytes. */
export function formatFileSize(bytes: number): string {
  if (bytes < 1024) {
    return `${String(bytes)} ${bytes === 1 ? "byte" : "bytes"}`;
  }
  if (bytes < 1024 * 1024) {
    return `${String(Math.round(bytes / 1024))} KB`;
  }
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}
