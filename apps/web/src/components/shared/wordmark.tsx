import { cn } from "@/lib/utils";

// The product has no logo: the wordmark is the word, live text in Inter (UI-19).
export function Wordmark({ className }: { className?: string }) {
  return (
    <span className={cn("font-semibold tracking-tight text-foreground", className)}>Tenure</span>
  );
}
