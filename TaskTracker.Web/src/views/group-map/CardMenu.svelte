<script lang="ts">
  import { onMount } from 'svelte'
  import type { Group } from '../../api/types'

  // The right-click menu of a card, also reached with the menu key or Shift+F10 on a focused card.

  let {
    title,
    groups,
    at,
    busy = false,
    onremove,
    onclose,
  }: {
    title: string
    /** The groups the task is directly in. */
    groups: Group[]
    /** Where it was asked for, from the top left of the map. */
    at: { x: number; y: number }
    /** A change is saving, so another would be ignored. */
    busy?: boolean
    onremove: (groupId: number) => void
    /** `refocus` says whether the card should have the focus again. */
    onclose: (refocus: boolean) => void
  } = $props()

  let menu: HTMLDivElement
  let place = $state({ x: 0, y: 0 })

  const items = () => [...menu.querySelectorAll('button')]

  onMount(() => {
    // Kept inside the map.
    const room = menu.offsetParent
    const inside = (wanted: number, length: number, space = Infinity) => Math.max(4, Math.min(wanted, space - length - 4))
    place = {
      x: inside(at.x, menu.offsetWidth, room?.clientWidth),
      y: inside(at.y, menu.offsetHeight, room?.clientHeight),
    }
    items()[0]?.focus({ preventScroll: true })
  })

  function onkeydown(event: KeyboardEvent) {
    if (event.key === 'Escape' || event.key === 'Tab') {
      event.preventDefault()
      onclose(true)
    } else if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault()
      const all = items()
      const next = all.indexOf(event.target as HTMLButtonElement) + (event.key === 'ArrowDown' ? 1 : -1)
      all[(next + all.length) % all.length]?.focus()
    }
  }

  function onoutside(event: PointerEvent) {
    if (!menu.contains(event.target as Node)) onclose(false)
  }
</script>

<svelte:window onpointerdowncapture={onoutside} />

<div
  class="menu"
  role="menu"
  tabindex="-1"
  aria-label="Groups of {title}"
  style:left="{place.x}px"
  style:top="{place.y}px"
  bind:this={menu}
  {onkeydown}
  oncontextmenu={(event) => event.preventDefault()}
>
  {#each groups as group (group.id)}
    <button type="button" role="menuitem" aria-disabled={busy} onclick={() => !busy && onremove(group.id)}>
      Remove from {group.name}
    </button>
  {/each}
</div>

<style>
  .menu {
    position: absolute;
    z-index: 3;
    display: grid;
    min-width: 10rem;
    max-width: min(18rem, 100% - 0.5rem);
    max-height: calc(100% - 0.5rem);
    overflow: auto;
    padding: 0.25rem;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.5rem;
    box-shadow: 0 0.25rem 0.75rem rgb(0 0 0 / 0.25);
  }

  button {
    text-align: left;
    border-color: transparent;
  }

  button[aria-disabled='true'] {
    color: var(--muted);
    cursor: default;
  }
</style>
