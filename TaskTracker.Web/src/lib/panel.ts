/** The top for an open panel that has grown: moved up just enough to stay on screen. */
export function keptOnScreen(top: number, height: number, viewport: number): number {
  return Math.max(8, Math.min(top, viewport - 8 - height))
}
