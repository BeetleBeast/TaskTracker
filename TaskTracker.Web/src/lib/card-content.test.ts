import { describe, expect, it } from 'vitest'
import type { Task } from '../api/types'
import { cardContent, EXTRA_LINES, showsContent } from './card-content'

const task = (more: Partial<Task>) =>
  ({ description: null, tags: [], links: [], waitingOn: null, ...more }) as Task
const link = { url: 'https://example.com', label: null, thumbnailUrl: null }

describe('cardContent', () => {
  it('is null for a card with only a title', () => {
    expect(cardContent(task({}))).toBeNull()
    expect(cardContent(task({ description: '  \n ' }))).toBeNull()
    expect(cardContent({} as Task)).toBeNull()
  })

  it('gives a description all the extra lines when there is no info line', () => {
    expect(EXTRA_LINES).toBe(3)
    expect(cardContent(task({ description: 'Call first' }))).toEqual({
      description: 'Call first',
      descriptionLines: 3,
      info: '',
    })
  })

  it('keeps one of the three lines for tags, links and the wait', () => {
    const content = cardContent(
      task({ description: 'Call first', tags: ['a', 'b'], links: [link, link], waitingOn: 'Sam' }),
    )
    expect(content).toEqual({ description: 'Call first', descriptionLines: 2, info: '#a #b · 2 links · Waiting on Sam' })
  })

  it('shows the info line alone when there is no description', () => {
    expect(cardContent(task({ links: [link] }))).toEqual({ description: '', descriptionLines: 2, info: '1 link' })
  })

  it('runs the lines of a description together', () => {
    expect(cardContent(task({ description: ' One\r\n\r\n  two\tthree ' }))!.description).toBe('One two three')
  })
})

describe('showsContent', () => {
  it('only on a card zoomed to full size that got its two slots', () => {
    expect(showsContent('full', 2)).toBe(true)
    // One slot high: the content would push the title out of the card.
    expect(showsContent('full', 1)).toBe(false)
    expect(showsContent('compact', 2)).toBe(false)
  })
})

describe('cardContent with a place', () => {
  it('names it first on the info line, so it is cut off last', () => {
    expect(cardContent(task({ location: 'Bunnings', tags: ['diy'] }))?.info).toBe('At Bunnings · #diy')
  })

  it('is enough to give the card content', () => {
    expect(cardContent(task({ location: 'Bunnings' }))).not.toBeNull()
    expect(cardContent(task({ location: null }))).toBeNull()
  })
})
