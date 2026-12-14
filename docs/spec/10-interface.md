# 10 Interface

This chapter fixes how Tenure looks and behaves on screen: the visual identity as exact tokens, the components that are built once and reused, the rules every page follows, responsive behaviour, right-to-left readiness, the accessibility baseline and the frontend performance rules. Everyone who writes code under `apps/web` reads it, and the author of the shared component package reads all of it before writing a line.

Daybreak A (D80) governs the shared authentication layout. Other surfaces keep the D47 defaults until their own rollout. This chapter records the implemented scope.

Requirement IDs use the prefixes `UI` (identity, components, pages, responsive, right-to-left), `A11Y` (accessibility) and `PERF` (frontend performance). Lint rules that enforce these requirements are configured in `06-tooling.md`; this chapter states the rule, that chapter makes it fail the build.

## 1. Foundations

**UI-01.** The web app is styled with Tailwind CSS 4, configured in CSS (an `@theme` block in the one global stylesheet). There is no JavaScript Tailwind config. Component primitives are generated with the shadcn CLI on the unified Radix package and then re-themed with the tokens of this chapter; icons follow UI-17; toasts from `sonner`; theme switching from `next-themes`; charts from Recharts through the shadcn chart wrapper; the org chart from `react-d3-tree`. Exact versions are in `06-tooling.md`.

**UI-02.** Every colour, radius, shadow and font used by a component comes from a token in this chapter. Raw palette classes (`text-red-500`, `bg-neutral-100`, `text-gray-400`), hex or `rgb()` literals and arbitrary colour values are not allowed outside the token stylesheet, the chart configuration and the favicon source. Tailwind's default colour palette is removed from the theme (`--color-*: initial`) so that a raw palette class does not even compile to a colour.

**UI-03.** Tokens use the shadcn names (`background`, `card`, `primary`, `muted-foreground`, `border`, `ring`, `sidebar-*`, `chart-*`) so that generated primitives work unchanged. Colour values are stored as HSL triplets in CSS custom properties on `:root` (light) and `.dark` (dark), exactly as listed, and exposed to Tailwind through `@theme inline` as `hsl(var(--name))`. They are not converted to another colour format, because a conversion risks drift and changes nothing visible.

## 2. Colour tokens

### 2.1 Base tokens

Values are HSL triplets (hue, saturation, lightness), with the hex they compute to.

| Token | Light | Light hex | Dark | Dark hex | Used for |
|---|---|---|---|---|---|
| `background` | `0 0% 100%` | `#ffffff` | `240 10% 3.9%` | `#09090b` | Page background |
| `foreground` | `240 10% 3.9%` | `#09090b` | `0 0% 98%` | `#fafafa` | Body text |
| `card` | `0 0% 100%` | `#ffffff` | `240 10% 3.9%` | `#09090b` | Cards inside the app |
| `card-foreground` | `240 10% 3.9%` | `#09090b` | `0 0% 98%` | `#fafafa` | Text on cards |
| `popover` | `0 0% 100%` | `#ffffff` | `240 10% 3.9%` | `#09090b` | Menus, popovers, dialogs, sheets |
| `popover-foreground` | `240 10% 3.9%` | `#09090b` | `0 0% 98%` | `#fafafa` | Text on them |
| `primary` | `240 5.9% 10%` | `#18181b` | `0 0% 98%` | `#fafafa` | Primary buttons, active marks |
| `primary-foreground` | `0 0% 98%` | `#fafafa` | `240 5.9% 10%` | `#18181b` | Text on primary |
| `secondary` | `240 4.8% 95.9%` | `#f4f4f5` | `240 3.7% 15.9%` | `#27272a` | Secondary buttons |
| `secondary-foreground` | `240 5.9% 10%` | `#18181b` | `0 0% 98%` | `#fafafa` | Text on secondary |
| `muted` | `240 4.8% 95.9%` | `#f4f4f5` | `240 3.7% 15.9%` | `#27272a` | Quiet surfaces, skeletons, tab strips |
| `muted-foreground` | **`240 3.9% 40%`** | **`#62626a`** | `240 5% 64.9%` | `#a1a1aa` | Helper text, captions, table headers |
| `accent` | `240 4.8% 95.9%` | `#f4f4f5` | `240 3.7% 15.9%` | `#27272a` | Hover and selected backgrounds |
| `accent-foreground` | `240 5.9% 10%` | `#18181b` | `0 0% 98%` | `#fafafa` | Text on accent |
| `destructive` | **`0 73.7% 41.8%`** | **`#b91c1c`** | `0 62.8% 30.6%` | `#7f1d1d` | Destructive button fill only (never text) |
| `destructive-foreground` | `0 0% 98%` | `#fafafa` | `0 0% 98%` | `#fafafa` | Text on destructive buttons |
| `border` | `240 40% 86%` | `#cdcdea` | `240 3.7% 15.9%` | `#27272a` | Thin lines: card outlines, table rows, separators (the lavender tint) |
| `input` | `240 5.9% 90%` | `#e4e4e7` | `240 3.7% 15.9%` | `#27272a` | Form-control outlines |
| `ring` | `240 5.9% 10%` | `#18181b` | `240 4.9% 83.9%` | `#d4d4d8` | Focus ring |

The two values in bold changed (D47): light `destructive` was `0 84.2% 60.2%` and light `muted-foreground` was `240 3.8% 46.1%`. White text on the previous red measured 3.6:1 and helper text on the `muted` surface 4.4:1; the new values measure 6.2:1 and 5.5:1. Every other value is unchanged.

**UI-04.** The lavender `border` stays in light mode and `input` stays grey, so cards and table lines carry a faint lavender tint while form fields are plain grey (D47). The global base style sets `border-color: hsl(var(--border))` on every element, because Tailwind 4's default border colour (`currentColor`) would otherwise change every outline.

**UI-70.** The grey `input` outline and the lavender `border` keep their colours as a documented exception to the 3:1 non-text contrast guideline of WCAG 2.2 (D65): on white they measure 1.3:1 and 1.6:1. Everything else still meets WCAG 2.2 AA: text (UI-05, A11Y-05), the focus ring (A11Y-09) and meaningful graphical marks (UI-07). Every form control therefore also has a visible label (A11Y-07), and the contrast test skips these two tokens.

### 2.2 Sidebar tokens

| Token | Light | Light hex | Dark | Dark hex |
|---|---|---|---|---|
| `sidebar` (background) | `0 0% 98%` | `#fafafa` | `240 5.9% 10%` | `#18181b` |
| `sidebar-foreground` | `240 5.3% 26.1%` | `#3f3f46` | `240 4.8% 95.9%` | `#f4f4f5` |
| `sidebar-primary` | `240 5.9% 10%` | `#18181b` | `224.3 76.3% 48%` | `#1d4ed8` |
| `sidebar-primary-foreground` | `0 0% 98%` | `#fafafa` | `0 0% 100%` | `#ffffff` |
| `sidebar-accent` | `240 4.8% 95.9%` | `#f4f4f5` | `240 3.7% 15.9%` | `#27272a` |
| `sidebar-accent-foreground` | `240 5.9% 10%` | `#18181b` | `240 4.8% 95.9%` | `#f4f4f5` |
| `sidebar-border` | `220 13% 91%` | `#e5e7eb` | `240 3.7% 15.9%` | `#27272a` |
| `sidebar-ring` | `217.2 91.2% 59.8%` | `#3b82f6` | `217.2 91.2% 59.8%` | `#3b82f6` |

The blue sidebar primary in dark mode and the blue sidebar focus ring are part of the identity and stay.

### 2.3 Status tokens (new names, existing colours)

Status colour comes only from five tones, each with three tokens: `-subtle` (the label's background), `-foreground` (text and icons in that tone, on the subtle background or on the page) and `-line` (the dashed outline). The hues are the families already on screen: green, amber, blue, red and zinc.

| Tone | Token | Light | Light hex | Dark | Dark hex |
|---|---|---|---|---|---|
| success | `success-subtle` | `138.5 76.5% 96.7%` | `#f0fdf4` | `144.9 80.4% 10%` | `#052e16` |
| | `success-foreground` | `142.4 71.8% 29.2%` | `#15803d` | `141.9 69.2% 58%` | `#4ade80` |
| | `success-line` | `141 78.9% 85.1%` | `#bbf7d0` | `143.8 61.2% 20.2%` | `#14532d` |
| warning | `warning-subtle` | `54.5 91.7% 95.3%` | `#fefce8` | `26 83.3% 14.1%` | `#422006` |
| | `warning-foreground` | `35.5 91.7% 32.9%` | `#a16207` | `47.9 95.8% 53.1%` | `#facc15` |
| | `warning-line` | `52.8 98.3% 76.9%` | `#fef08a` | `28.4 72.5% 25.7%` | `#713f12` |
| info | `info-subtle` | `213.8 100% 96.9%` | `#eff6ff` | `226.2 57% 21%` | `#172554` |
| | `info-foreground` | `224.3 76.3% 48%` | `#1d4ed8` | `213.1 93.9% 67.8%` | `#60a5fa` |
| | `info-line` | `213.3 96.9% 87.3%` | `#bfdbfe` | `224.4 64.3% 32.9%` | `#1e3a8a` |
| danger | `danger-subtle` | `0 85.7% 97.3%` | `#fef2f2` | `0 74.7% 15.5%` | `#450a0a` |
| | `danger-foreground` | `0 73.7% 41.8%` | `#b91c1c` | `0 90.6% 70.8%` | `#f87171` |
| | `danger-line` | `0 96.3% 89.4%` | `#fecaca` | `0 62.8% 30.6%` | `#7f1d1d` |
| neutral | `neutral-subtle` | `0 0% 98%` | `#fafafa` | `240 5.9% 10%` | `#18181b` |
| | `neutral-foreground` | `240 5.2% 33.9%` | `#52525b` | `240 5% 64.9%` | `#a1a1aa` |
| | `neutral-line` | `240 5.9% 90%` | `#e4e4e7` | `240 5.3% 26.1%` | `#3f3f46` |

**UI-05.** Every `-foreground` reaches at least 4.5:1 against its own `-subtle` and against `background`, in both themes. Measured on `-subtle`: light success 4.8, warning 4.8, info 6.2, danger 5.9, neutral 7.4; dark success 8.6, warning 9.5, info 5.8, danger 5.8, neutral 6.9. Any later change to these values must keep this property; the web unit test `apps/web/src/styles/contrast.test.ts` ([07-testing.md](07-testing.md)) computes the ratios of every pair this chapter lists from the stylesheet. The test checks text pairs and the focus ring; it does not check `input` or `border`, which are the documented exception of UI-70.

**UI-06.** Text that means "error" or "danger" (form errors, a refusal message, a destructive menu item's label) uses `danger-foreground`, never `destructive`. `destructive` is a button fill only, because as text on the dark page it measures 2:1.

### 2.4 Tag colours: the eight colours people pick

Where a person chooses a colour (a shift, a leave policy, an expense category, an asset type), they choose one of eight named colours (D47). The stored value is the name, not a colour code; `03-data-model.md` defines the field. The default for a new record is `blue`.

| Name | Token | Light | Light hex | Dark | Dark hex |
|---|---|---|---|---|---|
| Red | `tag-red` | `0 72.2% 50.6%` | `#dc2626` | `0 90.6% 70.8%` | `#f87171` |
| Orange | `tag-orange` | `20.5 90.2% 48.2%` | `#ea580c` | `27 96% 61%` | `#fb923c` |
| Amber | `tag-amber` | `32.1 94.6% 43.7%` | `#d97706` | `43.3 96.4% 56.3%` | `#fbbf24` |
| Emerald | `tag-emerald` | `161.4 93.5% 30.4%` | `#059669` | `158.1 64.4% 51.6%` | `#34d399` |
| Cyan | `tag-cyan` | `191.6 91.4% 36.5%` | `#0891b2` | `187.9 85.7% 53.3%` | `#22d3ee` |
| Blue | `tag-blue` | `221.2 83.2% 53.3%` | `#2563eb` | `213.1 93.9% 67.8%` | `#60a5fa` |
| Violet | `tag-violet` | `262.1 83.3% 57.8%` | `#7c3aed` | `255.1 91.7% 76.3%` | `#a78bfa` |
| Pink | `tag-pink` | `333.3 71.4% 50.6%` | `#db2777` | `328.6 85.5% 70.2%` | `#f472b6` |

**UI-07.** Tag colours are used only for graphical marks: a dot, a short bar at the start edge of a row or calendar cell, a category icon. They are never the colour of text, because several of them are below 4.5:1 on white. Every tag mark reaches at least 3:1 against `card` in both themes (lowest: light amber 3.2:1). The name of the thing marked is always written next to the mark in `foreground`.

### 2.5 Chart tokens

| Token | Light | Light hex | Dark | Dark hex |
|---|---|---|---|---|
| `chart-1` | `12 76% 61%` | `#e76e50` | `220 70% 50%` | `#2662d9` |
| `chart-2` | `173 58% 39%` | `#2a9d90` | `160 60% 45%` | `#2eb88a` |
| `chart-3` | `197 37% 24%` | `#274754` | `30 80% 55%` | `#e88c30` |
| `chart-4` | `43 74% 66%` | `#e8c468` | `280 65% 60%` | `#af57db` |
| `chart-5` | `27 87% 67%` | `#f4a462` | `340 75% 55%` | `#e23670` |
| `chart-6` (new) | `262.1 83.3% 57.8%` | `#7c3aed` | `187.9 85.7% 53.3%` | `#22d3ee` |
| `chart-7` (new) | `191.6 91.4% 36.5%` | `#0891b2` | `82.7 77.8% 55.5%` | `#a3e635` |
| `chart-8` (new) | `240 3.8% 46.1%` | `#71717a` | `240 5% 64.9%` | `#a1a1aa` |

**UI-08.** Charts read only `chart-1` … `chart-8` and the status tokens. A single-series chart (the sign-in activity card) uses `chart-1`. A chart whose series are statuses (asset condition, expense status) uses the status `-foreground` tokens. A chart with more than eight series groups the smallest into "Other" (`chart-8`).

### 2.6 Surface tokens for signature elements

| Token | Light | Light hex | Dark | Dark hex | Used for |
|---|---|---|---|---|---|
| `frame` | `0 0% 96.1%` | `#f5f5f5` | `0 0% 9%` | `#171717` | The framed page title's box |
| `frame-dot` | `0 0% 32.2%` | `#525252` | `0 0% 100%` | `#ffffff` | The four corner dots of the title frame, always drawn at 20% opacity |
| `glass` | `0 0% 100%` | `#ffffff` | `0 0% 14.9%` | `#262626` | Toast panel, drawn at 85% opacity with a 10 px backdrop blur |
| `overlay` | `0 0% 0%` | `#000000` | `0 0% 0%` | `#000000` | Dialog and sheet backdrop, drawn at 80% opacity with a 4 px backdrop blur |

## 3. Type, shape, space and motion

### 3.1 Font

**UI-09.** One typeface: **Inter**, as a variable font (weights 400 to 700) in WOFF2, Latin subset, checked into `apps/web/src/app/fonts/` (owned by WP-02) with its SIL Open Font License file, and loaded with `next/font/local` (`display: "swap"`, CSS variable `--font-sans`, fallback `ui-sans-serif, system-ui, sans-serif`). The build makes no network request for fonts, so a self-hoster's image builds offline. `body` uses `font-sans antialiased`.

**UI-10.** The type scale. No other size, and no arbitrary size such as `text-[10px]`.

| Role | Classes | Size / line height |
|---|---|---|
| Page title (`h1`, inside the title frame) | `text-2xl md:text-3xl font-semibold leading-none` | 24 px, 30 px from `md` |
| Auth heading | Mist responsive heading, weight 590, 1.16 line height | 32 px, 40 px from `md`, 30 px on short phones and 24 px when the art is hidden |
| Auth text inputs | 1 rem text, 3.125 rem minimum height, 2.75 rem when the scene is hidden | 16 px text, 50 or 44 px control |
| Page description | `text-sm text-muted-foreground text-balance` | 14 / 20 px |
| Section title (`h2`) | `text-lg font-semibold` | 18 / 28 px |
| Card title (`h3`) | `text-base font-semibold leading-none tracking-tight` | 16 px |
| Stat value | `text-2xl font-semibold tabular-nums` | 24 / 32 px |
| Body, table cells, inputs, buttons | `text-sm` (buttons and labels `font-medium`) | 14 / 20 px |
| Caption, meta, status labels, badges | `text-xs` (`text-muted-foreground` for captions) | 12 / 16 px |

**UI-11.** Figures that are compared or summed (money, hours, day counts, balances, counts in stat cards and table columns) use `tabular-nums`, and numeric table columns are aligned to the end edge.

**UI-12.** Interface text is sentence case: headings, buttons, menu items, tabs, labels. No uppercase transform on any control.

### 3.2 Radius

**UI-13.** Three radius steps plus a pill (D47). The base is `--radius: 0.75rem` (12 px), declared once.

| Class | Value | Used for |
|---|---|---|
| `rounded-sm` | 8 px (`radius − 4px`) | Title frame, tab triggers, small controls inside other controls, checkboxes |
| `rounded-md` | 10 px (`radius − 2px`) | Buttons, inputs, selects, menus, menu items, tab strips, skeletons |
| `rounded-lg` | 12 px (`radius`) | Cards, dialogs, sheets' inner edge, popovers, toasts |
| `rounded-full` | pill | Avatars, dots, pill badges, the theme toggle's dot |

The theme block resets Tailwind's radius scale (`--radius-*: initial`) and defines only `--radius-sm`, `--radius-md`, `--radius-lg` and `--radius-full`, so `rounded-xl`, bare `rounded`, `rounded-xs` and arbitrary radius values do not exist. This matters because in Tailwind 4 `rounded-xl` would be 16 px and quietly grow every element still using it. The status label (UI-24) is square on purpose and uses no radius.

### 3.3 Elevation

**UI-14.** Two shadows, defined as tokens and exposed as the only shadow utilities (the theme resets `--shadow-*`):

| Utility | Value | Used for |
|---|---|---|
| `shadow-card` | `0 1px 2px 0 rgb(0 0 0 / 0.05)` | Cards (always together with a `border` outline), active tab triggers, the sticky app header once the page has scrolled |
| `shadow-overlay` | `0 10px 15px -3px rgb(0 0 0 / 0.1), 0 4px 6px -4px rgb(0 0 0 / 0.1)` | Dialogs, sheets, popovers, menus, the command search |

Everything else is flat. (Tailwind 4 renamed its shadow scale, so the old class names would map to different shadows; named tokens avoid that trap.)

### 3.4 Spacing and widths

**UI-15.** Spacing uses Tailwind's default 4 px scale. Feature code uses whole steps only; half steps (`gap-1.5`, `px-2.5`) are allowed only inside the generated primitives of the shared `ui` folder, where the component library uses them. Arbitrary pixel values are not allowed outside a short allowlist kept in the lint configuration (the sidebar widths, the active-entry bar, the dashed status line).

| Spacing role | Value |
|---|---|
| Page gutter (inline) | 16 px; 24 px from `md` (`px-4 md:px-6`) |
| Page bottom padding | 16 px; 24 px from `md` |
| Gap between page header and content, and between sections | 24 px (`gap-6`) |
| Card padding | 16 px; 24 px from `md` (`p-4 md:p-6`) |
| Gap between form fields | 16 px (`gap-4`) |
| Gap between label and control | 8 px (`gap-2`) |
| Inline gap (icon and text, buttons in a row) | 8 px (`gap-2`) |
| Dialog padding and gap | 24 px (`p-6 gap-4`) |
| Page content width | `max-w-6xl` (1152 px), centred; a `wide` page variant drops the cap for wide tables |

### 3.5 Breakpoints

**UI-16.** Tailwind's default breakpoints, mobile first, no custom screens: `sm` 640 px, `md` 768 px, `lg` 1024 px, `xl` 1280 px, `2xl` 1536 px. The one JavaScript "is phone" check uses 768 px, matching `md`.

### 3.6 Icons

**UI-17.** Phosphor Icons (`@phosphor-icons/react`) is the icon library for new work (D81). Auth, its pickers, loading and notifications use Phosphor. Import individual modules. Older screens retain their Lucide icons until migrated. Default size 16 px, 20 px for credential fields and toast icons, 24 px for the auth theme glyph, 32 px for empty and error states. Decorative icons are hidden from accessibility APIs. Name the containing control (A11Y-03). The theme glyph adapts the Phosphor filled paths for interpolation and retains the licence in `apps/web/PHOSPHOR-LICENSE.txt`.

### 3.7 Motion

**UI-18.** Transitions last 150 ms (hover, focus, colour) or 200 ms (open and close of menus, dialogs, sheets, accordions), with `ease-out`, and every transition and animation is written under `motion-safe:` or switched off by a global `prefers-reduced-motion: reduce` rule. With motion allowed, the auth landscape takes 2.05 seconds on entry and 2.2 seconds on a theme change. Its SVG morph takes 620 ms (UI-31, UI-33). The other exception to the durations is the theme toggle's sun-and-moon dot (UI-33), which keeps its 500 ms change. No animation library is used; open and close animations come from `tw-animate-css` as the component library expects, and theme changes disable transitions for the switch itself (`next-themes` `disableTransitionOnChange`).

### 3.8 Wordmark, tab icon and manifest

**UI-19.** Auth uses the original Daybreak signature, including the off-centre sun and outlined Plus Jakarta Sans lettering, as a single accessible image named Tenure. Use `Wordmark` with `signature` in the auth header. Elsewhere the existing Inter text variant remains until that surface migrates (D80). The mark is never mirrored.

**UI-20.** The browser-tab icon is a tile with the letter "T" (D47): an SVG `icon.svg` with a 32 × 32 view box, a square with corner radius 8 filled `#18181b` and a centred "T" in `#fafafa`, drawn as an outlined path from Inter Semibold so it renders without the font. Inside the SVG a `prefers-color-scheme: dark` rule swaps the two colours so the tile stays visible on dark browser chrome. The same design is exported as `apple-icon.png` (180 × 180, square, no transparency) and as manifest icons of 192 and 512 px, plus a 512 px maskable icon with the letter inside the central 80%. All of them, and the manifest (`manifest.ts`), are Next.js metadata files in `apps/web/src/app/`, so nothing goes in `public/`.

**UI-21.** The web app manifest has `name` and `short_name` "Tenure", `start_url` "/", `display` "browser", `background_color` and `theme_color` `#ffffff`, and the icons of UI-20. The `theme-color` meta tag follows the active theme: `#ffffff` in light, `#09090b` in dark. Every page title is "<page title> · Tenure"; auth and landing pages use "Sign in · Tenure" and similar.

## 4. Theme

**UI-22.** The theme is light or dark. On a first visit it follows the device's `prefers-color-scheme`; once the person uses the toggle, the explicit choice is stored on that device and used from then on (D47). There is no "system" option in the interface. The class strategy is used (`.dark` on `<html>`), and the stored choice is applied before the first paint so there is no flash.

## 5. Component inventory

Build each of these once in the shared `ui` area, and use nothing else for the same job. `05-architecture.md` says where the files live. The table gives variants and when to use each; sections 5.1 to 5.5 detail the components whose look is part of the identity.

| Component | Variants | Use it for | Rules |
|---|---|---|---|
| `Button` | `default` (primary), `secondary`, `outline`, `ghost`, `destructive`, `link`; sizes `default` (40 px), `sm` (36 px), `lg` (44 px) | Every clickable action that is not a link to a page | `rounded-md`, `text-sm font-medium`, focus ring 2 px `ring` with 2 px offset. One `default` (primary) button per page header. A pending prop shows a spinner and disables it. |
| `IconButton` | sizes `default` (40 px), `sm` (36 px), `xs` (32 px); same visual variants as `Button` | Icon-only actions (row menus, close, toolbar toggles) | `label` is a required prop and becomes the accessible name and the tooltip. |
| `Badge` (pill) | `default`, `secondary`, `outline` | Counts (tab counts, unread counts) and tags (a leave policy name with its tag dot) | `rounded-full border px-2.5 py-0.5 text-xs font-semibold`. Never for a status. |
| `StatusBadge` | five tones (5.1) | Every status of a record | The dashed label of 5.1, always with text. |
| `TagDot` | eight tag colours | The colour mark of a shift, policy, category or asset type | 8 px circle, or a 3 px bar at the start edge in rows and calendar cells, next to the name. |
| `TagColorField` | — | Choosing one of the eight tag colours in a form | A radio group of eight 24 px swatches with the colour's name as each option's label, the selected one ringed. |
| `Card` | `default`; `interactive` (whole card is a link) | Grouping content inside the app | `rounded-lg border bg-card shadow-card`; header `p-4 md:p-6` with `CardTitle` (h3) and `CardDescription`. |
| `AuthCard` | — | The shared form column on sign-in, recovery, activation and setup | 5.4. |
| `TitleFrame` | — | Wrapping signed-in page titles | 5.2. Used by `PageHeader`. |
| `Page` | `default` (`max-w-6xl`), `wide` | The frame of every signed-in page | Gutter and width of UI-15. |
| `PageHeader` | with or without description, actions, tabs | The top of every signed-in page | 6.1. |
| `RouteTabs` | — | Tabs that are sibling pages of the route table (for example `/admin/leave`, `/admin/leave/policies`, `/admin/leave/balances`), each read from `lib/routes.ts` | Tab strip `rounded-md bg-muted p-1`, triggers `rounded-sm`, active trigger `bg-background shadow-card`; a count is a `Badge` inside the trigger. |
| `Tabs` | — | Tabs inside one page. Status tabs on a list are its status filter in the query string (`?status=approved`, [05-architecture.md](05-architecture.md) WEB-30); other in-page tabs (profile sections) also keep the chosen tab in the query string | Same look as `RouteTabs`. |
| `DataTable` | `default`; `selectable` (bulk actions) | Every list of records | 6.3. |
| `DataToolbar` | — | Search, filters, column visibility and bulk actions above a `DataTable` | 6.2. |
| `EmptyState` | `no-data`, `no-results` | A list, card or section with nothing to show | Icon 32 px in `muted-foreground`, one sentence, the fixing action when the viewer may take it; `no-results` offers "Clear filters". |
| `ErrorState` | `page`, `inline` | A failed load | The server's problem message (title and detail), a "Try again" button; `page` is used by the route error boundary. |
| `Skeleton`, `TableSkeleton`, `CardSkeleton`, `PageSkeleton` | — | Loading placeholders shaped like the content | `rounded-md bg-muted`, pulse only under `motion-safe`. |
| `ConfirmDialog` | `plain`, `typed` | Every destructive or irreversible action | 5.3. |
| `Dialog` | sizes `sm` (`max-w-md`), `default` (`max-w-[740px]` from `md`) | Short forms and confirmations | `rounded-lg border bg-popover p-6 gap-4 shadow-overlay`, backdrop `overlay`; full screen below `sm`; title required; close `IconButton` labelled "Close". |
| `Sheet` | side `end` (default), `bottom` on phones for filters | A read-only preview of one row; filters on phones | Width `w-full sm:max-w-md`; title required. A preview of a record that has a canonical page ends with a link "Open" to that page. |
| `FormDialog` | sizes as `Dialog` | A short form (UI-45) | A `Dialog` holding a form: title, `Field`s, `FormActions`; closes on success. |
| `FormSheet` | side `end` | A short form that edits one row while the list stays visible on wide screens (same field limit as `FormDialog`) | A `Sheet` holding a form, with the same behaviour as `FormDialog`; full screen below `sm`. |
| `Field` | text, textarea, number, select, checkbox, switch, radio group, custom control | Every form control, auth forms included | Label, optional hint, linked error (A11Y-07); the error text uses `danger-foreground`. |
| `FormSection` | — | A titled group of fields on a long form | `h2` section title, optional description, fields grid. |
| `FormActions` | — | The submit and cancel row | 6.6. |
| `Input`, `Textarea`, `Select`, `Checkbox`, `Switch`, `RadioGroup` | — | Inside `Field` | Height 40 px, `rounded-md border-input bg-background px-3 text-sm`, placeholder `muted-foreground`, focus ring as `Button`. |
| `Combobox`, `MultiSelect` | single, multiple | Choosing from a long or searchable list (people, departments) | Built on the command (combobox) primitive with listbox semantics. |
| `PersonPicker` | single, multiple | Choosing people | A `Combobox` that shows `UserCell` options. It is presentational: it receives an `onSearch(query)` function and calls no API itself. Each feature that uses it passes an `onSearch` bound to the generated employee search hook (`q`), which never returns Ended people. |
| `MentionInput` | — | Announcement posts and every comment box | Combobox semantics for the suggestion list; one implementation for announcements and record comments. It receives an `onSearch(query)` function as a prop; each feature that uses it binds it to the generated employee search hook. |
| `DateField`, `DateRangeField`, `TimeField`, `DateTimeField` | — | Every date and time entry | The calendar primitive plus a native-time input; the trigger is a real `button`; "Clear" sits beside the trigger, never inside it. Weeks start on Monday. |
| `FileUpload`, `FileList` | `image`, `document` | Every upload | Presentational: receives an `onUpload(file)` function (and, for the demo, the list of samples and an `onPickSample` function) as props and calls no API itself; the feature that owns the record binds its generated upload call. Shows progress, type and size limits, and a remove button that is always visible (not only on hover). In a demo organization the owning feature renders `SampleFilePicker` instead (`09-demo.md`). |
| `DocumentDetails` | — | Showing one document with its fields, status and history | One component for employee and organization documents. |
| `Comments` | — | Comments on announcements, companies and profiles | One thread component with one reply level, edit and delete per the rules. |
| `UserCell` | `sm`, `default` | A person in a table, card, picker or list | Avatar, name, optional second line (job title or email); links to the profile when the viewer may open it. |
| `Avatar` | 24, 32, 40, 64 px | A person's picture | `rounded-full`; initials on `muted` when there is no picture; `alt` is the person's name (empty when the name is written beside it). |
| `Money`, `DateText`, `Duration` | — | Every money amount, date, time and duration | 5.6. |
| `StatCard` | with or without trend line | A single figure on a dashboard | `Card` with caption, stat value, optional link. |
| `ChartCard` | — | A chart on a dashboard or summary | `Card` with title, a text summary, and the chart lazy-loaded inside a responsive container with a minimum height of 240 px. |
| `OrgChart` | `tree`, `list` | The org chart | `tree` is the lazy-loaded tree library from `md` up; `list` is a nested list of `UserCell`s, used below `md` and offered as a toggle on every size. |
| `ThemeToggle` | `sidebar`, `compact` | Switching light and dark | 5.5. |
| `CommandSearch` | — | Ctrl K / Cmd K search over pages and people | A command dialog fed by `lib/routes.ts` for pages; the people part lives in `features/people/` and is placed in the shell by the signed-in layout ([05-architecture.md](05-architecture.md) WEB-33). |
| `AppSidebar`, `SidebarHeader`, `NavGroup`, `UserMenu` | — | The shell | 6.9. |
| `NotificationBell` | — | The bell in the sidebar footer | Owned by `features/notifications/`, not by the shared components; the shell renders it in a slot that the signed-in group's `layout.tsx` fills ([05-architecture.md](05-architecture.md) WEB-33). |
| `AppHeader`, `Breadcrumbs` | — | The sticky header above each page | 6.9. |
| `notify` | `success`, `error`, `info`, `warning` | Reporting the result of an action | 5.7. |
| `PrintLayout` | — | Print styles for every page, and the payslip preview's print view | 6.11. |

**UI-23.** No two components do the same job. In particular there is one badge for statuses (`StatusBadge`), one pill (`Badge`), one confirmation dialog, one theme toggle, one table, one set of date fields, one file upload, one comment thread, one document details view and one toast helper. Decorative text effects (typing, scrambling, glowing or "magic" cards) are not built.

### 5.1 Status label (the dashed label) and the pill

**UI-24.** Every status of every record is shown with `StatusBadge`, and only with it (D47). It is a squared label: `text-xs font-medium`, inline padding 3 px, no vertical padding, background `<tone>-subtle`, text `<tone>-foreground`, no radius. Its outline is four 1 px dashed lines (dash 3.3 px, gap 1 px) in `<tone>-line`, one on each side, and each line overshoots the label by 3 px at both ends, so the lines cross at the corners like crop marks. Draw the lines with four absolutely positioned elements (inline SVG or CSS gradients) using logical insets, so the look is identical in both directions. The lines are decorative (`aria-hidden`).

**UI-25.** `StatusBadge` takes a status value, not a colour. It maps each status to a tone and a label through one table, which is the only place a status meets a colour. A status with no mapping fails the type check. Default mapping (status names come from `02-rules/`; a status added later picks its tone by the rule in the last column):

| Tone | Statuses | Rule |
|---|---|---|
| warning | Waiting; Invited; Expiring within 30 days; Incomplete; Checked in; Released (offer, awaiting answer) | Needs someone's action, or is not settled yet |
| success | Approved; Verified; Active; Completed (loan); Accepted; Available (asset); Present | Settled and good |
| info | Paid; Paid out; Assigned (asset); Holiday; Leave; Half-day leave; Half day | In effect, informational |
| danger | Rejected; Expired; Absent; Lost; Access suspended; Declined; Required outstanding (document) | Settled and bad, or blocking |
| neutral | Draft; Cancelled; Ended; Weekend; Not checked in; Disposed; Under maintenance | Closed, inactive or out of play |

**UI-26.** The pill `Badge` is used only for counts and tags. A pill never carries a status word, and a `StatusBadge` never carries a count.

### 5.2 The framed page title

**UI-27.** Every signed-in page's `h1` sits in the title frame (D47): an inline box as wide as the title (`w-fit`), `rounded-sm` (8 px), background `frame`, padding 8 px (`p-2`), with 2 px space above and 8 px below. On each of its four corners sits a dot: an 8 px circle (`size-2 rounded-full`) in `frame-dot` at 20% opacity, centred 2 px outside the corner (inset `-0.125rem` on the block and inline sides, written with logical properties). The title text inside uses the page-title style of UI-10 in `foreground`. The frame is static: no hover effect, no transition, no animation. A page description, when present, sits under the frame in `text-sm text-muted-foreground`.

### 5.3 The confirmation dialog

**UI-28.** One `ConfirmDialog` serves every confirmation in the product (D48). It has a title that names the action and the record ("Delete department Research?"), a sentence that says what will happen and whether it can be undone, a cancel button ("Cancel") and a confirm button whose label repeats the verb ("Delete department", "End employment", "Reject request").

**UI-29.** Two variants, chosen by this rule:

| Variant | When | Behaviour |
|---|---|---|
| `typed` | Irreversibly deleting a record that has a name (a department, company, policy, shift, holiday set, category, type, folder, document type, candidate, a person through "Cancel invitation") | Shows the record's name and a text field labelled "Type <name> to confirm". The confirm button is disabled until the field equals the name exactly, ignoring leading and trailing spaces and letter case. Focus starts in the field. |
| `plain` | Every other confirmation: deleting a record without a name (a comment, praise, an expense item), rejecting, withdrawing, cancelling a request, suspending access, revoking a permission, signing out | Focus starts on "Cancel". |

There is never a password prompt. The confirm button uses the `destructive` variant when the action removes or ends something, `default` otherwise. While the request runs, the button shows its pending state and both buttons are disabled; if the server refuses (for example "this department still has 4 people"), the dialog stays open and shows the message in `danger-foreground` above the buttons. Escape and the close button cancel. On success the dialog closes, focus returns to a sensible place (the list, since the opener may be gone), and a success toast is shown.

**UI-30.** Actions that need input beyond a yes (End employment needs a date and a reason; rejecting a request takes an optional note) use a form `Dialog` whose submit button is the confirmation; they do not open a `ConfirmDialog` on top.

### 5.4 Auth screens and the auth card

**UI-31.** The five auth routes use Daybreak A with Mist (D81). The signature and theme control remain sharp over the sky. Below `md`, the art touches the top and both sides and fades into the form with a gradient mask and progressive blur. Fit the scene to both width and available height (11–26 rem). Size the two discs against their scene, keeping the sun at the smaller of 56% of the scene width and 76% of its height, and the moon at the smaller of 41% and 56%. Do not shrink them at a viewport-height breakpoint. From `md`, the artwork occupies the end column with a 1 rem inset and 1.5 rem scene radius. Hide the landscape at 29 rem of viewport height and below, in forced colours and print. Keep the controls available. The sun and crescent enter from the right (east) and set to the left (west) regardless of text direction. Move each centre on a fixed-radius circle, easing to rest at the crest without overshoot. Counter-rotate the texture to keep the crescent’s lit edge facing the low western light. Haze stays anchored to the ridge. On a switch the previous disc sets in 1.1 s, the next rises for 1.6 s after 600 ms and the sky fades over 1.3 s. The animation never gates form entry. With reduced motion, show the final still immediately. Art and auth-specific tokens live in `daybreak.css`.

**UI-32.** `AuthCard` holds one heading and optional description above the form. The column is at most 22.75 rem. Use 14 px corners on auth fields and primary actions. `Field` with the credential variant uses the shared input with an envelope or lock. A password has a separate 44 px reveal button with a changing accessible name. Preserve the input node, label, validation, autocomplete and paste. The sign-in action is text only when idle. Keep the pending indicator and duplicate-submit prevention.

### 5.5 The theme toggle

**UI-33.** One `ThemeToggle` component, two-way, with one borderless, transparent auth button. Its filled Phosphor sun morphs into the filled moon in the same SVG and back. Keep the keyboard focus outline (D81). Elsewhere its mark is a 16 px dot: a warm gradient (`from` rose to amber, the light state) or a cool gradient (indigo to sky, the dark state), with a small circle in the surrounding surface colour biting into its top end corner in the dark state so the dot reads as a crescent moon. The change between states animates over 500 ms under `motion-safe` only.

| Variant | Where | Look | Accessible name |
|---|---|---|---|
| `sidebar` | Sidebar footer | A sidebar menu button with the dot and the label "Light mode" or "Dark mode" (the current theme); collapsed to the dot in the icon rail, with the label as tooltip | "Switch to dark mode" or "Switch to light mode" |
| `auth` | Auth header | A 44 px ghost `IconButton` with one 24 px filled glyph | Same |
| `compact` | On the landing page | A 40 px `IconButton` holding the dot | Same |

The toggle is a `button` with `aria-pressed` set to whether dark mode is on. Before the stored theme is known on the client it renders a skeleton of the same size, so the layout does not move.

### 5.6 Formatting money, dates and durations

**UI-34.** All formatting goes through one module with three components and matching functions; no feature formats on its own:

| Kind | Format (English, `en-US` locale) | Example |
|---|---|---|
| Date | `Intl.DateTimeFormat` `dateStyle: "medium"`, in the Organization's time zone | Sep 30, 2026 |
| Date range | Both ends, shortened when they share month or year | Sep 28 – Oct 2, 2026 |
| Time | `timeStyle: "short"`, Organization's time zone | 9:05 AM |
| Date and time | Date, then time | Sep 30, 2026, 9:05 AM |
| Relative (notifications, comments, audit) | `Intl.RelativeTimeFormat` up to 7 days, then the date; the exact date and time in a tooltip and the `dateTime` attribute | 3 hours ago |
| Money | `Intl.NumberFormat` with `style: "currency"` and the Organization's currency, 2 decimals | $4,250.00 |
| Hours worked | Hours and minutes | 7 h 30 min |
| Holiday work | Hours with the multiplier | 6 h × 1.50 |
| Day counts and balances | Up to two decimals, trailing zeros dropped, "day" or "days" (balances are stored with two decimals; requests are in half days) | 0.5 days, 1.67 days, 3 days |
| Country names | `Intl.DisplayNames` from ISO 3166 codes | Germany |

Dates are rendered in a `<time>` element with a machine-readable `dateTime`.

### 5.7 Toasts

**UI-35.** `notify.success / error / info / warning(title, description?)` is the only way to show a toast. The toast is a panel `rounded-lg`, width 356 px (never wider than the screen), background `glass` at 85% with a 10 px backdrop blur, a 1 px border of `foreground` at 10% opacity, `shadow-card`; on the start side a 28 px tile (`rounded-lg`, background `card`, same border) holding the tone's 20 px icon (circle-check, alert-triangle, info, alert-circle) in the tone's `-foreground`; the title in `text-sm text-foreground`, the description in `text-xs text-muted-foreground`; a close `IconButton` labelled "Close notification" on the end side. Toasts sit top centre from `md` and bottom centre below it, with at most two visible. Success and info close after 4 seconds, warning and error after 8; hovering or focusing a toast pauses it.

**UI-36.** A toast reports the result of an action (saved, approved, failed to save). It is never the only place an error is shown: field errors are shown on the fields, and a failed page load is an `ErrorState`.

## 6. Page-level rules

### 6.1 Page frame and header

**UI-37.** Every signed-in page renders `Page` → `PageHeader` → content. Content width is `max-w-6xl`, or the `wide` variant for pages whose main content is a wide table (attendance records, the people list).

**UI-38.** `PageHeader` holds exactly one `h1` (in the title frame), an optional one-line description, the page's actions at the end of the header row, and optional `RouteTabs` underneath. There is at most one primary (`default` variant) button per page, and it is the main action of the page ("Add person", "Request leave"). Breadcrumbs stay in the app header, not in the page header. The browser title equals the `h1` (UI-21).

### 6.2 Toolbar

**UI-39.** A list page puts, above its table and in this order: the search field, the filters, the column-visibility menu, and, when rows are selected, the bulk actions with the number selected. Filter, sort, search, page and page-size state lives in the URL query string, so a list can be shared and survives reload. Below `sm` the filters move into a "Filters" button that opens a bottom `Sheet`, with the number of active filters as a `Badge`.

### 6.3 Tables

**UI-40.** Every list of records is a `DataTable` with server-side paging, sorting and search (PROD-38). It renders real table markup (`table`, `thead`, `th` with `scope`, `tbody`) from `md` up. Header cells are `h-12 px-4 text-start font-medium text-muted-foreground`; body cells `p-4`; rows separated by `border`; row hover `muted` at 50% opacity. Page sizes are 10, 25 and 50, default 25; the footer shows "Showing 26–50 of 153" and previous and next buttons with page numbers.

**UI-41.** Row actions live in one menu at the end of the row, opened by an `IconButton` labelled "Actions for <record name>". A row may also show up to two quick-action `IconButton`s before the menu (for example approve and reject on a waiting request), each labelled with the action and record. Clicking a row opens its detail (a page, or a `Sheet` for read-only details) only when the row has a detail; the row then also contains a real link on its primary cell so keyboard and screen-reader users reach it.

**UI-42.** Loading shows `TableSkeleton` with the real column headers and 5 placeholder rows; an empty result shows `EmptyState` inside the table frame (`no-data` with the create action, or `no-results` with "Clear filters"); a failed load shows the `inline` `ErrorState` inside the table frame.

### 6.4 Empty, loading and error states

**UI-43.** Every list, card and section that can be empty shows `EmptyState`; nothing renders a bare "No data" text or an empty frame.

**UI-44.** The signed-in layout has one route-level `loading` file rendering `PageSkeleton` (a framed-title skeleton and content skeletons) and one route-level `error` boundary rendering the `page` `ErrorState` with the server's problem message and "Try again". No page throws an error to the user, returns bare error text, or shows a full-page spinner. A not-found route renders a `not-found` page with the wordmark, "Page not found" and a link to the person's home.

### 6.5 Dialog, sheet or page

**UI-45.** Where creating, editing or viewing happens:

| Situation | Use |
|---|---|
| A short form, about six fields or fewer (add a department, request leave, file a correction, record an offer answer, End employment) | `FormDialog` |
| A short form that edits one row while the list should stay visible | `FormSheet` |
| A long form, or a form with sections or tabs: add or edit a person (`/admin/employees/new`), add or edit a company (`/admin/companies/new`, `/admin/companies/{id}/edit`), a leave policy, a shift, an expense request with items (`/expenses/new`) | Full page with `FormSection`s, on the routes of [05-architecture.md](05-architecture.md) section 6.2 |
| Glancing at one row's details without leaving the list (a request, an asset's history, a document) | `Sheet` from the end side, as a preview that links to the record's canonical page ([05-architecture.md](05-architecture.md) WEB-04) |
| A confirmation | `ConfirmDialog` |
| Anything a person may want to link to or come back to (a profile, a candidate, an announcement) | Full page |

### 6.6 Forms

**UI-46.** Forms are built from `Field`, validated with the same schema on change after the first submit, and laid out in one column below `md` and two columns from `md` where fields pair naturally (first and last name; start and end date). Field gap `gap-4`. Required fields are marked "(required)" in the label text, not by a colour or an asterisk alone. Errors appear under their field in `danger-foreground`; on submit, focus moves to the first invalid field. Server validation errors (problem details with field errors) are mapped onto the same fields.

**UI-47.** `FormActions` puts the submit button at the end edge and "Cancel" before it. The submit button shows its pending state and is disabled while the request runs; a second submit is impossible. A successful submit shows a success toast and then closes the dialog or navigates. A form page with unsaved changes asks before leaving through a `plain` `ConfirmDialog` ("Discard changes?").

### 6.7 Destructive actions and status

**UI-48.** Every destructive action goes through `ConfirmDialog` (5.3). Every status is a `StatusBadge` (5.1). Every date, time, duration and amount goes through the formatting module (5.6).

### 6.8 Navigation registry

**UI-49.** Navigation comes from the one registry `lib/routes.ts` ([05-architecture.md](05-architecture.md) section 6.8): each entry has a path, label, icon, one of the three areas (`me`, `team`, `organization`) and what it requires. There is no "Company" area: the Company group of the sidebar is a second section of the Me area with its own label (PROD-33). The sidebar, command search, `RouteTabs` and breadcrumbs all read the registry; nothing else lists pages (PROD-31). The test that every entry has a page and every page an entry is [05-architecture.md](05-architecture.md) WEB-37.

**UI-50.** The registry decides visibility from the session's capabilities (`isAdmin`, `isManager`, `hasCompensationPermission`, `hasFeedbackRequests`; [05-architecture.md](05-architecture.md) API-75), per PROD-34. Visibility in the interface is never the protection; the API enforces access on its own (`04-security.md`).

### 6.9 Shell

**UI-51.** The shell is the sidebar in its `inset` variant, collapsible to an icon rail: width 15.8 rem expanded, 3 rem as a rail, and 18 rem as a `Sheet` from the start side below `md`. Ctrl B / Cmd B toggles it; its expanded or collapsed state is remembered in a cookie for 7 days. Groups follow PROD-33. A group's entries may expand into sub-entries; the active entry is marked by `font-medium text-primary` and a 3 px wide, 16 px tall bar in `primary` at its start edge. On phones the sheet closes when an entry is chosen and has an accessible name ("Navigation").

**UI-52.** The sidebar header shows the Organization's logo (or its initial on `muted` in a 32 px `rounded-md` tile), the Organization's name (`text-sm font-semibold`, truncated) and the wordmark line (UI-19); it links to the About page. The sidebar footer holds, in order: Search (with the shortcut shown), Notifications (with the unread count as a `Badge`), the `sidebar` `ThemeToggle`, and the `UserMenu` (avatar, name and email; "My profile", "Account settings", "Sign out").

**UI-53.** The app header is sticky, 64 px tall, with the sidebar trigger (`IconButton` "Toggle navigation") and the breadcrumbs. Once the page has scrolled it gets a translucent `background` with a backdrop blur and `shadow-card`. Below `md` the breadcrumbs collapse their middle items into an ellipsis menu. In a demo organization the demo bar sits above the header (`09-demo.md`).

### 6.10 Home screens

**UI-54.** The employee home and the organization dashboard are grids of `Card`, `StatCard` and `ChartCard`: one column below `md`, two from `md`, three from `xl`. Every card has a title (`h2` level on these pages) and a link to the full screen it summarizes.

### 6.11 Print

**UI-55.** Every page prints cleanly: the print stylesheet hides the sidebar, app header, demo bar, toolbars, buttons, row-action menus and toasts; forces the light tokens; removes the width cap; keeps table header rows on each printed page; and avoids breaking a table row or a card across pages. The payslip preview has a dedicated print view that fits one A4 or US Letter portrait page. This replaces PDF export (D45).

## 7. Responsive rules

**UI-56.** Every page is designed for widths from 360 px up and has no sideways page scroll at 320 px. Each page is checked at 360, 768, 1024 and 1440 px, in both themes, with long names and with an error state showing.

**UI-57.** Below `md` a `DataTable` renders each row as a card instead of a table row: the primary line (usually a `UserCell` or the record's name, plus its `StatusBadge`), up to two secondary lines of label and value, and the row's action menu; the other fields are in the row's detail `Sheet`. Each card keeps the column labels in its text, so nothing depends on the vanished header row. Dense grids that must stay tabular (the attendance month view, the team calendar) scroll sideways inside their own bordered region with the first column fixed; the page itself never scrolls sideways.

**UI-58.** The attendance day row is a stacked label-and-value layout below `md` and the five-column timeline (date, check-in, timeline, check-out, hours) from `md` up.

**UI-59.** Forms below `md` are one column with full-width inputs, and the page header's actions wrap under the title. `FormActions` stack with the submit button first and full width below `sm`.

**UI-60.** Dialogs below `sm` fill the screen (full width and height, no radius) and scroll inside; from `sm` they are centred with a maximum height of 90% of the dynamic viewport height.

**UI-61.** No fixed pixel widths on inputs, selects, tabs, dialogs or cards: use `w-full` with a `max-w-*` or a breakpoint width. Flex children that hold text get `min-w-0` so long text truncates instead of overflowing. Viewport heights use dynamic units (`dvh`), never `vh` or `h-screen`.

**UI-62.** Tab strips that do not fit scroll sideways inside themselves (with the active tab scrolled into view); tab lists are never absolutely positioned.

**UI-63.** Charts sit in a responsive container with a minimum height of 240 px; on phones, legends move below the chart.

**UI-64.** The end-to-end run ([07-testing.md](07-testing.md)) uses one phone viewport (360 × 800) and one desktop viewport (1280 × 800) and asserts that the document is not wider than the viewport on each visited page.

## 8. Right-to-left readiness

Tenure ships in English only, but no markup may assume left-to-right (D5), so a translation can be added later without rework.

**UI-65.** No class, style or component prop encodes left or right. Use the logical equivalents:

| Do not use | Use |
|---|---|
| `ml-*`, `mr-*` | `ms-*`, `me-*` |
| `pl-*`, `pr-*` | `ps-*`, `pe-*` |
| `left-*`, `right-*` | `start-*`, `end-*` (and `inset-s-*`, `inset-e-*`) |
| `text-left`, `text-right` | `text-start`, `text-end` |
| `border-l*`, `border-r*` | `border-s*`, `border-e*` |
| `rounded-l*`, `rounded-r*`, `rounded-tl-*` and the other corners | `rounded-s*`, `rounded-e*`, `rounded-ss-*`, `rounded-se-*`, `rounded-es-*`, `rounded-ee-*` |
| `space-x-*` | `gap-*` on a flex or grid parent |
| `float-left`, `float-right` | `float-start`, `float-end` |
| CSS `margin-left`, `padding-right`, `left:` and similar | `margin-inline-start`, `padding-inline-end`, `inset-inline-start` |

A lint rule makes every left column an error (`06-tooling.md`).

**UI-66.** `translate-x-*` is used only for symmetric centring or for movement whose direction comes from a logical prop (a sheet's `side="start"` or `"end"`); horizontal centring prefers `inset-x-0 mx-auto`. Slide-in directions follow the side, not a hard-coded sign.

**UI-67.** Icons that mean a direction (chevrons and arrows for back, forward, next, previous, expand to the side) carry `rtl:rotate-180`. Icons that do not mean a direction (check, close, search, plus) are never flipped.

**UI-68.** The document direction is set in one place, the `dir` attribute on `<html>` (`ltr` today). The sidebar's side is `start`. Components never read the direction in JavaScript to position themselves.

**UI-69.** A development-only page, `apps/web/src/app/(dev)/components/page.tsx` (owned by WP-02, excluded from production builds), renders the component inventory twice, once with `dir="ltr"` and once with `dir="rtl"`, in both themes. It is not reachable in production builds. It is how direction mistakes are seen before any translation exists, and it doubles as the visual check for the tokens of section 2.

## 9. Accessibility baseline

Tenure meets WCAG 2.2 level AA for the items below. Each line is a check that can be run by a test, a lint rule or a short manual pass; `07-testing.md` says which is automated.

| ID | Check |
|---|---|
| A11Y-01 | Zoom is never disabled: the viewport meta has no `maximum-scale`, `minimum-scale` or `user-scalable`. Pages remain usable at 200% zoom and at 320 px width without sideways page scroll. |
| A11Y-02 | Every interactive element is a native `button`, `a`, `input`, `select` or `textarea`, or a library primitive that renders one with the correct role. No click handler on `div`, `span`, `li` or `td`, and no interactive element nested inside another. |
| A11Y-03 | Every icon-only control has an accessible name; `IconButton` requires `label` in its type, and the toast close button is "Close notification". |
| A11Y-04 | Controls that appear on hover also appear on keyboard focus and are always visible on touch screens (`pointer: coarse`). |
| A11Y-05 | Text contrast is at least 4.5:1 (3:1 for text of 18.66 px bold or 24 px and above) in both themes, including text on status backgrounds (UI-05) and helper text on `muted`. Graphical marks that carry meaning (tag marks, chart series, status icons, the focus ring) reach 3:1 against their background. Form-control outlines and the lavender lines are the documented exception of UI-70. |
| A11Y-06 | Status is never shown by colour alone: `StatusBadge` always has its text; tag marks always sit beside the name; day labels in calendars have text or an accessible name. |
| A11Y-07 | Every form control has a visible label tied to it (`label for` or `aria-labelledby`); hints are tied with `aria-describedby`; errors are tied with `aria-describedby`, set `aria-invalid`, and are announced; the first invalid field takes focus on submit. Placeholders are never the only label. |
| A11Y-08 | Dialogs, sheets, menus and the command search trap focus while open, close on Escape, have an accessible title, and return focus to the control that opened them (or to a sensible place when that control is gone). |
| A11Y-09 | Everything can be done with the keyboard in a logical order, with a visible focus indicator (2 px `ring` with a 2 px offset; `sidebar-ring` inside the sidebar). A "Skip to content" link is the first focusable element of the shell. |
| A11Y-10 | One `h1` per page (the framed title or the auth card heading) and no skipped heading levels. Landmarks: `nav` for the sidebar, `header` for the app header, `main` for the page content. |
| A11Y-11 | Images that carry meaning have descriptive alternative text (a person's picture has their name unless the name is written beside it, in which case `alt=""`); decorative images have `alt=""`. |
| A11Y-12 | All motion respects `prefers-reduced-motion` (UI-18). Nothing flashes more than three times a second. |
| A11Y-13 | Toasts are announced through a polite live region (errors assertive), are never the only place an error appears (UI-36), and pause while hovered or focused. |
| A11Y-14 | Tables use real table markup with `th` and `scope`; sortable headers are buttons with `aria-sort` on the header cell; the phone card layout keeps the column labels as text. |
| A11Y-15 | Every chart has a text summary in its card and a labelled legend, and series are distinguishable without colour (direct labels, or a table view of the same data). The org chart has its nested-list view. |
| A11Y-16 | Touch targets are at least 40 × 40 px on touch screens. The `sm` and `xs` sizes of `Button` and `IconButton` extend their hit area to 40 px under `pointer: coarse`. |
| A11Y-17 | Each page's `<title>` names the page (UI-21); `<html>` has `lang="en"` and `dir`. |
| A11Y-18 | Comboboxes, multi-selects and mention lists use combobox and listbox semantics with `aria-activedescendant` (from the command primitive); arrow keys move, Enter selects, Escape closes. |
| A11Y-19 | Date fields can be typed as well as picked; the calendar grid is navigable with arrow keys and announces the focused date. |
| A11Y-20 | Notifications, unread counts and the "waiting" counts in tabs are exposed as text, not only as a coloured dot. |
| A11Y-21 | The accessibility lint rules (`jsx-a11y` set in the linter) run as errors (`06-tooling.md`), and the end-to-end run includes an automated accessibility scan (axe) of the pages [07-testing.md](07-testing.md) journey 7 names (employee home, people list, leave request form, approvals list) with no serious or critical violation. |

## 10. Frontend performance

| ID | Rule |
|---|---|
| PERF-01 | The session is read at most once per server request: one cached session reader (React `cache`) is shared by the layout and the page, so a navigation never costs two session round trips. Each API call validates the session with one database query (`04-security.md` SEC-10). |
| PERF-02 | Notifications are fetched from their own endpoint and never travel with the session. The unread count is refreshed when the window regains focus and at most once a minute while it is open. |
| PERF-03 | Every list is paged on the server (UI-40); no screen downloads a whole table to filter or page it in the browser. |
| PERF-04 | After a change, only the queries the change affects are invalidated (generated TanStack Query keys); a mutation never refreshes the whole route. |
| PERF-05 | Pages are server components by default. A component is a client component only when it needs state, effects or browser events, and client components sit as low in the tree as possible. |
| PERF-06 | The chart library and the org-chart library are loaded only on the routes that show them, through dynamic import, with a `CardSkeleton` while they load. |
| PERF-07 | The web app bundles no spreadsheet, CSV, PDF or export library, no animation library and no large static data table. Exports are files produced by the API (M45); motion is CSS (UI-18); country names come from `Intl.DisplayNames` plus a list of ISO codes. |
| PERF-08 | The font is one local variable WOFF2 file, preloaded by `next/font/local`; no font request leaves the server. |
| PERF-09 | Images from the API are rendered with a plain `<img>` or with `next/image` and `unoptimized`, never through the image optimizer ([04-security.md](04-security.md) SEC-57); every image has explicit width and height so the layout does not shift. |
| PERF-10 | There is no service worker, and no third-party script on any signed-in page (no telemetry, no analytics, no external fonts). |
| PERF-11 | A profile loads its history, comments and audit entries only when their tab is opened, and pages them. |
| PERF-12 | Uploads stream to the API; the web app never reads a whole file into memory or encodes it. |
| PERF-13 | The production build reports each route's first-load JavaScript; a route whose first load grows by more than 20% in a change is called out in that change's description. (A hard budget is an open point.) |

## 11. Open points

1. **A first-load JavaScript budget (PERF-13).** No decision fixes a number. Recommendation: measure after the Departments reference slice is built and set a budget then, rather than guessing one now.
2. **Date and number locale (UI-34).** The product is English and the demo company international; no decision names a locale. Recommendation: `en-US`, as written, with the Organization's time zone and currency; revisit only with translations.
3. **The two contrast changes (section 2.1)** were approved in principle (D47) with "darkened slightly". The values chosen are the smallest change that passes; if the owner wants to see them first, the development page of UI-69 shows both themes side by side.

The point on form-control outlines in the first draft is settled by D65 (UI-70).
