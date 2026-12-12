import type { Metadata } from "next";
import { FeedbackPage } from "@/features/hiring/components/feedback-page";

export const metadata: Metadata = { title: "Feedback requests" };

export default function Page() {
  return <FeedbackPage />;
}
