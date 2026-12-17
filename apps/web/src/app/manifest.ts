import type { MetadataRoute } from "next";

// The web app manifest of 10-interface.md UI-21, with the icons of UI-20.
// oxlint-disable-next-line import/no-default-export -- Next.js reads the manifest from the default export
export default function manifest(): MetadataRoute.Manifest {
  return {
    name: "Tenure",
    short_name: "Tenure",
    description: "Open-source HR for the whole company.",
    start_url: "/",
    display: "browser",
    background_color: "#ffffff",
    theme_color: "#ffffff",
    icons: [
      { src: "/icon1.png", sizes: "192x192", type: "image/png" },
      { src: "/icon2.png", sizes: "512x512", type: "image/png" },
      { src: "/icon3.png", sizes: "512x512", type: "image/png", purpose: "maskable" },
    ],
  };
}
