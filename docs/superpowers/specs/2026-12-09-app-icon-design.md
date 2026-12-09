# App icon design

## Intent and why

TaskTracker ships with a generic placeholder icon (white checkmark on a purple rounded square). The owner wants a distinctive icon for every place the app shows one: browser tab, installed desktop PWA, and phone home screen. The reference point is marks like Obsidian and VS Code, where the silhouette itself is the logo, not a symbol sitting on a rounded tile.

## Goals

- A mark whose outline is recognisable without a container.
- Readable at 16px (tab) and good at 512px.
- Works on light and dark browser chrome.
- One source of truth (an SVG) that every size is generated from.

## Non-goals / anti-goals

- No rounded-square tile for the tab, desktop and favicon uses.
- No generic stock symbol, and no repeated copies of a check with small changes.
- No app code changes beyond icon wiring. No new runtime or build dependencies.

## Approaches considered

1. Symbol on a tile (the current style, and concepts A to E). Rejected: generic.
2. Stacked layers (K, L) or a pile of checks (M). Rejected: layers reads as the stock layers icon, and the pile read as copy-paste.
3. **One ribbon folded into a checkmark (chosen, concept "O").** A single continuous form with light and dark faces for the fold, a swallow-tail cut on the long arm, and a gold back on the short arm. Crafted as one object, in the manner of the VS Code ribbon.

## The design (decided)

- Ribbon centre line: (70,300) to (190,420) to (430,110) in a 512 viewBox. Width 104, mitred at the fold. Swallow-tail notch 46 deep on the long arm's end.
- Short arm shows the ribbon's back: gold faces `#fde68a` and `#f59e0b`.
- Long arm: violet faces `#a78bfa` and `#6d28d9` for the first 72 percent, then soft lilac faces `#c4b5fd` and `#8b5cf6` for the tip.
- The tab, favicon, desktop and installed PWA window icons use the mark on a transparent background.
- Phone home-screen icons (apple-touch and maskable) cannot be transparent, so the mark sits on a solid tile. The mark is scaled into the maskable safe zone (inner 80 percent circle).

## Deliverables

All in `TaskTracker.Web/public` (the build copies them to `TaskTracker.Api/wwwroot`):

- `favicon.svg` is the mark, transparent.
- `favicon.ico` is a multi-size icon (16, 32, 48, 256) for desktop and legacy use.
- `icons/icon-192.png` and `icons/icon-512.png` are transparent marks, for `purpose: any`.
- `icons/icon-maskable-512.png` is the mark on the tile, inside the safe zone.
- `icons/apple-touch-icon.png` is 180px, the mark on the tile, full bleed.
- `favicon.svg` doubles as the source geometry: the six faces are plain polygons, so the PNGs and the `.ico` can be regenerated from it (phone tile colour `#1b1030`, mark scaled to 64 percent on apple-touch and into the 80 percent safe circle on maskable).
- `index.html` gets a `favicon.ico` link. The manifest needs no change.

## Left to the builder

- Rasterising: use a one-off sharp or resvg install in a scratch folder. Do not add it to the project.
- Exact optical centring and padding of the mark inside each canvas.

## Open for the owner

- Tile colour for the phone icons. See the question in the conversation.
