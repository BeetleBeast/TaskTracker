<script lang="ts">
  import { tick, untrack } from 'svelte'
  import { t } from '../i18n'
  import { isRepeatClick } from '../lib/card'
  import { taskMenu, type MenuItem } from '../lib/task-menu'
  import { data } from '../state/data.svelte'
  import { popover } from '../state/popover.svelte'
  import { closeTaskMenu, menu, menuBusy, runMenuAction, type OpenMenu } from '../state/task-menu.svelte'
  import { view } from '../state/view.svelte'

  // The menu of a task card, for every view: right-click, the menu key or Shift+F10.

  /** The label of the item whose submenu is out. */
  let sub = $state<string | null>(null)
  let confirming = $state(false)
  let main = $state<HTMLDivElement>()
  let side = $state<HTMLDivElement>()
  let place = $state({ x: 0, y: 0 })
  let sidePlace = $state({ x: 0, y: 0 })

  const open = $derived(menu.open)
  const sections = $derived(
    open ? taskMenu(open.tasks, data.groups, [...data.groups, ...data.archivedGroups], new Date()) : [],
  )
  const subItem = $derived(sections.flat().find((item) => item.label === sub && item.items))
  const words = t.tasks.menu
  const several = $derived((open?.tasks.length ?? 0) > 1)
  const name = $derived(several ? t.tasks.count(open!.tasks.length) : `“${open?.tasks[0].title}”`)
  const busy = $derived(menuBusy())

  const buttons = (panel: HTMLElement | undefined) => [...(panel?.querySelectorAll('button') ?? [])]
  const parentButton = () => buttons(main).find((b) => b.dataset.label === sub)

  /** Kept inside the window. */
  const inside = (wanted: number, length: number, space: number) => Math.max(4, Math.min(wanted, space - length - 4))

  // A new menu starts closed up, where it was asked for, with the focus on its first line.
  $effect(() => {
    const at: OpenMenu | null = menu.open
    untrack(() => {
      sub = null
      confirming = false
      if (!at) return
      place = { x: at.x, y: at.y }
      void tick().then(() => {
        if (menu.open !== at || !main) return
        place = {
          x: inside(at.x, main.offsetWidth, window.innerWidth),
          y: inside(at.y, main.offsetHeight, window.innerHeight),
        }
        buttons(main)[0]?.focus({ preventScroll: true })
      })
    })
  })

  // What it was opened over has gone or changed, and with it the versions it holds.
  $effect(() => {
    void data.revision
    void view.current
    void popover.open
    return () => closeTaskMenu(false)
  })

  /** Beside its line, on whichever side has room. */
  async function openSub(label: string, focus: boolean) {
    sub = label
    confirming = false
    await tick()
    const line = parentButton()?.getBoundingClientRect()
    if (!line || !side) return
    const width = side.offsetWidth
    sidePlace = {
      x: line.right + width + 4 <= window.innerWidth ? line.right : Math.max(4, line.left - width),
      y: inside(line.top - 4, side.offsetHeight, window.innerHeight),
    }
    if (focus) buttons(side)[0]?.focus({ preventScroll: true })
  }

  async function closeSub() {
    const line = parentButton()
    sub = null
    line?.focus({ preventScroll: true })
  }

  async function onpick(event: MouseEvent, item: MenuItem) {
    if (item.items) return openSub(item.label, event.detail === 0)
    if (!item.action || item.disabled || busy || !menu.open) return
    if (item.action.kind === 'delete') {
      confirming = true
      sub = null
      await tick()
      // The harmless answer, so that a second Enter does not delete.
      main?.querySelector<HTMLElement>('[data-keep]')?.focus()
      return
    }
    const { tasks, opener } = menu.open
    closeTaskMenu(true)
    void runMenuAction(item.action, tasks, opener)
  }

  function doDelete(event: MouseEvent) {
    // A double click on "Delete…" lands here.
    if (isRepeatClick(event) || busy || !menu.open) return
    const { tasks, opener } = menu.open
    closeTaskMenu(true)
    void runMenuAction({ kind: 'delete' }, tasks, opener)
  }

  function onhover(item: MenuItem, button: HTMLButtonElement, inSide: boolean) {
    button.focus({ preventScroll: true })
    if (inSide) return
    if (item.items) void openSub(item.label, false)
    else sub = null
  }

  function onkeydown(event: KeyboardEvent) {
    // Nothing behind the menu is to act on its keys: not the Map's, nor N, G, M or Escape.
    event.stopPropagation()
    const at = event.target as HTMLButtonElement
    const inSide = side?.contains(at) ?? false
    const all = buttons(inSide ? side : main)
    const go = (index: number) => all[(index + all.length) % all.length]?.focus()
    if (event.key === 'Escape') {
      if (inSide) void closeSub()
      else closeTaskMenu(true)
    } else if (event.key === 'Tab') closeTaskMenu(true)
    else if (event.key === 'ArrowDown') go(all.indexOf(at) + 1)
    else if (event.key === 'ArrowUp') go(all.indexOf(at) - 1)
    else if (event.key === 'Home') go(0)
    else if (event.key === 'End') go(all.length - 1)
    else if (event.key === 'ArrowRight' && !inSide && at.getAttribute('aria-haspopup')) void openSub(at.dataset.label!, true)
    else if (event.key === 'ArrowLeft' && inSide) void closeSub()
    else return
    event.preventDefault()
  }

  const outside = (target: EventTarget | null) =>
    !(target instanceof Node) || !(main?.contains(target) || side?.contains(target))

  function onpointerdown(event: PointerEvent) {
    if (menu.open && outside(event.target)) closeTaskMenu(false)
  }

  // The card it belongs to may move out from under it.
  function onscroll(event: Event) {
    if (menu.open && outside(event.target)) closeTaskMenu(false)
  }

  const role = (item: MenuItem) =>
    item.checked === undefined
      ? 'menuitem'
      : item.action?.kind === 'priority' || item.action?.kind === 'due'
        ? 'menuitemradio'
        : 'menuitemcheckbox'
</script>

<svelte:window
  onpointerdowncapture={onpointerdown}
  onscrollcapture={onscroll}
  onresize={() => closeTaskMenu(false)}
/>

{#snippet line(item: MenuItem, inSide: boolean)}
  <button
    type="button"
    role={role(item)}
    tabindex="-1"
    class={{ danger: item.danger }}
    data-label={item.label}
    aria-checked={item.checked}
    aria-haspopup={item.items ? 'menu' : undefined}
    aria-expanded={item.items ? sub === item.label : undefined}
    aria-disabled={item.disabled || (busy && !item.items) || undefined}
    style:padding-left={item.depth ? `${0.5 + item.depth * 0.9}rem` : undefined}
    onclick={(event) => onpick(event, item)}
    onpointerenter={(event) => onhover(item, event.currentTarget, inSide)}
  >
    {#if item.checked !== undefined}
      <span class="tick" aria-hidden="true">{item.checked === true ? '✓' : item.checked === 'mixed' ? '–' : ''}</span>
    {/if}
    <span class="label">{item.label}</span>
    {#if item.hint}<span class="hint">{item.hint}</span>{/if}
    {#if item.items}<span class="more" aria-hidden="true">▸</span>{/if}
  </button>
{/snippet}

{#if open}
  <!-- Using it must not close a popover that is open behind it. -->
  <div
    class="menu"
    role="menu"
    tabindex="-1"
    aria-label={words.actionsFor(several ? name : open.tasks[0].title)}
    data-keeps-popover
    style:left="{place.x}px"
    style:top="{place.y}px"
    bind:this={main}
    {onkeydown}
    oncontextmenu={(event) => event.preventDefault()}
  >
    {#if confirming}
      <p>{words.confirmDelete(name)}</p>
      <button type="button" role="menuitem" class="danger" aria-disabled={busy || undefined} onclick={doDelete}>{t.common.delete}</button>
      <button type="button" role="menuitem" data-keep onclick={() => closeTaskMenu(true)}>{words.keep(open.tasks.length)}</button>
    {:else}
      {#if several}<p class="count">{name}</p>{/if}
      {#each sections as section, i (i)}
        {#if i > 0}<hr />{/if}
        {#each section as item (item.label)}
          {@render line(item, false)}
        {/each}
      {/each}
    {/if}
  </div>
  {#if subItem}
    <div
      class="menu"
      role="menu"
      tabindex="-1"
      aria-label={subItem.label}
      data-keeps-popover
      style:left="{sidePlace.x}px"
      style:top="{sidePlace.y}px"
      bind:this={side}
      {onkeydown}
      oncontextmenu={(event) => event.preventDefault()}
    >
      {#each subItem.items! as item (item.action?.kind === 'group' ? item.action.id : item.label)}
        {@render line(item, true)}
      {/each}
    </div>
  {/if}
{/if}

<style>
  .menu {
    position: fixed;
    z-index: 40;
    display: grid;
    align-content: start;
    min-width: 11rem;
    max-width: min(18rem, 100vw - 0.5rem);
    max-height: calc(100vh - 0.5rem);
    overflow: auto;
    padding: 0.25rem;
    font-size: 0.875rem;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.5rem;
    box-shadow: 0 0.25rem 0.75rem rgb(0 0 0 / 0.25);
  }

  /* Closer than the app's other buttons, so that a long list stays in sight. */
  button {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    min-height: 0;
    padding: 0.25rem 0.5rem;
    line-height: 1.25;
    text-align: left;
    background: transparent;
    border-color: transparent;
  }

  /* The pointer moves the focus with it, so this marks both. */
  button:focus {
    background: var(--bg);
  }

  .label {
    flex: 1;
    min-width: 0;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .tick {
    flex: none;
    width: 0.75rem;
    text-align: center;
  }

  .hint,
  .more,
  .count {
    color: var(--muted);
  }

  .hint {
    font-size: 0.75rem;
  }

  .danger {
    color: var(--overdue);
  }

  button[aria-disabled='true'] {
    color: var(--muted);
    cursor: default;
  }

  hr {
    width: 100%;
    margin: 0.25rem 0;
    border: 0;
    border-top: 1px solid var(--border);
  }

  p {
    margin: 0;
    padding: 0.25rem 0.5rem;
  }
</style>
