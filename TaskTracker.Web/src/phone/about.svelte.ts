// What the app menu's About line shows in the phone app: the installed app's version, and how the last update
// check went. Kept apart from app-state so the menu does not load the outbox.

export const about = $state({
  /** The installed app (the APK), e.g. 0.0.1; empty in a browser. */
  shell: '',
  checking: false,
  /** The last check's answer, in words. */
  result: '',
})
