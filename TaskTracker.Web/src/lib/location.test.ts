import { describe, expect, it } from 'vitest'
import { coordinatesText, mapLink, parseCoordinates } from './location'

describe('parseCoordinates', () => {
  it('reads them as Google Maps copies them', () => {
    expect(parseCoordinates('-36.848461, 174.763336')).toEqual({ latitude: -36.848461, longitude: 174.763336 })
  })

  it('takes a space, brackets and spaces around', () => {
    expect(parseCoordinates('  (52.1 5.2) ')).toEqual({ latitude: 52.1, longitude: 5.2 })
  })

  it('keeps six decimals, as the API does', () => {
    expect(parseCoordinates('1.23456789,2.00000049')).toEqual({ latitude: 1.234568, longitude: 2 })
  })

  it('is null when blank', () => {
    expect(parseCoordinates('  ')).toBeNull()
  })

  it.each(['12', 'here', '91, 0', '0, 181', '1,2,3', '36.8° S, 174.7° E', '52,1 5,2'])('refuses %s', (text) => {
    expect(parseCoordinates(text)).toBe('invalid')
  })
})

describe('coordinatesText', () => {
  it('shows both, or nothing', () => {
    expect(coordinatesText({ latitude: -36.8, longitude: 174.7 })).toBe('-36.8, 174.7')
    expect(coordinatesText({ latitude: 0, longitude: 0 })).toBe('0, 0')
    expect(coordinatesText({ latitude: null, longitude: null })).toBe('')
    expect(coordinatesText({} as { latitude: null; longitude: null })).toBe('')
  })
})

describe('mapLink', () => {
  it('goes to the coordinates when there are any', () => {
    expect(mapLink('Bunnings', '-36.8, 174.7')).toBe('https://www.google.com/maps/search/?api=1&query=-36.8%2C174.7')
  })

  it('searches for the place text otherwise', () => {
    expect(mapLink(' 1 Queen St & Co ', '')).toBe('https://www.google.com/maps/search/?api=1&query=1%20Queen%20St%20%26%20Co')
  })

  it('falls back to the text while the coordinates are unreadable', () => {
    expect(mapLink('Home', '12')).toBe('https://www.google.com/maps/search/?api=1&query=Home')
  })

  it('is null without a place', () => {
    expect(mapLink('  ', '')).toBeNull()
    expect(mapLink('', 'nonsense')).toBeNull()
  })
})
