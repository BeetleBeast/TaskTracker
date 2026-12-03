<script lang="ts">
  import { groupColor } from '../../lib/colors'
  import { minimapBounds, minimapPoint } from '../../lib/group-map/camera'
  import { groupCss } from '../../lib/group-map/draw'
  import { area, type Rect } from '../../lib/group-map/geometry'
  import { visibleWorldRect, type Size, type Viewport } from '../../lib/group-map/viewport'
  import { data } from '../../state/data.svelte'

  let {
    rects,
    viewport,
    size,
    onjump,
  }: {
    rects: ReadonlyMap<number, Rect>
    viewport: Viewport
    size: Size
    onjump: (world: { x: number; y: number }) => void
  } = $props()

  const BOX = { w: 180, h: 120 }

  const bounds = $derived(minimapBounds([...rects.values()], BOX))
  const view = $derived(visibleWorldRect(viewport, size))
  const colors = $derived(new Map(data.groups.map((g) => [g.id, groupCss(groupColor(g))])))
  // Largest first, so that a group inside another is drawn on top of it.
  const shapes = $derived([...rects].sort(([, a], [, b]) => area(b) - area(a)))

  function jump(event: PointerEvent & { currentTarget: Element }) {
    const box = event.currentTarget.getBoundingClientRect()
    const point = { x: event.clientX - box.left, y: event.clientY - box.top }
    onjump(minimapPoint(bounds, { w: box.width, h: box.height }, point))
  }

  function onpointerdown(event: PointerEvent & { currentTarget: Element }) {
    if (event.button !== 0) return
    event.currentTarget.setPointerCapture(event.pointerId)
    jump(event)
  }

  function onpointermove(event: PointerEvent & { currentTarget: Element }) {
    if (event.currentTarget.hasPointerCapture(event.pointerId)) jump(event)
  }
</script>

<!-- A pointer shortcut only: the keyboard moves the map itself, and the group key goes to a group. -->
<div class="minimap" aria-hidden="true">
  <svg
    role="presentation"
    width={BOX.w}
    height={BOX.h}
    viewBox="{bounds.x} {bounds.y} {bounds.w} {bounds.h}"
    {onpointerdown}
    {onpointermove}
  >
    {#each shapes as [id, rect] (id)}
      <rect
        x={rect.x}
        y={rect.y}
        width={rect.w}
        height={rect.h}
        style:fill={colors.get(id)?.fill ?? 'transparent'}
        style:stroke={colors.get(id)?.outline ?? 'var(--muted)'}
        vector-effect="non-scaling-stroke"
      />
    {/each}
    <rect class="view" x={view.x} y={view.y} width={view.w} height={view.h} vector-effect="non-scaling-stroke" />
  </svg>
</div>

<style>
  .minimap {
    overflow: hidden;
    background: var(--bg);
    border: 1px solid var(--border);
    border-radius: 0.6rem;
  }

  svg {
    display: block;
    cursor: pointer;
    touch-action: none;
  }

  .view {
    fill: none;
    stroke: var(--fg);
    stroke-width: 1.5;
  }
</style>
