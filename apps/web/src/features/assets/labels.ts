import {
  AssetCondition,
  AssetHistoryKind,
  type AssetHistoryItemResponse,
  AssetStatus,
} from "@/lib/api/generated/model";

export const assetIcons = [
  "laptop",
  "monitor",
  "smartphone",
  "tablet",
  "headphones",
  "hard-drive",
  "keyboard",
  "mouse",
  "printer",
  "server",
  "wifi",
  "armchair",
  "car",
  "key",
  "credit-card",
  "package",
  "wrench",
  "cpu",
] as const;

export const assetConditionLabels: Record<AssetCondition, string> = {
  [AssetCondition.new]: "New",
  [AssetCondition.good]: "Good",
  [AssetCondition.fair]: "Fair",
  [AssetCondition.poor]: "Poor",
  [AssetCondition.broken]: "Broken",
};

const assetStatusLabels: Record<AssetStatus, string> = {
  [AssetStatus.available]: "Available",
  [AssetStatus.assigned]: "Assigned",
  [AssetStatus.underMaintenance]: "Under maintenance",
  [AssetStatus.disposed]: "Disposed",
  [AssetStatus.lost]: "Lost",
};

export const assetConditionOptions = Object.values(AssetCondition).map((value) => ({
  value,
  label: assetConditionLabels[value],
}));

export const assetStatusOptions = Object.values(AssetStatus).map((value) => ({
  value,
  label: assetStatusLabels[value],
}));

export const assetPictureSamples = [
  { key: "sample/avatar-1.png", label: "Sample photo 1" },
  { key: "sample/avatar-2.png", label: "Sample photo 2" },
  { key: "sample/avatar-3.png", label: "Sample photo 3" },
  { key: "sample/avatar-4.png", label: "Sample photo 4" },
];

function formatEnumValue(value: string | null): string {
  if (value === null || value === "") {
    return "—";
  }
  const camel = value.charAt(0).toLowerCase() + value.slice(1);
  if (Object.hasOwn(assetStatusLabels, camel)) {
    // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- guarded by key check
    return assetStatusLabels[camel as AssetStatus];
  }
  if (Object.hasOwn(assetConditionLabels, camel)) {
    // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- guarded by key check
    return assetConditionLabels[camel as AssetCondition];
  }
  return value;
}

export function assetHistoryLabel(entry: AssetHistoryItemResponse): string {
  switch (entry.kind) {
    case AssetHistoryKind.created:
      return "Asset created";
    case AssetHistoryKind.assigned:
      return entry.holderName ? `Assigned to ${entry.holderName}` : "Assigned";
    case AssetHistoryKind.returned:
      return entry.holderName ? `Returned from ${entry.holderName}` : "Returned";
    case AssetHistoryKind.statusChanged:
      return `Status changed from ${formatEnumValue(entry.oldValue)} to ${formatEnumValue(entry.newValue)}`;
    case AssetHistoryKind.conditionChanged:
      return `Condition changed from ${formatEnumValue(entry.oldValue)} to ${formatEnumValue(entry.newValue)}`;
    default:
      return entry.kind;
  }
}
