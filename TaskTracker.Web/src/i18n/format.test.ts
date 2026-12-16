import { describe, expect, it } from 'vitest'
import { loadIn } from './load-in'

const written = async (language: 'en' | 'nl' | 'fr') => {
  const f = await loadIn(language, () => import('./format'))
  return [f.formatDate(new Date(2026, 0, 5), { weekday: 'long' }), f.formatNumber(1204), f.list(['a', 'b', 'c'])]
}

describe('format', () => {
  it('writes dates, numbers and lists the English way', async () => {
    expect(await written('en')).toEqual(['Monday', '1,204', 'a, b and c'])
  })

  it('writes them the Dutch way', async () => {
    expect(await written('nl')).toEqual(['maandag', '1.204', 'a, b en c'])
  })

  it('writes them the French way', async () => {
    const [day, number, listed] = await written('fr')
    expect(day).toBe('lundi')
    // French groups thousands with a narrow no-break space.
    expect(number.replace(/\s/g, ' ')).toBe('1 204')
    expect(listed).toBe('a, b et c')
  })
})
