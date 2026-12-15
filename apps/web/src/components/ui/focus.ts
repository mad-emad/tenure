// The one focus ring (10-interface.md A11Y-09): 2 px `ring` with a 2 px offset.
export const focusRing =
  "outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background";

// A text link inside content: medium weight, underlined under the pointer, the focus ring hugging
// the words.
export const linkClasses =
  "rounded-sm font-medium underline-offset-4 outline-none hover:underline focus-visible:ring-2 focus-visible:ring-ring";
