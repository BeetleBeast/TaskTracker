/* A task's place: a name or address, and optionally the point itself. */

export type Point = { latitude: number; longitude: number }

export const LOCATION_MAX = 200

/** The API keeps six decimals (about 10 cm). */
const rounded = (value: number) => Math.round(value * 1e6) / 1e6

const NUMBER = String.raw`(-?\d+(?:\.\d+)?)`
const PAIR = new RegExp(String.raw`^\(?\s*${NUMBER}(?:\s*,\s*|\s+)${NUMBER}\s*\)?$`)

/** `lat, lng` as Google Maps copies it. Null when blank, `'invalid'` for anything else. */
export function parseCoordinates(text: string): Point | null | 'invalid' {
  const trimmed = text.trim()
  if (!trimmed) return null
  const match = PAIR.exec(trimmed)
  if (!match) return 'invalid'
  const latitude = rounded(Number(match[1]))
  const longitude = rounded(Number(match[2]))
  if (Math.abs(latitude) > 90 || Math.abs(longitude) > 180) return 'invalid'
  return { latitude, longitude }
}

export const coordinatesText = (place: { latitude?: number | string | null; longitude?: number | string | null }) =>
  place.latitude == null || place.longitude == null ? '' : `${place.latitude}, ${place.longitude}`

/** Google Maps at the point, or searching for the text. No key; Google hears of it only when followed. */
export function mapLink(location: string, coordinates: string): string | null {
  const point = parseCoordinates(coordinates)
  const query = point && point !== 'invalid' ? `${point.latitude},${point.longitude}` : location.trim()
  return query ? `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(query)}` : null
}
