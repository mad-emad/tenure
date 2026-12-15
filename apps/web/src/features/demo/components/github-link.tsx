import { Button } from "@/components/ui/button";

// Where Tenure's code lives; the stage links it beside the theme switch (10-interface.md UI-76).
const sourceUrl = "https://github.com/mad-emad/tenure";

// The GitHub mark, a brand logo, so it is drawn as GitHub publishes it rather than as a line icon.
function GitHubMark() {
  return (
    <svg aria-hidden viewBox="0 0 24 24" fill="currentColor">
      <path d="M12 .5a11.5 11.5 0 0 0-3.64 22.41c.58.1.79-.25.79-.56v-2.17c-3.2.7-3.87-1.37-3.87-1.37-.53-1.33-1.28-1.69-1.28-1.69-1.04-.71.08-.7.08-.7 1.16.08 1.77 1.19 1.77 1.19 1.03 1.76 2.7 1.25 3.35.96.1-.75.4-1.25.73-1.54-2.56-.29-5.25-1.28-5.25-5.69 0-1.26.45-2.28 1.19-3.09-.12-.29-.52-1.46.11-3.05 0 0 .97-.31 3.17 1.18a11 11 0 0 1 5.77 0c2.2-1.49 3.17-1.18 3.17-1.18.63 1.59.23 2.76.11 3.05.74.81 1.19 1.83 1.19 3.09 0 4.42-2.7 5.39-5.27 5.68.41.36.78 1.06.78 2.14v3.17c0 .31.21.67.8.56A11.5 11.5 0 0 0 12 .5Z" />
    </svg>
  );
}

/** A ghost button to the source code, opened in a new tab. */
export function GitHubLink() {
  return (
    <Button asChild variant="ghost">
      <a href={sourceUrl} target="_blank" rel="noreferrer">
        <GitHubMark />
        GitHub
      </a>
    </Button>
  );
}
