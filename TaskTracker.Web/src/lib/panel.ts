/** The top for an open panel that has grown: moved up just enough to stay on screen. */
export function keptOnScreen(top: number, height: number, viewport: number): number {
  return Math.max(8, Math.min(top, viewport - 8 - height))
}

/** The left for a panel: from its button's left edge, or back from its right edge where it would not fit. */
export function leftFor(button: { left: number; right: number }, width: number, viewport: number): number {
  const fits = button.left + width <= viewport - 8
  return Math.max(8, fits ? button.left : Math.min(button.right - width, viewport - 8 - width))
}
