"use client";
import { useState } from "react";
import { PraiseFeed } from "./praise-feed";
export function ProfilePraise({ employeeId }: { employeeId: string }) {
  const [page, setPage] = useState(1);
  return <PraiseFeed recipientId={employeeId} page={page} onPageChange={setPage} />;
}
