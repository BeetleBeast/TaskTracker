import type { CapacitorConfig } from '@capacitor/cli'

// The phone screens (TaskTracker.Web, `npm run build:phone`) are built into www/ and packed into the APK.
// Newer screens arrive over the air from the server's /app-update/ (see TaskTracker.Web/src/phone/native.ts).
const config: CapacitorConfig = {
  appId: 'eu.beetlebeast.tasktracker',
  appName: 'TaskTracker',
  webDir: 'www',
  plugins: {
    // Self-hosted and manual: the app decides when to look (native.ts), and nothing is reported to Capgo.
    CapacitorUpdater: { autoUpdate: false, statsUrl: '' },
  },
}

export default config
