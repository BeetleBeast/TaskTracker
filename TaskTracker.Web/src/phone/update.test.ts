import { describe, expect, it } from 'vitest'
import { checkForUpdate, shouldUpdate, type Latest } from './update'

const latest: Latest = { version: '20261210.1600', url: 'https://x/app-update/20261210.1600.zip', checksum: 'abc', minNative: '0.0.1' }

describe('shouldUpdate', () => {
  it('a newer bundle the installed app can run is downloaded', () => {
    expect(shouldUpdate(latest, '20261210.1556', '0.0.1')).toBe('download')
  })

  it('the same bundle is left alone', () => {
    expect(shouldUpdate(latest, '20261210.1600', '0.0.1')).toBe('none')
  })

  it('an older bundle on the server is left alone', () => {
    expect(shouldUpdate(latest, '20261211.0900', '0.0.1')).toBe('none')
  })

  it('a newer bundle that needs a newer app asks for the APK', () => {
    expect(shouldUpdate({ ...latest, minNative: '0.0.2' }, '20261210.1556', '0.0.1')).toBe('needs-install')
  })
})

describe('checkForUpdate', () => {
  const deps = {
    getLatest: async () => latest,
    running: '20261210.1556',
    native: '0.0.1',
    download: async () => ({ id: 'b1' }),
    next: async () => {},
  }

  it('a server that cannot be read means no update, without throwing', async () => {
    await expect(checkForUpdate({ ...deps, getLatest: () => Promise.reject(new Error('offline')) })).resolves.toBe('none')
  })

  it('downloads, then sets the bundle for the next start', async () => {
    const calls: string[] = []
    const result = await checkForUpdate({
      ...deps,
      download: async (l) => (calls.push(`download ${l.version}`), { id: 'b1' }),
      next: async (id) => void calls.push(`next ${id}`),
    })
    expect(result).toBe('download')
    expect(calls).toEqual(['download 20261210.1600', 'next b1'])
  })

  it('a failed download means no update', async () => {
    await expect(checkForUpdate({ ...deps, download: () => Promise.reject(new Error('checksum')) })).resolves.toBe('none')
  })

  it('needs-install downloads nothing', async () => {
    let downloaded = false
    const result = await checkForUpdate({
      ...deps,
      getLatest: async () => ({ ...latest, minNative: '1.0.0' }),
      download: async () => ((downloaded = true), { id: 'x' }),
    })
    expect([result, downloaded]).toEqual(['needs-install', false])
  })
})
