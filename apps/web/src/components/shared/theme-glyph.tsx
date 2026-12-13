// Phosphor Sun and Moon, fill weight (MIT, see PHOSPHOR-LICENSE.txt).
// Their outlines share eleven cubic segments so SVG can interpolate the actual edge.
const sun =
  "M190.36 142.40C187.75 153.71 182.11 164.10 174.04 172.46C160.08 186.91 140.14 193.97 120.20 191.52C99.08 188.93 80.63 176.01 70.98 157.06C63.97 143.31 62.17 127.49 65.90 112.52C69.91 96.42 80.02 82.51 94.09 73.72C95.98 72.54 97.94 71.46 99.94 70.48C101.95 69.50 104.01 68.62 106.11 67.86C119.17 63.11 133.42 62.73 146.71 66.80C160.00 70.86 171.61 79.14 179.78 90.38C185.27 97.94 189.04 106.61 190.82 115.79C192.54 124.59 192.38 133.66 190.36 142.40Z";
const moon =
  "M235.54 150.21C229.08 171.30 216.13 189.81 198.54 203.12C167.04 226.83 124.84 230.69 89.56 213.08C54.28 195.47 31.99 159.43 32.00 120.00C31.93 97.44 39.27 75.47 52.88 57.48C66.19 39.89 84.70 26.94 105.79 20.48C108.62 19.61 111.71 20.37 113.80 22.47C115.90 24.56 116.66 27.65 115.79 30.48C106.39 61.56 114.86 95.29 137.82 118.25C160.78 141.21 194.51 149.68 225.59 140.28C228.42 139.41 231.51 140.17 233.60 142.27C235.70 144.36 236.46 147.45 235.59 150.28Z";

function startMorph(node: SVGAnimateElement | null) {
  if (node && window.matchMedia("(prefers-reduced-motion: no-preference)").matches) {
    if (typeof node.beginElement === "function") node.beginElement();
  }
}

export function ThemeGlyph({ dark, animate }: { dark: boolean; animate: boolean }) {
  const outline = dark ? moon : sun;
  return (
    <svg aria-hidden="true" viewBox="0 0 256 256" fill="currentColor" className="size-6">
      <g className="daybreak-rays">
        {[0, 45, 90, 135, 180, 225, 270, 315].map((angle) => (
          <rect
            key={angle}
            x="120"
            y="8"
            width="16"
            height="40"
            rx="8"
            transform={`rotate(${angle} 128 128)`}
          />
        ))}
      </g>
      <path d={outline}>
        {animate ? (
          <animate
            key={outline}
            ref={startMorph}
            attributeName="d"
            begin="indefinite"
            from={dark ? sun : moon}
            to={outline}
            dur="620ms"
            calcMode="spline"
            keyTimes="0;1"
            keySplines="0.3 0 0.16 1"
          />
        ) : null}
      </path>
    </svg>
  );
}
