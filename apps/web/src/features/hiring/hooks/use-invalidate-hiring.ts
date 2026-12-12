import { useQueryClient, type QueryKey } from "@tanstack/react-query";
import {
  getGetCandidateQueryKey,
  getListCandidatesQueryKey,
  getListMyFeedbackRequestsQueryKey,
  getGetJobOfferQueryKey,
  getGetJobOfferPayQueryKey,
} from "@/lib/api/generated/hiring/hiring";
import { getListMyNotificationsQueryKey } from "@/lib/api/generated/notifications/notifications";
export function hiringKeys(id: string, offerId?: string): QueryKey[] {
  const keys: QueryKey[] = [
    getListCandidatesQueryKey(),
    getGetCandidateQueryKey(id),
    getListMyFeedbackRequestsQueryKey(),
    getListMyNotificationsQueryKey(),
  ];
  if (offerId) keys.push(getGetJobOfferQueryKey(offerId), getGetJobOfferPayQueryKey(offerId));
  return keys;
}
export function useInvalidateHiring(id: string, offerId?: string) {
  const client = useQueryClient();
  return async () => {
    await Promise.all(
      hiringKeys(id, offerId).map((queryKey) => client.invalidateQueries({ queryKey })),
    );
  };
}
