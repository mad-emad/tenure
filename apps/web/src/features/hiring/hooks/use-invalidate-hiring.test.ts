import { expect, it } from "vitest";
import {
  getListMyFeedbackRequestsQueryKey,
  getGetJobOfferPayQueryKey,
} from "@/lib/api/generated/hiring/hiring";
import { hiringKeys } from "./use-invalidate-hiring";
it("refreshes reviewer assignments and only the affected offer pay", () => {
  const keys = hiringKeys("candidate", "offer");
  expect(keys).toContainEqual(getListMyFeedbackRequestsQueryKey());
  expect(keys).toContainEqual(getGetJobOfferPayQueryKey("offer"));
  expect(keys).not.toContainEqual(getGetJobOfferPayQueryKey("other"));
});
