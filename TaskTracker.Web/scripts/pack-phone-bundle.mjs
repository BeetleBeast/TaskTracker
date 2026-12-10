// Packs the phone app's built screens (npm run build:phone) as an over-the-air update:
//   <outDir>/<version>.zip   the files, index.html at the top
//   <outDir>/latest.json     { version, url, checksum, minNative }, which the app reads to decide whether to update
// The API serves <outDir> at /app-update (README "The phone app"). Run from TaskTracker.Web:
//   node scripts/pack-phone-bundle.mjs <wwwDir> <outDir> <baseUrl>
import { createHash } from 'node:crypto'
import { mkdirSync, readdirSync, readFileSync, statSync, writeFileSync } from 'node:fs'
import { join } from 'node:path'
import { crc32, deflateRawSync } from 'node:zlib'

/** The lowest native shell (APK versionName) that can run these screens. Raise it when the screens need a new native part. */
const MIN_NATIVE = '0.0.1'

const [wwwDir, outDir, baseUrl] = process.argv.slice(2)
if (!wwwDir || !outDir || !baseUrl) {
  console.error('Usage: node scripts/pack-phone-bundle.mjs <wwwDir> <outDir> <baseUrl>')
  process.exit(1)
}

const version = readFileSync(join(wwwDir, 'version.txt'), 'utf8').trim()
if (!/^\d{8}\.\d{4}$/.test(version)) throw new Error(`version.txt holds "${version}", not yyyyMMdd.HHmm`)

const files = readdirSync(wwwDir, { recursive: true, encoding: 'utf8' })
  .map((name) => name.replaceAll('\\', '/'))
  .filter((name) => statSync(join(wwwDir, name)).isFile())
  .sort()

/** A plain zip (deflate, no zip64): enough for a few megabytes of web files. */
function zip(entries) {
  const local = []
  const central = []
  let offset = 0
  for (const { name, data } of entries) {
    const nameBytes = Buffer.from(name, 'utf8')
    const packed = deflateRawSync(data)
    const crc = crc32(data)
    const header = Buffer.alloc(30)
    header.writeUInt32LE(0x04034b50, 0)
    header.writeUInt16LE(20, 4) // version needed
    header.writeUInt16LE(0x0800, 6) // UTF-8 names
    header.writeUInt16LE(8, 8) // deflate
    header.writeUInt32LE(crc, 14)
    header.writeUInt32LE(packed.length, 18)
    header.writeUInt32LE(data.length, 22)
    header.writeUInt16LE(nameBytes.length, 26)
    local.push(header, nameBytes, packed)

    const entry = Buffer.alloc(46)
    entry.writeUInt32LE(0x02014b50, 0)
    entry.writeUInt16LE(20, 4) // made by
    entry.writeUInt16LE(20, 6)
    entry.writeUInt16LE(0x0800, 8)
    entry.writeUInt16LE(8, 10)
    entry.writeUInt32LE(crc, 16)
    entry.writeUInt32LE(packed.length, 20)
    entry.writeUInt32LE(data.length, 24)
    entry.writeUInt16LE(nameBytes.length, 28)
    entry.writeUInt32LE(offset, 42)
    central.push(entry, nameBytes)
    offset += header.length + nameBytes.length + packed.length
  }
  const centralSize = central.reduce((n, b) => n + b.length, 0)
  const end = Buffer.alloc(22)
  end.writeUInt32LE(0x06054b50, 0)
  end.writeUInt16LE(entries.length, 8)
  end.writeUInt16LE(entries.length, 10)
  end.writeUInt32LE(centralSize, 12)
  end.writeUInt32LE(offset, 16)
  return Buffer.concat([...local, ...central, end])
}

const archive = zip(files.map((name) => ({ name, data: readFileSync(join(wwwDir, name)) })))
mkdirSync(outDir, { recursive: true })
writeFileSync(join(outDir, `${version}.zip`), archive)
const latest = {
  version,
  url: `${baseUrl.replace(/\/$/, '')}/app-update/${version}.zip`,
  checksum: createHash('sha256').update(archive).digest('hex'),
  minNative: MIN_NATIVE,
}
writeFileSync(join(outDir, 'latest.json'), JSON.stringify(latest, null, 2) + '\n')
console.log(`Packed ${files.length} files as ${version}.zip (${archive.length} bytes) into ${outDir}`)
