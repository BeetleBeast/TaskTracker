import { describe, expect, it } from 'vitest'
import css from '../app.css?raw'
import {
  OVERDUE_HUE,
  SWATCHES,
  TOO_CLOSE,
  closestGroup,
  colorDistance,
  fallbackColor,
  groupColor,
  groupTokens,
  markBackground,
  monogram,
  textOn,
} from './colors'

/** Independent hex to OKLab, so the tests do not trust the module under test. */
function oklab(hex: string): [number, number, number] {
  const lin = (i: number) => {
    const c = parseInt(hex.slice(1 + i * 2, 3 + i * 2), 16) / 255
    return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4
  }
  const [r, g, b] = [lin(0), lin(1), lin(2)]
  const l = Math.cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b)
  const m = Math.cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b)
  const s = Math.cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b)
  return [
    0.2104542553 * l + 0.793617785 * m - 0.0040720468 * s,
    1.9779984951 * l - 2.428592205 * m + 0.4505937099 * s,
    0.0259040371 * l + 0.7827717662 * m - 0.808675766 * s,
  ]
}

function hueOf(hex: string): number {
  const [, a, b] = oklab(hex)
  return ((Math.atan2(b, a) * 180) / Math.PI + 360) % 360
}

/**
 * The light and dark values of a custom property in app.css. It declares light, then dark twice: for a
 * dark system, and for dark chosen in the app. Both dark ones must be the same.
 */
function cssValues(name: string): [string, string] {
  const values = [...css.matchAll(new RegExp(`--${name}:\\s*([^;]+);`, 'g'))].map((m) => m[1].trim())
  expect(values, `--${name} in app.css`).toHaveLength(3)
  expect(values[2], `--${name}: the chosen dark theme matches the system's dark`).toBe(values[1])
  return [values[0], values[1]]
}

/** WCAG contrast ratio of two hex colours, computed independently of the module under test. */
function contrast(a: string, b: string): number {
  const luminance = (hex: string) => {
    const [r, g, bl] = [0, 1, 2].map((i) => {
      const c = parseInt(hex.slice(1 + i * 2, 3 + i * 2), 16) / 255
      return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4
    })
    return 0.2126 * r + 0.7152 * g + 0.0722 * bl
  }
  const [hi, lo] = [luminance(a), luminance(b)].sort((x, y) => y - x)
  return (hi + 0.05) / (lo + 0.05)
}

const ids = Array.from({ length: 200 }, (_, i) => i + 1)

const inOverdueBand = (hue: number) => hue >= OVERDUE_HUE[0] && hue < OVERDUE_HUE[1]

describe('fallbackColor', () => {
  it('is stable', () => {
    expect(fallbackColor(7)).toBe(fallbackColor(7))
  })

  it('never lands in the overdue band', () => {
    for (let id = 0; id <= 20000; id++) {
      const color = fallbackColor(id)
      expect(color).toMatch(/^#[0-9a-f]{6}$/)
      expect(inOverdueBand(hueOf(color)), `id ${id} -> ${color}`).toBe(false)
    }
  })

  it('gives two groups with color null different colours', () => {
    expect(fallbackColor(1)).not.toBe(fallbackColor(2))
  })

  it('never repeats a colour for ids 1 to 200', () => {
    expect(new Set(ids.map(fallbackColor)).size).toBe(ids.length)
  })

  it('keeps ids 1 to 8 at least TOO_CLOSE apart', () => {
    for (let i = 1; i <= 8; i++) {
      for (let j = i + 1; j <= 8; j++) {
        expect(colorDistance(fallbackColor(i), fallbackColor(j)), `ids ${i} and ${j}`).toBeGreaterThanOrEqual(TOO_CLOSE)
      }
    }
  })

  it('stays clear of the accent colours, which mean selection', () => {
    for (const value of cssValues('accent')) {
      const [L, C, H] = value.match(/^oklch\(([\d.]+) ([\d.]+) ([\d.]+)\)$/)!.slice(1).map(Number)
      const rad = (H * Math.PI) / 180
      const accent = [L, C * Math.cos(rad), C * Math.sin(rad)]
      for (const id of ids) {
        const color = fallbackColor(id)
        const [l, a, b] = oklab(color)
        const distance = Math.hypot(l - accent[0], a - accent[1], b - accent[2])
        expect(distance, `id ${id} -> ${color} vs ${value}`).toBeGreaterThanOrEqual(TOO_CLOSE)
        const hueGap = Math.abs(((hueOf(color) - H + 540) % 360) - 180)
        expect(hueGap, `id ${id} -> ${color} hue vs ${value}`).toBeGreaterThanOrEqual(25)
      }
    }
  })
})

describe('--error', () => {
  it('reads at 4.5:1 or better on the page and surface backgrounds, light and dark', () => {
    const errors = cssValues('error')
    for (const name of ['bg', 'surface']) {
      const backgrounds = cssValues(name)
      for (const scheme of [0, 1]) {
        const ratio = contrast(errors[scheme], backgrounds[scheme])
        expect(ratio, `${errors[scheme]} on ${backgrounds[scheme]}`).toBeGreaterThanOrEqual(4.5)
      }
    }
    expect(css).toMatch(/\.error\s*\{\s*color:\s*var\(--error\);/)
  })
})

describe('groupColor', () => {
  it('prefers the stored colour', () => {
    expect(groupColor({ id: 3, color: '#123456' })).toBe('#123456')
  })

  it('falls back to the id-derived colour', () => {
    expect(groupColor({ id: 3, color: null })).toBe(fallbackColor(3))
  })
})

describe('colorDistance', () => {
  it('flags near-identical colours', () => {
    expect(colorDistance('#2f8cff', '#2f8dff')).toBeLessThan(TOO_CLOSE)
    expect(colorDistance('#2f8cff', '#f2b705')).toBeGreaterThan(TOO_CLOSE)
  })
})

describe('closestGroup', () => {
  const groups = [
    { id: 1, name: 'Home', color: '#0072B2' },
    { id: 2, name: 'Work', color: '#0074B6' },
    { id: 3, name: 'Garden', color: '#009E73' },
  ]

  it('finds the nearest group whose colour is too close', () => {
    expect(closestGroup('#0072B2', groups)?.name).toBe('Home')
    expect(closestGroup('#0074b6', groups)?.name).toBe('Work')
  })

  it('returns null when no colour is close', () => {
    expect(closestGroup('#F0E442', groups)).toBeNull()
  })

  it('returns null when no colour is chosen', () => {
    expect(closestGroup('', groups)).toBeNull()
  })

  it('compares with the fallback colour of a group that has none', () => {
    const uncoloured = { id: 7, name: 'Plain', color: null }
    expect(closestGroup(fallbackColor(7), [uncoloured])?.name).toBe('Plain')
  })
})

describe('SWATCHES', () => {
  it('has 12 entries, none in the overdue band, none pair closer than TOO_CLOSE', () => {
    expect(SWATCHES).toHaveLength(12)
    expect(new Set(SWATCHES.map((c) => c.toLowerCase())).size).toBe(12)
    for (const c of SWATCHES) {
      expect(inOverdueBand(hueOf(c)), c).toBe(false)
    }
    for (let i = 0; i < SWATCHES.length; i++) {
      for (let j = i + 1; j < SWATCHES.length; j++) {
        expect(colorDistance(SWATCHES[i], SWATCHES[j]), `${SWATCHES[i]} vs ${SWATCHES[j]}`).toBeGreaterThanOrEqual(
          TOO_CLOSE,
        )
      }
    }
  })
})

describe('markBackground', () => {
  it('gives one colour as the flat colour', () => {
    expect(markBackground(['#111111'])).toBe('#111111')
  })

  it('gives two colours a 135deg gradient', () => {
    expect(markBackground(['#111111', '#222222'])).toBe('linear-gradient(135deg, #111111, #222222)')
  })

  it('gives three colours a 135deg gradient', () => {
    expect(markBackground(['#111111', '#222222', '#333333'])).toBe(
      'linear-gradient(135deg, #111111, #222222, #333333)',
    )
  })

  it('uses only the first three of five colours', () => {
    expect(markBackground(['#111111', '#222222', '#333333', '#444444', '#555555'])).toBe(
      'linear-gradient(135deg, #111111, #222222, #333333)',
    )
  })
})

describe('monogram', () => {
  it('uses the upper-cased first letter of a single word', () => {
    expect(monogram('coding')).toBe('C')
  })

  it('uses the first letters of the first two words', () => {
    expect(monogram('Task Tracker')).toBe('TT')
  })

  it('gives ? for an empty name', () => {
    expect(monogram('')).toBe('?')
  })
})

describe('groupTokens', () => {
  it('returns oklch strings that differ between light and dark', () => {
    const light = groupTokens('#2f8cff', 'light')
    const dark = groupTokens('#2f8cff', 'dark')
    expect(light.fill).toMatch(/^oklch\(/)
    expect(light.outline).toMatch(/^oklch\(/)
    expect(dark.fill).toMatch(/^oklch\(/)
    expect(dark.outline).toMatch(/^oklch\(/)
    expect(light.fill).not.toBe(dark.fill)
    expect(light.outline).not.toBe(dark.outline)
  })
})

describe('textOn', () => {
  it('picks black on light colours and white on dark ones', () => {
    expect(textOn('#F0E442')).toBe('#000000')
    expect(textOn('#332288')).toBe('#ffffff')
  })

  it('stays at 4.5:1 or better on swatches, fallbacks and greys', () => {
    const greys = Array.from({ length: 256 }, (_, v) => '#' + v.toString(16).padStart(2, '0').repeat(3))
    const fallbacks = Array.from({ length: 50 }, (_, id) => fallbackColor(id))
    for (const c of [...SWATCHES, ...fallbacks, ...greys]) {
      expect(contrast(textOn(c), c), c).toBeGreaterThanOrEqual(4.5)
    }
  })
})
