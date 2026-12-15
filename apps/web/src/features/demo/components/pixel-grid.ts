// The layout and look of the pixel field (pixel-engine.ts), after React Bits' Pixel Card: the
// measures, the theme's colours and the grid of pixels with their twinkle and delay. The pixels
// show only in ragged spots of noise: barely any behind the cards, so they stay the focus, and
// more and larger ones further out.

const gap = 8;
const pixelSize = 2;
export const frequency = (30 / 35) * 1.35; // the original's `speed` of 30, as a twinkle rate
export const reveal = 0.9; // seconds for the ripple to reach the corners
export const spotlight = 0.5;
export const glow = 0.45;
export const opacity = 0.75;
export const appear = 0.26; // seconds for one pixel to come in

const clamp = (value: number, min: number, max: number) => Math.min(Math.max(value, min), max);

export function smoothstep(edge0: number, edge1: number, value: number): number {
  const t = clamp((value - edge0) / (edge1 - edge0), 0, 1);
  return t * t * (3 - 2 * t);
}

export function easeOutBack(t: number): number {
  const c = 1.9;
  const u = t - 1;
  return 1 + (c + 1) * u * u * u + c * u * u;
}

// A colour as red, green and blue, for the glow's gradient stops.
function toRgb(color: string): readonly [number, number, number] {
  const probe = document.createElement("canvas");
  probe.width = 1;
  probe.height = 1;
  const context = probe.getContext("2d", { willReadFrequently: true });
  if (!context) {
    return [128, 128, 128];
  }
  context.fillStyle = color;
  context.fillRect(0, 0, 1, 1);
  const [r = 128, g = 128, b = 128] = context.getImageData(0, 0, 1, 1).data;
  return [r, g, b];
}

export type Palette = { colors: string[]; glow: readonly [number, number, number] };

// The theme's colours, read from the tokens on the root (UI-08).
export function readPalette(): Palette {
  const root = getComputedStyle(document.documentElement);
  const token = (name: string) => `hsl(${root.getPropertyValue(name).trim()})`;
  const foreground = token("--foreground");
  const muted = token("--muted-foreground");
  return { colors: [foreground, foreground, muted], glow: toRgb(muted) };
}

export type Pixel = {
  x: number;
  y: number;
  size: number;
  phase: number;
  rate: number;
  jitter: number;
  presence: number;
  delay: number;
  mask: number;
};

type Noise = (x: number, y: number) => number;

// Smooth value noise over a lattice of random values: blobs with no set shape, new on each load.
function octave(width: number, height: number, cell: number): Noise {
  const columns = Math.ceil(width / cell) + 2;
  const rows = Math.ceil(height / cell) + 2;
  const values = Array.from({ length: columns * rows }, () => Math.random());
  const at = (column: number, row: number) => values[row * columns + column] ?? 0;
  return (x, y) => {
    const column = Math.floor(x / cell);
    const row = Math.floor(y / cell);
    const u = smoothstep(0, 1, x / cell - column);
    const v = smoothstep(0, 1, y / cell - row);
    const top = at(column, row) + (at(column + 1, row) - at(column, row)) * u;
    const bottom = at(column, row + 1) + (at(column + 1, row + 1) - at(column, row + 1)) * u;
    return top + (bottom - top) * v;
  };
}

function noiseField(width: number, height: number): Noise {
  const coarse = octave(width, height, 96);
  const fine = octave(width, height, 40);
  return (x, y) => coarse(x, y) * 0.68 + fine(x, y) * 0.32;
}

// How strongly a point shows: the noise, lowered near the centre and lifted towards the edges, so
// behind the cards there are barely any pixels and outwards the spots grow and thicken until they
// fill the corners.
// `distance` runs from 0 at the centre to 1 at the middle of each side.
function maskAt(noise: Noise, x: number, y: number, distance: number): number {
  return smoothstep(0.55, 0.8, noise(x, y) - 0.25 + 0.42 * distance);
}

/** The grid of pixels for a field `width` by `height`, grouped by the colour each is painted in. */
export function buildPixels(
  width: number,
  height: number,
  colors: number,
  shown: boolean,
): Pixel[][] {
  const columns = Math.floor((width - 1) / gap) + 1;
  const rows = Math.floor((height - 1) / gap) + 1;
  const offsetX = (width - (columns - 1) * gap) / 2;
  const offsetY = (height - (rows - 1) * gap) / 2;
  const far = Math.max(1, Math.hypot(width / 2, height / 2));
  const noise = noiseField(width, height);
  const tints: Pixel[][] = Array.from({ length: colors }, () => []);
  for (let column = 0; column < columns; column++) {
    for (let row = 0; row < rows; row++) {
      const x = offsetX + column * gap;
      const y = offsetY + row * gap;
      const distance = Math.hypot((x - width / 2) / (width / 2), (y - height / 2) / (height / 2));
      const mask = maskAt(noise, x, y, distance);
      if (mask < 0.03) {
        continue;
      }
      const jitter = Math.random();
      tints[Math.floor(Math.random() * tints.length)]?.push({
        x,
        y,
        size: pixelSize * (0.25 + Math.random() * 0.75),
        phase: Math.random() * Math.PI * 2,
        rate: 0.55 + Math.random() * 0.9,
        jitter,
        presence: shown ? 1 : 0,
        delay:
          (Math.hypot(x - width / 2, y - height / 2) / far) * reveal * 0.82 +
          jitter * reveal * 0.18,
        mask,
      });
    }
  }
  return tints;
}
