import { describe, expect, it } from 'vitest'
import { themeColors } from './theme.svelte'

describe('themeColors', () => {
  it('colours the window around the app like its top bar: light and dark for the system, else the chosen one', () => {
    expect(themeColors('system')).toEqual(['#f4f5f7', '#212327'])
    expect(themeColors('light')).toEqual(['#f4f5f7', '#f4f5f7'])
    expect(themeColors('dark')).toEqual(['#212327', '#212327'])
  })
})
