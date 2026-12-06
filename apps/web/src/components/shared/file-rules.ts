// What the API accepts for a file (02-rules/cross-cutting.md X-61, 04-security.md SEC-54),
// checked in the browser too so a person learns before uploading. The API decides from the
// content; these checks only read the name's type and the size.

export const maxFileBytes = 5 * 1024 * 1024;

const imageTypes = ["image/png", "image/jpeg", "image/webp"];
const documentTypes = ["application/pdf", ...imageTypes];

export type FileKind = "image" | "document";

export function acceptedTypes(kind: FileKind): string[] {
  return kind === "image" ? imageTypes : documentTypes;
}

/** The hint under an upload: "PDF, PNG, JPEG or WebP, up to 5 MB." */
export function acceptHint(kind: FileKind): string {
  return kind === "image"
    ? "PNG, JPEG or WebP, up to 5 MB."
    : "PDF, PNG, JPEG or WebP, up to 5 MB.";
}

/** Why a file cannot be uploaded, or null when it may be. */
export function fileProblem(
  file: { name: string; type: string; size: number },
  kind: FileKind,
): string | null {
  if (!acceptedTypes(kind).includes(file.type)) {
    return `${file.name} is not a ${kind === "image" ? "PNG, JPEG or WebP image" : "PDF, PNG, JPEG or WebP file"}.`;
  }
  if (file.size > maxFileBytes) {
    return `${file.name} is larger than 5 MB.`;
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
