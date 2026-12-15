// The engine of the pixel field behind the feature cards (pixel-field.tsx), ported from React
// Bits' Pixel Card in its "always" mode: a regular grid of small square pixels that ripples in from
// the centre with a little overshoot, keeps twinkling, swells and brightens under the pointer with
// a soft glow, and sends a ring out from a click. The colours are the theme's foreground and muted
// foreground. It holds still under reduced motion, and its twinkle stops while the cards are
// paused.

import {
  appear,
  buildPixels,
  easeOutBack,
  frequency,
  glow,
  opacity,
  type Palette,
  type Pixel,
  readPalette,
  reveal,
  smoothstep,
  spotlight,
} from "./pixel-grid";

type Pulse = { x: number; y: number; radius: number; power: number };

type Field = {
  context: CanvasRenderingContext2D;
  reduce: boolean;
  palette: Palette;
  width: number;
  height: number;
  // The pixels, grouped by the palette colour each is painted in.
  tints: Pixel[][];
  clock: number; // all time since the start, for the intro and the pulses
  twinkleTime: number; // stands still while the cards are paused
  pointer: { x: number; y: number; hovering: boolean };
  spot: { x: number; y: number; vx: number; vy: number; power: number };
  pulses: Pulse[];
};

// Brings each pixel in once the ripple reaches it; returns how much of the field is in.
function updatePresence(field: Field, dt: number): number {
  let sum = 0;
  let count = 0;
  for (const pixels of field.tints) {
    for (const pixel of pixels) {
      const target = field.reduce || field.clock >= pixel.delay ? 1 : 0;
      pixel.presence = field.reduce ? target : Math.min(target, pixel.presence + dt / appear);
      sum += pixel.presence;
      count++;
    }
  }
  return count === 0 ? 0 : sum / count;
}

function paintGlow(
  field: Field,
  { x, y }: { x: number; y: number },
  reach: number,
  strength: number,
): void {
  const { context, width, height } = field;
  const [r, g, b] = field.palette.glow.map(String);
  const gradient = context.createRadialGradient(x, y, 0, x, y, reach);
  const stop = (at: number, alpha: number) => {
    gradient.addColorStop(
      at,
      `rgba(${r ?? "128"}, ${g ?? "128"}, ${b ?? "128"}, ${String(alpha)})`,
    );
  };
  stop(0, strength);
  stop(0.45, strength * 0.35);
  stop(1, 0);
  context.fillStyle = gradient;
  context.fillRect(0, 0, width, height);
}

// A quiet glow that always rises from the centre, and the pointer's own glow, which follows it
// and, when the pointer leaves, fades where it is.
function drawGlow(field: Field, presence: number): void {
  const { width, height, spot } = field;
  const short = Math.min(width, height);
  const strength = glow * opacity * 0.32 * Math.min(1, presence * 1.4);
  paintGlow(field, { x: width / 2, y: height / 2 }, short * 0.7, strength * 0.7);
  if (spot.power > 0.002) {
    paintGlow(field, spot, short * 0.45, strength * spot.power);
  }
}

// How much the click rings passing over a point swell and brighten it.
function pulseLift(pulses: readonly Pulse[], x: number, y: number) {
  let grow = 1;
  let add = 0;
  for (const pulse of pulses) {
    const band = (Math.hypot(x - pulse.x, y - pulse.y) - pulse.radius) / 26;
    const lift = Math.exp(-band * band) * pulse.power;
    grow *= 1 + lift * 1.4;
    add += lift * 0.5;
  }
  return { grow, add };
}

// One pixel's size and opacity this frame: twinkle, the intro's overshoot and flash, the
// spotlight, the edge fade and the click rings.
function pixelLook(field: Field, pixel: Pixel, spotRadius: number) {
  const { presence } = pixel;
  let size = pixel.size;
  let alpha = 0.5 + presence * 0.38;
  if (!field.reduce) {
    const wave = Math.sin(pixel.phase + field.twinkleTime * frequency * pixel.rate);
    size *= 0.62 + 0.38 * wave;
    alpha += 0.12 * wave + (pixel.jitter > 0.92 ? 0.35 * Math.max(0, wave) : 0);
  }
  const flash = presence < 1 ? Math.sin(presence * Math.PI) : 0;
  size *= easeOutBack(presence) * (1 + flash * 0.9);
  alpha += flash * 0.6;
  const spotStrength = spotlight * field.spot.power;
  if (spotStrength > 0.001) {
    const near = smoothstep(
      spotRadius,
      0,
      Math.hypot(pixel.x - field.spot.x, pixel.y - field.spot.y),
    );
    size *= 1 + spotStrength * near * near * 2.4;
    alpha += spotStrength * near * 0.45;
  }
  const lift = pulseLift(field.pulses, pixel.x, pixel.y);
  return {
    size: size * lift.grow,
    alpha: Math.min(1, Math.min(1, alpha) * pixel.mask * opacity + lift.add),
  };
}

function draw(field: Field, dt: number): void {
  const { context, width, height } = field;
  context.clearRect(0, 0, width, height);
  const presence = updatePresence(field, dt);
  if (presence > 0.001) {
    drawGlow(field, presence);
  }
  const spotRadius = Math.min(width, height) * 0.38 + 30;
  field.tints.forEach((pixels, tint) => {
    context.fillStyle = field.palette.colors[tint] ?? "currentColor";
    for (const pixel of pixels) {
      if (pixel.presence <= 0.002) {
        continue;
      }
      const { size, alpha } = pixelLook(field, pixel, spotRadius);
      if (alpha > 0.004 && size > 0.05) {
        context.globalAlpha = alpha;
        context.fillRect(pixel.x - size / 2, pixel.y - size / 2, size, size);
      }
    }
  });
  context.globalAlpha = 1;
}

// The spotlight springs after the pointer; the click rings spread and fade.
function move(field: Field, dt: number): void {
  const { pointer, spot } = field;
  const want = pointer.hovering && !field.reduce ? 1 : 0;
  spot.power += (want - spot.power) * (1 - Math.exp(-6 * dt));
  const stiffness = 120;
  const damping = 2 * Math.sqrt(stiffness) * 0.9;
  spot.vx += (stiffness * (pointer.x - spot.x) - damping * spot.vx) * dt;
  spot.vy += (stiffness * (pointer.y - spot.y) - damping * spot.vy) * dt;
  spot.x += spot.vx * dt;
  spot.y += spot.vy * dt;
  const far = Math.hypot(field.width, field.height);
  const pulseSpeed = far / (reveal * 0.9);
  field.pulses = field.pulses
    .map((pulse) => {
      const radius = pulse.radius + pulseSpeed * dt;
      return { ...pulse, radius, power: Math.max(0, 1 - radius / (far + 40)) };
    })
    .filter((pulse) => pulse.power > 0);
}

function moving(field: Field, playing: boolean): boolean {
  const { spot } = field;
  return (
    field.clock < reveal * 1.2 + appear ||
    (playing && !field.reduce) ||
    spot.power > 0.002 ||
    field.pulses.length > 0 ||
    Math.abs(spot.vx) + Math.abs(spot.vy) > 0.5
  );
}

// What stands over the field and keeps the pointer to itself: the cards, and the deck while it is
// dragged.
const cover = ".deck-card, [data-dragging]";
const covered = (event: PointerEvent) =>
  event.target instanceof Element && event.target.closest(cover) !== null;

// The spotlight follows the pointer only while it is over the bare field; over a card, or when it
// leaves, the light stays where it was and fades.
function listenPointer(host: HTMLElement, field: Field, wake: () => void): () => void {
  const local = (event: PointerEvent) => {
    const rect = host.getBoundingClientRect();
    return { x: event.clientX - rect.left, y: event.clientY - rect.top };
  };
  const onMove = (event: PointerEvent) => {
    const hovering = event.pointerType !== "touch" && !covered(event);
    if (hovering) {
      Object.assign(field.pointer, local(event));
      if (!field.pointer.hovering && field.spot.power < 0.01) {
        Object.assign(field.spot, { ...local(event), vx: 0, vy: 0 });
      }
    }
    field.pointer.hovering = hovering;
    wake();
  };
  const onLeave = () => {
    field.pointer.hovering = false;
    wake();
  };
  const onDown = (event: PointerEvent) => {
    if (!field.reduce && !covered(event)) {
      field.pulses.push({ ...local(event), radius: 0, power: 1 });
      wake();
    }
  };
  const events = [
    ["pointerenter", onMove],
    ["pointermove", onMove],
    ["pointerleave", onLeave],
    ["pointerdown", onDown],
  ] as const;
  for (const [name, handler] of events) {
    host.addEventListener(name, handler);
  }
  return () => {
    for (const [name, handler] of events) {
      host.removeEventListener(name, handler);
    }
  };
}

function resize(field: Field, canvas: HTMLCanvasElement, host: HTMLElement): void {
  const rect = host.getBoundingClientRect();
  const ratio = Math.min(window.devicePixelRatio || 1, 2);
  const width = Math.max(1, Math.round(rect.width));
  const height = Math.max(1, Math.round(rect.height));
  if (width === field.width && height === field.height) {
    return;
  }
  const shown = field.width > 0;
  field.width = width;
  field.height = height;
  canvas.width = Math.round(width * ratio);
  canvas.height = Math.round(height * ratio);
  field.context.setTransform(ratio, 0, 0, ratio, 0, 0);
  field.tints = buildPixels(width, height, field.palette.colors.length, shown);
}

/** Runs the field on `canvas`, sized to and listening on `host`, until the returned stop. */
export function startPixelField(
  canvas: HTMLCanvasElement,
  host: HTMLElement,
  context: CanvasRenderingContext2D,
  playing: () => boolean,
): { wake: () => void; stop: () => void } {
  const field: Field = {
    context,
    reduce: window.matchMedia("(prefers-reduced-motion: reduce)").matches,
    palette: readPalette(),
    width: 0,
    height: 0,
    tints: [],
    clock: 0,
    twinkleTime: 0,
    pointer: { x: 0, y: 0, hovering: false },
    spot: { x: 0, y: 0, vx: 0, vy: 0, power: 0 },
    pulses: [],
  };
  let frame = 0;
  let last = 0;
  let visible = true;

  const tick = (now: number) => {
    frame = 0;
    const dt = last === 0 ? 1 / 60 : Math.min(0.05, (now - last) / 1000);
    last = now;
    field.clock += dt;
    field.twinkleTime += playing() ? dt : 0;
    move(field, dt);
    draw(field, dt);
    if (visible && moving(field, playing())) {
      frame = requestAnimationFrame(tick);
    } else {
      last = 0;
    }
  };
  const wake = () => {
    if (frame === 0 && visible) {
      frame = requestAnimationFrame(tick);
    }
  };

  resize(field, canvas, host);
  Object.assign(field.pointer, { x: field.width / 2, y: field.height / 2 });
  Object.assign(field.spot, { x: field.width / 2, y: field.height / 2 });
  const resizer = new ResizeObserver(() => {
    resize(field, canvas, host);
    wake();
  });
  resizer.observe(host);
  const theme = new MutationObserver(() => {
    field.palette = readPalette();
    wake();
  });
  theme.observe(document.documentElement, { attributes: true, attributeFilter: ["class"] });
  const sight = new IntersectionObserver((entries) => {
    visible = entries.some((entry) => entry.isIntersecting);
    wake();
  });
  sight.observe(host);
  const unlisten = listenPointer(host, field, wake);
  wake();

  return {
    wake,
    stop: () => {
      visible = false;
      cancelAnimationFrame(frame);
      resizer.disconnect();
      theme.disconnect();
      sight.disconnect();
      unlisten();
    },
  };
}
