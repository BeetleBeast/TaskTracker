import { describe, expect, it } from 'vitest'
import { bundleVersionAt, compareBundleVersions, compareNative } from './version'

describe('bundle versions', () => {
  it('is the UTC build time as yyyyMMdd.HHmm', () => {
    // The tests run in Pacific/Auckland, so a local-time version would read 20261211.0332.
    expect(bundleVersionAt(new Date(Date.UTC(2026, 11, 10, 14, 32)))).toBe('20261210.1432')
  })

  it('pads single digits', () => {
    expect(bundleVersionAt(new Date(Date.UTC(2027, 0, 2, 3, 4)))).toBe('20270102.0304')
  })

  it('orders by time', () => {
    expect(compareBundleVersions('20261210.1432', '20261210.1433')).toBeLessThan(0)
    expect(compareBundleVersions('20261211.0000', '20261210.2359')).toBeGreaterThan(0)
    expect(compareBundleVersions('20261210.1432', '20261210.1432')).toBe(0)
  })
})

describe('native versions', () => {
  it('compares each number, not the text', () => {
    expect(compareNative('0.0.10', '0.0.9')).toBeGreaterThan(0)
    expect(compareNative('0.1.0', '0.0.99')).toBeGreaterThan(0)
    expect(compareNative('0.0.1', '0.0.1')).toBe(0)
    expect(compareNative('0.0.1', '0.0.2')).toBeLessThan(0)
  })

  it('treats a missing part as 0', () => {
    expect(compareNative('1.0', '1.0.0')).toBe(0)
  })
})
