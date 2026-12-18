import localFont from "next/font/local";

// The display faces of the landing designs, self-hosted like Inter (10-interface.md UI-09) and
// under the SIL Open Font License (their licences stand beside the files). None is preloaded: a
// page asks only for the face its design uses.

export const bricolage = localFont({
  src: "../../../app/fonts/bricolage-grotesque.woff2",
  weight: "200 800",
  display: "swap",
  preload: false,
  variable: "--font-bricolage",
  fallback: ["ui-sans-serif", "system-ui", "sans-serif"],
});

export const fraunces = localFont({
  src: "../../../app/fonts/fraunces.woff2",
  weight: "100 900",
  display: "swap",
  preload: false,
  variable: "--font-fraunces",
  fallback: ["ui-serif", "Georgia", "serif"],
});

export const shantell = localFont({
  src: "../../../app/fonts/shantell-sans.woff2",
  weight: "300 800",
  display: "swap",
  preload: false,
  variable: "--font-shantell",
  fallback: ["ui-sans-serif", "system-ui", "sans-serif"],
});

export const bodoni = localFont({
  src: [
    { path: "../../../app/fonts/bodoni-moda.woff2", style: "normal" },
    { path: "../../../app/fonts/bodoni-moda-italic.woff2", style: "italic" },
  ],
  weight: "400 900",
  display: "swap",
  preload: false,
  variable: "--font-bodoni",
  fallback: ["ui-serif", "Georgia", "serif"],
});

export const martian = localFont({
  src: "../../../app/fonts/martian-mono.woff2",
  weight: "100 800",
  display: "swap",
  preload: false,
  variable: "--font-martian",
  fallback: ["ui-monospace", "SFMono-Regular", "Menlo", "monospace"],
});
