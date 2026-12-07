import { describe, expect, it } from "vitest";
import { fileProblem, formatFileSize, maxFileBytes } from "./file-rules";

const file = (name: string, type: string, size: number) => ({ name, type, size });

describe("fileProblem (X-61)", () => {
  it("accepts PDF and the three image types for documents", () => {
    expect(fileProblem(file("a.pdf", "application/pdf", 10), "document")).toBeNull();
    expect(fileProblem(file("a.webp", "image/webp", 10), "document")).toBeNull();
  });

  it("refuses a PDF where an image is asked for, and other types everywhere", () => {
    expect(fileProblem(file("a.pdf", "application/pdf", 10), "image")).toBe(
      "a.pdf is not a PNG, JPEG or WebP image.",
    );
    expect(fileProblem(file("a.gif", "image/gif", 10), "document")).toBe(
      "a.gif is not a PDF, PNG, JPEG or WebP file.",
    );
  });

  it("refuses files over 5 MB and empty files", () => {
    expect(fileProblem(file("big.png", "image/png", maxFileBytes), "image")).toBeNull();
    expect(fileProblem(file("big.png", "image/png", maxFileBytes + 1), "image")).toBe(
      "big.png is larger than 5 MB.",
    );
    expect(fileProblem(file("none.png", "image/png", 0), "image")).toBe("none.png is empty.");
  });
});

describe("fileProblem for the employee import's workbook (PPL-50)", () => {
  const xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

  it("accepts an .xlsx file by its type or, without a type, by its name", () => {
    expect(fileProblem(file("people.xlsx", xlsx, 10), "xlsx")).toBeNull();
    expect(fileProblem(file("People.XLSX", "", 2 * 1024 * 1024), "xlsx")).toBeNull();
  });

  it("refuses another type and a workbook over 2 MB", () => {
    expect(fileProblem(file("people.csv", "text/csv", 10), "xlsx")).toBe(
      "people.csv is not an Excel workbook (.xlsx).",
    );
    expect(fileProblem(file("people.xlsx", xlsx, 2 * 1024 * 1024 + 1), "xlsx")).toBe(
      "people.xlsx is larger than 2 MB.",
    );
  });

  it("never takes a workbook as a document (X-61)", () => {
    expect(fileProblem(file("people.xlsx", xlsx, 10), "document")).toBe(
      "people.xlsx is not a PDF, PNG, JPEG or WebP file.",
    );
  });
});

describe("formatFileSize", () => {
  it("uses bytes, KB or MB", () => {
    expect(formatFileSize(1)).toBe("1 byte");
    expect(formatFileSize(900)).toBe("900 bytes");
    expect(formatFileSize(348_160)).toBe("340 KB");
    expect(formatFileSize(1_258_291)).toBe("1.2 MB");
  });
});
