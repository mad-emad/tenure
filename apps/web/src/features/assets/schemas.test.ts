import { describe, expect, it } from "vitest";
import { AssetCondition } from "@/lib/api/generated/model";
import {
  assetCategorySchema,
  assetNoteSchema,
  assetSchema,
  assetTypeSchema,
  assignAssetSchema,
  returnAssetSchema,
} from "./schemas";

const validUuid = "01955c6a-8b10-7a12-9000-000000000001";
const secondUuid = "01955c6a-8b10-7a12-9000-000000000002";

describe("assetCategorySchema", () => {
  it("trims valid names and rejects blanks", () => {
    expect(assetCategorySchema.parse({ name: "  Computers  ", description: "  " })).toEqual({
      name: "Computers",
      description: "",
    });
    expect(assetCategorySchema.safeParse({ name: "   ", description: "" }).success).toBe(false);
  });
});

describe("assetTypeSchema", () => {
  it("validates icon, color and category id", () => {
    const ok = assetTypeSchema.safeParse({
      assetCategoryId: validUuid,
      name: "Laptop",
      description: "",
      icon: "laptop",
      color: "blue",
    });
    expect(ok.success).toBe(true);

    const badIcon = assetTypeSchema.safeParse({
      assetCategoryId: validUuid,
      name: "Laptop",
      description: "",
      icon: "unknown",
      color: "blue",
    });
    expect(badIcon.success).toBe(false);
  });
});

describe("assetSchema", () => {
  const base = {
    assetCategoryId: validUuid,
    assetTypeId: secondUuid,
    tag: "NSL-LAP14-001",
    name: "Northstar Air 14",
    description: "",
    purchasedOn: "2026-10-01",
    warrantyExpiresOn: null,
    condition: AssetCondition.new,
  };

  it("handles nullable dates from DateField and transforms empty warranty to null", () => {
    expect(assetSchema.parse({ ...base, warrantyExpiresOn: "" }).warrantyExpiresOn).toBeNull();
    expect(assetSchema.safeParse({ ...base, purchasedOn: null }).success).toBe(false);
  });

  it("refuses warranty date earlier than purchase date", () => {
    const result = assetSchema.safeParse({
      ...base,
      purchasedOn: "2026-10-10",
      warrantyExpiresOn: "2026-10-09",
    });
    expect(result.success).toBe(false);
  });
});

describe("action schemas", () => {
  it("validates holder on assign and optional condition on return", () => {
    expect(assignAssetSchema.safeParse({ holderId: validUuid, note: "Issued" }).success).toBe(true);
    expect(assignAssetSchema.safeParse({ holderId: "", note: "" }).success).toBe(false);
    expect(returnAssetSchema.parse({ condition: "", note: "Returned" })).toEqual({
      condition: null,
      note: "Returned",
    });
    expect(assetNoteSchema.parse({ note: "  Sent out  " })).toEqual({ note: "Sent out" });
  });
});
