import type { DayKind, YearModel } from "./year-model";

// How the made-up year is laid out and painted on its canvas. On a wide screen time runs across
// and people run down; on a phone the picture turns, with today at the top and the year below.

export type YearFocus = "work" | "annual" | "sick" | "holiday" | "joined" | null;

export type YearLayout = {
  horizontal: boolean;
  width: number;
  height: number;
  /** The room kept for labels: departments on a wide screen, months on a phone. */
  gutter: number;
  /** The band for months above the cells of a wide screen. */
  axis: number;
  /** A day's size along time, and a person's size across it. */
  cell: number;
  lane: number;
  laneAt: number[];
};

type YearPalette = Record<"work" | "ahead" | "annual" | "sick" | "holiday", string> & {
  join: string;
  ink: string;
  text: string;
  line: string;
  font: string;
};

const groupGap = { horizontal: 8, vertical: 4 };

export function layoutYear(width: number, model: YearModel): YearLayout {
  const horizontal = width >= 720;
  const gap = horizontal ? groupGap.horizontal : groupGap.vertical;
  const gutter = horizontal ? (width >= 1000 ? 152 : 0) : 44;
  const axis = horizontal ? 22 : 0;
  const gaps = (model.groups.length - 1) * gap;
  const lane = horizontal ? (width >= 1360 ? 8 : 7) : (width - gutter - gaps) / model.rows.length;
  const cell = horizontal ? (width - gutter) / model.length : 3;
  const laneAt: number[] = [];
  let offset = 0;
  for (const [index, group] of model.groups.entries()) {
    for (let row = 0; row < group.count; row += 1) {
      laneAt.push(offset + row * lane);
    }
    offset += group.count * lane + (index < model.groups.length - 1 ? gap : 0);
  }
  const height = horizontal ? axis + offset : model.length * cell;
  return { horizontal, width, height, gutter, axis, cell, lane, laneAt };
}

/** A day's place along time: left to right on a wide screen, today-first downwards on a phone. */
function along(layout: YearLayout, model: YearModel, day: number): number {
  return layout.horizontal
    ? layout.gutter + day * layout.cell
    : (model.length - 1 - day) * layout.cell;
}

/** The row and day under a point of the canvas, if any. */
export function cellAt(
  layout: YearLayout,
  model: YearModel,
  point: { x: number; y: number },
): { row: number; day: number } | null {
  const time = layout.horizontal
    ? (point.x - layout.gutter) / layout.cell
    : model.length - point.y / layout.cell;
  const across = layout.horizontal ? point.y - layout.axis : point.x - layout.gutter;
  const day = Math.floor(time);
  const row = layout.laneAt.findIndex((at) => across >= at && across < at + layout.lane);
  return row < 0 || day < 0 || day >= model.length ? null : { row, day };
}

// A steady number between 0 and 1 for a cell, so worked days differ a little like real hours do.
function grain(row: number, day: number): number {
  const mixed = Math.sin(row * 127.1 + day * 311.7) * 43_758.5453;
  return mixed - Math.floor(mixed);
}

function colourOf(kind: DayKind, palette: YearPalette): string | null {
  return kind === "none" || kind === "weekend" ? null : palette[kind];
}

type Paint = {
  context: CanvasRenderingContext2D;
  model: YearModel;
  layout: YearLayout;
  palette: YearPalette;
  focus: YearFocus;
  /** How much of the picture is drawn yet, from 0 to 1, for the opening wipe. */
  reveal: number;
};

/** A cell's colour and strength, or null for a day that leaves the page bare. */
function inkOf(paint: Paint, row: number, day: number): { colour: string; alpha: number } | null {
  const { model, palette, focus } = paint;
  const kind = model.rows[row]?.days[day] ?? "none";
  const joined = model.rows[row]?.joinedAt === day;
  const colour = joined ? palette.join : colourOf(kind, palette);
  if (colour === null) {
    return null;
  }
  const lit = focus === null || focus === (joined ? "joined" : kind);
  const hours = kind === "work" && !joined ? 0.5 + grain(row, day) * 0.5 : 1;
  return { colour, alpha: (lit ? 1 : 0.16) * hours };
}

function paintCells(paint: Paint): void {
  const { context, model, layout, reveal } = paint;
  const shown = Math.ceil(model.length * reveal);
  const thin = layout.cell > 3 ? 1 : 0.5;
  for (const [row, lane] of layout.laneAt.entries()) {
    for (let day = 0; day < model.length; day += 1) {
      const order = layout.horizontal ? day : model.length - 1 - day;
      const ink = order < shown ? inkOf(paint, row, day) : null;
      if (ink === null) {
        continue;
      }
      context.globalAlpha = ink.alpha;
      context.fillStyle = ink.colour;
      const at = along(layout, model, day);
      if (layout.horizontal) {
        context.fillRect(at, layout.axis + lane, layout.cell - thin, layout.lane - 1);
      } else {
        context.fillRect(layout.gutter + lane, at, layout.lane - 0.75, layout.cell - thin);
      }
    }
  }
  context.globalAlpha = 1;
}

function paintAxis({ context, model, layout, palette }: Paint): void {
  context.font = `500 11px ${palette.font}`;
  context.textBaseline = "middle";
  context.fillStyle = palette.text;
  for (const { at, label } of model.months) {
    const place = along(layout, model, at);
    if (layout.horizontal) {
      context.fillText(label, place + 2, 8);
    } else {
      context.fillText(label, 0, place + layout.cell - 8);
    }
  }
}

function paintLabels({ context, model, layout, palette }: Paint): void {
  if (!layout.horizontal || layout.gutter === 0) {
    return;
  }
  context.font = `500 12px ${palette.font}`;
  context.textBaseline = "top";
  context.fillStyle = palette.text;
  for (const group of model.groups) {
    const top = layout.axis + (layout.laneAt[group.from] ?? 0);
    context.fillText(group.department, 0, group.count === 1 ? top - 3 : top);
  }
}

function paintToday({ context, model, layout, palette, reveal }: Paint): void {
  if (reveal < 1) {
    return;
  }
  const edge = along(layout, model, model.today) + (layout.horizontal ? layout.cell : 0);
  context.font = `600 11px ${palette.font}`;
  context.textBaseline = "middle";
  context.fillStyle = palette.line;
  if (layout.horizontal) {
    context.fillRect(edge - 0.5, layout.axis - 6, 1, layout.height - layout.axis + 6);
    context.fillStyle = palette.ink;
    context.textAlign = "center";
    context.fillText("Today", edge, 8);
    context.textAlign = "start";
  } else {
    context.fillRect(layout.gutter - 4, edge - 0.5, layout.width - layout.gutter + 4, 1);
    context.fillStyle = palette.ink;
    context.fillText("Today", 0, edge);
  }
}

/** Paints the whole picture. The canvas is already scaled to CSS pixels. */
export function paintYear(paint: Paint): void {
  const { context, layout } = paint;
  context.clearRect(0, 0, layout.width, layout.height);
  paintCells(paint);
  paintAxis(paint);
  paintLabels(paint);
  paintToday(paint);
}
