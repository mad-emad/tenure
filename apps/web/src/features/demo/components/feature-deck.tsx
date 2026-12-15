"use client";

import { PauseIcon } from "@solar-icons/react/linear/pause";
import { PlayIcon } from "@solar-icons/react/linear/play";
import { type RefObject, useEffect, useRef, useState } from "react";
import { Card } from "@/components/ui/card";
import { IconButton } from "@/components/ui/icon-button";
import { type DeckMotion, deckMotion, release } from "./deck-motion";
import { listenDeck, settle } from "./deck-pointer";
import { features } from "./feature-cards";
import { PixelField } from "./pixel-field";

// How long the deck rests on a card once it has landed, in milliseconds.
const pace = 3000;
// The depth of React Bits' Depth Carousel: each card behind the front one steps aside, back and
// turns a little, and darkens into the panel; the front card leaves forward and fades.
const spread = 76;
const depth = 130;
const tilt = 14;

const clamp = (value: number, min: number, max: number) => Math.min(Math.max(value, min), max);

function smoothstep(edge0: number, edge1: number, value: number): number {
  const t = clamp((value - edge0) / (edge1 - edge0), 0, 1);
  return t * t * (3 - 2 * t);
}

// Where card `index` stands when the deck has turned `position` times, written straight to the
// element every frame, so no render runs while the cards move.
function place(card: HTMLElement, index: number, position: number, aside: number) {
  const count = features.length;
  let offset = (((index - position) % count) + count) % count;
  if (offset > count / 2) {
    offset -= count;
  }
  const back = Math.max(0, offset);
  const opacity = offset < 0 ? Math.max(0, 1 + offset) : 1 - smoothstep(1.6, 2.45, offset);
  card.style.transform = `translate(-50%, -50%) translateX(${(aside * spread * offset).toFixed(2)}px) translateZ(${(-depth * offset).toFixed(2)}px) rotateY(${(aside * tilt * clamp(offset, 0, 1)).toFixed(3)}deg)`;
  card.style.opacity = opacity.toFixed(3);
  card.style.zIndex = String(Math.round(100 - offset * 10));
  card.style.setProperty("--shade", clamp(back * 0.24, 0, 0.7).toFixed(3));
  card.style.setProperty("--blur", `${Math.min(3, back * 1.25).toFixed(2)}px`);
  card.style.setProperty("--front", Math.abs(offset) < 0.5 ? "1" : "0");
  // A card that has left, or faded into the back, stays in place but must not catch the pointer.
  card.style.pointerEvents = opacity < 0.5 ? "none" : "";
}

// Hovering a card holds the deck; dragging catches it, even mid-turn, and moves it with the
// pointer, one card per 80% of a card's width. On release it springs to the nearest card, or to
// the next one for a flick, carrying the flick's speed; the rest before the next turn starts only
// once it has landed and the pointer has left.
function useDeckPointer(
  deck: RefObject<HTMLDivElement | null>,
  motion: RefObject<DeckMotion | null>,
) {
  useEffect(() => {
    const element = deck.current;
    if (element === null) {
      return undefined;
    }
    let from = 0;
    let heading = 0;
    let hovering = false;
    const step = (dx: number) => {
      const aside = getComputedStyle(element).direction === "rtl" ? -1 : 1;
      const width = element.querySelector<HTMLElement>(".deck-card")?.offsetWidth ?? 320;
      return (aside * dx) / (width * 0.8);
    };
    return listenDeck(element, {
      hover: (over) => {
        hovering = over;
        motion.current?.hold(over);
      },
      start: () => {
        motion.current?.hold(true);
        ({ position: from, heading } = motion.current?.grab() ?? { position: 0, heading: 0 });
      },
      move: (dx) => motion.current?.drag(from - step(dx)),
      end: (dx, velocity) => {
        const speed = -step(velocity);
        motion.current?.turnTo(settle(heading, -step(dx), speed), release, speed * 1000);
        motion.current?.hold(hovering);
      },
    });
  }, [deck, motion]);
}

// Turns the deck while `playing`, resting `pace` on each card, placing each card per frame.
function useDeck(playing: boolean) {
  const cards = useRef<(HTMLElement | null)[]>([]);
  const deck = useRef<HTMLDivElement>(null);
  const motion = useRef<DeckMotion | null>(null);

  useEffect(() => {
    const layout = (position: number) => {
      const aside =
        deck.current !== null && getComputedStyle(deck.current).direction === "rtl" ? -1 : 1;
      cards.current.forEach((card, index) => {
        if (card !== null) {
          place(card, index, position, aside);
        }
      });
    };
    const created = deckMotion(layout, pace);
    motion.current = created;
    layout(0);
    return () => {
      created.stop();
      motion.current = null;
    };
  }, []);

  useEffect(() => {
    motion.current?.play(playing);
  }, [playing]);

  useDeckPointer(deck, motion);

  return { cards, deck };
}

// The features as a depth carousel over a field of pixels (10-interface.md UI-76): every few
// seconds the front card steps forward and away and the next comes to the front. Hovering holds
// the cards, a drag turns them by hand, and the button stops both the cards and the pixels; under reduced motion they stay
// still. The cards are a picture of the product with made-up figures, so a screen reader gets one
// sentence instead.
export function FeatureDeck() {
  const [playing, setPlaying] = useState(true);
  const { cards, deck } = useDeck(playing);

  return (
    <aside aria-label="Features" className="stage-showcase">
      <PixelField playing={playing} />
      <p className="sr-only">Leave, attendance, approvals, payslips and hiring.</p>
      <div ref={deck} aria-hidden className="deck">
        {features.map(({ title, meta, accent, Body }, index) => (
          <Card
            key={title}
            ref={(card: HTMLDivElement | null) => {
              cards.current[index] = card;
            }}
            className="deck-card @container"
            data-accent={accent}
          >
            <span className="deck-glare" />
            <div className="flex items-center gap-2">
              <span className="text-base font-semibold">{title}</span>
              <span className="ms-auto text-xs text-muted-foreground">{meta}</span>
            </div>
            <div className="flex min-h-0 flex-1 flex-col">
              <Body />
            </div>
          </Card>
        ))}
      </div>
      <IconButton
        label={playing ? "Pause the cards" : "Play the cards"}
        className="absolute end-4 bottom-4 text-muted-foreground motion-reduce:hidden"
        onClick={() => setPlaying(!playing)}
      >
        {playing ? <PauseIcon aria-hidden /> : <PlayIcon aria-hidden />}
      </IconButton>
    </aside>
  );
}
