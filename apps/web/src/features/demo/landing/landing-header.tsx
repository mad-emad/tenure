import { ThemeToggle } from "@/components/shared/theme-toggle";
import { Wordmark } from "@/components/shared/wordmark";
import { GitHubLink } from "../components/github-link";

/** What every landing design carries at its top: the wordmark, the source link and the theme. */
export function LandingHeader({ className }: { className: string | undefined }) {
  return (
    <header className={className}>
      <Wordmark signature />
      <div className="flex items-center gap-1">
        <GitHubLink />
        <ThemeToggle variant="compact" />
      </div>
    </header>
  );
}
