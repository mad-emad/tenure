// Solar's linear Sun and Moon (CC BY 4.0, credited in theme-glyph-license.txt). The moon's outline
// is Solar's own; the sun's disc is redrawn as the same eight cubic segments, so SVG can
// interpolate one edge into the other instead of swapping icons.
const sun =
  "M12 18C15.31 18 18 15.31 18 12C18 11.58 17.96 11.16 17.87 10.75C17.72 10.07 17.46 9.41 17.09 8.82C16.61 8.05 15.95 7.39 15.18 6.91C14.53 6.5 13.8 6.22 13.04 6.09C12.7 6.03 12.35 6 12 6C8.69 6 6 8.69 6 12C6 15.31 8.69 18 12 18Z";
const moon =
  "M12 22C17.52 22 22 17.52 22 12C22 11.54 21.31 11.46 21.07 11.86C19.93 13.74 17.86 15 15.5 15C11.91 15 9 12.09 9 8.5C9 6.14 10.26 4.07 12.14 2.93C12.54 2.69 12.46 2 12 2C6.48 2 2 6.48 2 12C2 17.52 6.48 22 12 22Z";
const rays = [
  "M12 2V3",
  "M12 21V22",
  "M22 12L21 12",
  "M3 12L2 12",
  "M19.07 4.93L18.68 5.32",
  "M5.32 18.68L4.93 19.07",
  "M19.07 19.07L18.68 18.68",
  "M5.32 5.32L4.93 4.93",
];

function startMorph(node: SVGAnimateElement | null) {
  if (node && window.matchMedia("(prefers-reduced-motion: no-preference)").matches) {
    if (typeof node.beginElement === "function") node.beginElement();
  }
}

// The theme switch's glyph (UI-33): the sun's disc grows into the moon's crescent while its rays
// turn and fold in, and back. It morphs only after a click (`animate`), never on first paint.
export function ThemeGlyph({
  dark,
  animate,
  className = "size-6",
}: {
  dark: boolean;
  animate: boolean;
  className?: string;
}) {
  const outline = dark ? moon : sun;
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.5"
      strokeLinecap="round"
      strokeLinejoin="round"
      className={className}
    >
      <path d={outline}>
        {animate ? (
          <animate
            key={outline}
            ref={startMorph}
            attributeName="d"
            begin="indefinite"
            from={dark ? sun : moon}
            to={outline}
            dur="500ms"
            calcMode="spline"
            keyTimes="0;1"
            keySplines="0.23 1 0.32 1"
          />
        ) : null}
      </path>
      <g
        className={
          dark
            ? "origin-center scale-50 rotate-45 opacity-0 motion-safe:transition-[opacity,scale,rotate] motion-safe:duration-300 motion-safe:ease-out"
            : "origin-center motion-safe:transition-[opacity,scale,rotate] motion-safe:delay-150 motion-safe:duration-300 motion-safe:ease-out"
        }
      >
        {rays.map((d) => (
          <path key={d} d={d} />
        ))}
      </g>
    </svg>
  );
}
