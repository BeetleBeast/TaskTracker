import type { Group } from '../api/types'

/** OKLCH hue band (degrees) reserved for "overdue"; group colours must stay out of it. */
export const OVERDUE_HUE: [number, number] = [20, 50]

/** OKLCH hue of `--accent` in app.css, which means selection; fallback colours keep this far from it. */
const ACCENT_HUE = 295
const ACCENT_MARGIN = 30

/** The hues a fallback colour may take: all but the overdue band and the surroundings of the accent. */
const FALLBACK_ARCS: [number, number][] = [
  [OVERDUE_HUE[1], ACCENT_HUE - ACCENT_MARGIN],
  // Ends a degree short: rounding to 8-bit colour would push the very end into the overdue band.
  [ACCENT_HUE + ACCENT_MARGIN, OVERDUE_HUE[0] + 359],
]

/** Two colours closer than this in OKLab read as the same colour. */
export const TOO_CLOSE = 0.08

/**
 * Colours offered in the Add group popover: the Okabe-Ito set (without black, and without
 * vermilion, which sits in the overdue band) plus six more colour-blind-safe colours.
 */
export const SWATCHES: readonly string[] = [
  '#E69F00',
  '#56B4E9',
  '#009E73',
  '#F0E442',
  '#0072B2',
  '#CC79A7',
  '#332288',
  '#117733',
  '#88CCEE',
  '#AA4499',
  '#882255',
  '#999933',
]

// sRGB <-> OKLab <-> OKLCH (Bjorn Ottosson's matrices), shared by every function below.

type Lab = [number, number, number]

const toLinear = (c: number) => (c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4)
const fromLinear = (c: number) => (c <= 0.0031308 ? c * 12.92 : 1.055 * c ** (1 / 2.4) - 0.055)

/** Linear-light sRGB channels (0 to 1) of a `#rrggbb` colour. */
function hexToLinear(hex: string): [number, number, number] {
  const h = hex.replace('#', '')
  const channel = (i: number) => toLinear(parseInt(h.slice(i, i + 2), 16) / 255)
  return [channel(0), channel(2), channel(4)]
}

function hexToOklab(hex: string): Lab {
  const [r, g, b] = hexToLinear(hex)
  const l = Math.cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b)
  const m = Math.cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b)
  const s = Math.cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b)
  return [
    0.2104542553 * l + 0.793617785 * m - 0.0040720468 * s,
    1.9779984951 * l - 2.428592205 * m + 0.4505937099 * s,
    0.0259040371 * l + 0.7827717662 * m - 0.808675766 * s,
  ]
}

function oklabToHex([L, a, b]: Lab): string {
  const l = (L + 0.3963377774 * a + 0.2158037573 * b) ** 3
  const m = (L - 0.1055613458 * a - 0.0638541728 * b) ** 3
  const s = (L - 0.0894841775 * a - 1.291485548 * b) ** 3
  const linear = [
    4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s,
    -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s,
    -0.0041960863 * l - 0.7034186147 * m + 1.707614701 * s,
  ]
  return (
    '#' +
    linear
      .map((c) => {
        const v = Math.round(Math.min(1, Math.max(0, fromLinear(c))) * 255)
        return v.toString(16).padStart(2, '0')
      })
      .join('')
  )
}

function oklchToHex(L: number, C: number, hueDeg: number): string {
  const rad = (hueDeg * Math.PI) / 180
  return oklabToHex([L, C * Math.cos(rad), C * Math.sin(rad)])
}

/** Hue (degrees, 0 to 360) of a hex colour in OKLCH. */
function hueOf(hex: string): number {
  const [, a, b] = hexToOklab(hex)
  return ((Math.atan2(b, a) * 180) / Math.PI + 360) % 360
}

/** Chroma of a hex colour in OKLCH. */
function chromaOf(hex: string): number {
  const [, a, b] = hexToOklab(hex)
  return Math.hypot(a, b)
}

const GOLDEN_RATIO = 0.6180339887498949

/**
 * A stable colour for a group that has none stored: golden-ratio steps over FALLBACK_ARCS. The
 * lightness alternates each time the steps wrap round, which keeps neighbouring hues apart.
 */
export function fallbackColor(id: number): string {
  const steps = id * GOLDEN_RATIO
  const length = FALLBACK_ARCS.reduce((sum, [from, to]) => sum + to - from, 0)
  let offset = (steps % 1) * length
  let hue = 0
  for (const [from, to] of FALLBACK_ARCS) {
    hue = from + offset
    if (offset < to - from) break
    offset -= to - from
  }
  return oklchToHex(Math.floor(steps) % 2 === 0 ? 0.72 : 0.6, 0.14, hue % 360)
}

/** The group's own colour if it has one, else its fallback. */
export function groupColor(g: Pick<Group, 'id' | 'color'>): string {
  return g.color || fallbackColor(g.id)
}

/** Light and dark theme tokens (CSS `oklch(...)` strings) for a group colour. */
export function groupTokens(hex: string, scheme: 'light' | 'dark'): { fill: string; outline: string } {
  const hue = hueOf(hex).toFixed(1)
  const chroma = chromaOf(hex)
  const css = (L: number, C: number) => `oklch(${L} ${C.toFixed(3)} ${hue})`
  return scheme === 'light'
    ? { fill: css(0.93, Math.min(chroma, 0.04)), outline: css(0.55, Math.min(chroma, 0.14)) }
    : { fill: css(0.28, Math.min(chroma, 0.05)), outline: css(0.7, Math.min(chroma, 0.14)) }
}

/** Euclidean distance between two hex colours in OKLab. */
export function colorDistance(a: string, b: string): number {
  const [l1, a1, b1] = hexToOklab(a)
  const [l2, a2, b2] = hexToOklab(b)
  return Math.hypot(l1 - l2, a1 - a2, b1 - b2)
}

/** The group whose colour is nearest to `color` and closer than TOO_CLOSE, if any. `''` means no colour. */
export function closestGroup<T extends Pick<Group, 'id' | 'color'>>(color: string, groups: readonly T[]): T | null {
  if (color === '') return null
  let closest: T | null = null
  let best = TOO_CLOSE
  for (const group of groups) {
    const distance = colorDistance(color, groupColor(group))
    if (distance < best) {
      best = distance
      closest = group
    }
  }
  return closest
}

/** CSS `background` for a mark: flat for one colour, a 135deg gradient for two or three (extras ignored). */
export function markBackground(colors: string[]): string {
  if (colors.length <= 1) return colors[0] ?? 'transparent'
  return `linear-gradient(135deg, ${colors.slice(0, 3).join(', ')})`
}

/** Black or white, whichever reads better on `hex`: always at least 4.5:1 contrast. */
export function textOn(hex: string): '#000000' | '#ffffff' {
  const [r, g, b] = hexToLinear(hex)
  const luminance = 0.2126 * r + 0.7152 * g + 0.0722 * b
  // Above this luminance black has more contrast than white.
  return luminance > 0.179 ? '#000000' : '#ffffff'
}

/** Short label for a group or milestone: one letter, or the initials of the first two words. */
export function monogram(name: string): string {
  const words = name.trim().split(/\s+/).filter(Boolean)
  if (words.length === 0) return '?'
  return words
    .slice(0, 2)
    .map((w) => w[0].toUpperCase())
    .join('')
}
