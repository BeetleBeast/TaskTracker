// Slides a card to its new place. Done by hand because a CSS transition is lost when the element is
// moved in the page, and a card that changes group is moved there to keep the Tab order.

const GLIDE_MS = 180

/** Where each card element was last put. */
const places = new WeakMap<Element, { x: number; y: number }>()

/** An attachment for a card at world point (x, y). Nothing moves when it first appears. */
export function glide(x: number, y: number) {
  return (node: HTMLElement) => {
    const from = places.get(node)
    places.set(node, { x, y })
    if (!from || (from.x === x && from.y === y) || matchMedia('(prefers-reduced-motion: reduce)').matches) return
    node.animate(
      [
        { left: `${from.x}px`, top: `${from.y}px` },
        { left: `${x}px`, top: `${y}px` },
      ],
      { duration: GLIDE_MS, easing: 'ease-out' },
    )
  }
}
