<script lang="ts">
  import FirstSteps from '../../components/FirstSteps.svelte'
  import { onDestroy, tick, untrack } from 'svelte'
  import { fade } from 'svelte/transition'
  import type { TaskQuery } from '../../api/tasks'
  import GroupMark from '../../components/GroupMark.svelte'
  import TaskCard from '../../components/TaskCard.svelte'
  import { searchDebounce, toTaskQuery } from '../../lib/filter'
  import { CARD_ZOOM, FADE_MS, FIT_PADDING, focusRect, overviewTarget } from '../../lib/group-map/camera'
  import { dragNote, isTextEntry, isUndoKey, landingSlots, previewDrop } from '../../lib/group-map/drag'
  import {
    aboveLabelWidth,
    boxLabelArea,
    drawOrder,
    labelArea,
    overlapAreas,
    readingOrder,
    visibleCards,
  } from '../../lib/group-map/draw'
  import { boxAt } from '../../lib/group-map/hit'
  import { mapShortcut, selectionBounds } from '../../lib/group-map/keys'
  import { showsContent } from '../../lib/card-content'
  import { CARD, cardBox } from '../../lib/group-map/place-tasks'
  import { NO_GROUP } from '../../lib/group-map/regions'
  import {
    fitRects,
    lodFor,
    screenToWorld,
    showsAll,
    visibleGroupIds,
    visibleWorldRect,
  } from '../../lib/group-map/viewport'
  import { groupsOf, isInGroup } from '../../lib/groups'
  import { data } from '../../state/data.svelte'
  import { filter } from '../../state/filter.svelte'
  import { changes, removeFromGroup, undoChange } from '../../state/group-changes.svelte'
  import {
    ensureLoaded,
    ensureStats,
    evictFar,
    groupParents,
    initMap,
    map,
    reset,
    retidy,
    stopStats,
  } from '../../state/map.svelte'
  import { closePopover, openPopover, popover } from '../../state/popover.svelte'
  import { search } from '../../state/search.svelte'
  import { selected, selectOnClick } from '../../state/selection.svelte'
  import { moveTasks } from '../../state/status-changes.svelte'
  import { openTask } from '../../state/task-popover.svelte'
  import { session } from '../../state/session.svelte'
  import { ui } from '../../state/ui.svelte'
  import { undo } from '../../state/undo.svelte'
  import { Camera, pointIn } from './camera.svelte'
  import CardMenu from './CardMenu.svelte'
  import DropChip from './DropChip.svelte'
  import { glide } from './glide'
  import GroupKey from './GroupKey.svelte'
  import GroupRect from './GroupRect.svelte'
  import Minimap from './Minimap.svelte'
  import { MapPointer } from './pointer.svelte'
  import { Seek } from './seek.svelte'
  import Toast from '../../components/Toast.svelte'

  // The camera and what moves it.

  // A flight cut short ends the pause in loading. The wheel gives up what the map was on its way to.
  const camera = new Camera(
    () => scheduleLoad(),
    () => seek.stop(),
    () => map.rects,
  )
  const pointer = new MapPointer(camera, {
    cardsShown: () => lodFor(camera.viewport.scale) !== 'overview',
    zoomTarget,
  })

  // Zooming from the overview.

  /** Where a click on the overview goes: to the box there, if there is one. */
  function zoomTarget(screen: { x: number; y: number }) {
    if (lodFor(camera.viewport.scale) !== 'overview') return null
    const point = screenToWorld(camera.viewport, camera.size, screen)
    const box = boxAt(point, map.rects, groupParents())
    return box && overviewTarget(box, point, camera.size)
  }

  /** The same from the keyboard, with a group's label focused. */
  function zoomToGroup(id: number) {
    const rect = map.rects.get(id)
    if (!rect) return
    seek.stop()
    // A group too large to fit is entered at its top left, where its cards start.
    const start = {
      x: rect.x + Math.min(rect.w, camera.size.w / CARD_ZOOM) / 2,
      y: rect.y + Math.min(rect.h, camera.size.h / CARD_ZOOM) / 2,
    }
    // The label goes away with the overview, and would take the focus with it.
    surface?.focus({ preventScroll: true })
    camera.flyTo(overviewTarget(rect, start, camera.size))
  }

  // Opens on all the groups.
  $effect(() => camera.fit(map.rects))

  // Loading.

  // Lays the groups out, and again when their ids or parents change.
  $effect(() => {
    void data.groups
    void data.loading
    void initMap()
  })

  let frame = 0
  /** Set while a changed search waits for a pause in typing. */
  let reloadPending = false

  /** Loads for the view at the next animation frame, however often it changes until then. */
  function scheduleLoad() {
    frame ||= requestAnimationFrame(loadView)
  }

  function loadView() {
    frame = 0
    // A flight passes over groups that are not worth loading; its end schedules again.
    if (!camera.fitted || reloadPending || camera.flying) return
    const visible = visibleGroupIds(camera.viewport, camera.size, map.rects)
    const lod = lodFor(camera.viewport.scale)
    void ensureLoaded(visible, lod)
    // Counting the no group area takes many requests, so only the overview, which shows it, asks.
    void ensureStats(lod === 'overview' ? visible : visible.filter((id) => id !== NO_GROUP))
    evictFar(visibleWorldRect(camera.viewport, camera.size))
    // After ensureLoaded, which says how to load.
    void seek.look()
  }

  $effect(() => {
    void camera.viewport
    void camera.size
    void map.rects
    scheduleLoad()
  })

  /** Starts the loading over. */
  function reload() {
    reset()
    // Tries the layout again if it failed; otherwise this does nothing.
    void initMap()
    scheduleLoad()
  }

  // As text, so that a change which leaves the query the same does not reload.
  const filterKey = $derived(JSON.stringify(toTaskQuery(filter)))
  const debounce = searchDebounce(filter.search)

  // Also runs when the map opens: what the state holds from last time may be out of date.
  $effect(() => {
    void data.revision
    const query: TaskQuery = JSON.parse(filterKey)
    reloadPending = true
    const timer = setTimeout(() => {
      reloadPending = false
      debounce.loaded(query)
      reload()
    }, debounce.delay(query))
    return () => clearTimeout(timer)
  })

  onDestroy(() => {
    gone = true
    seek.stop()
    search.picked = null
    // Its tasks are the map's. A sign-in screen keeps it, to be shown again.
    if (popover.open === 'addToGroup' && !session.needsLogin) closePopover()
    cancelAnimationFrame(frame)
    camera.destroy()
    pointer.destroy()
    // Or the toast would show again when the map is next opened.
    changes.message = ''
    // The state outlives the view: without this it would go on loading pages for a map nobody sees.
    void ensureLoaded([], 'overview')
    stopStats()
  })

  // Dragging and undo.

  // A drag's target can change under a still pointer: the camera or the layout moves.
  $effect(() => {
    void camera.viewport
    void camera.size
    void map.rects
    untrack(() => pointer.retarget())
  })

  function onundokey(event: KeyboardEvent) {
    // A field has an undo of its own.
    if (isTextEntry(event.target) || popover.open !== null || (undo.entries.length === 0 && !changes.busy)) return
    event.preventDefault()
    // Nor while dragging; and a key held down undoes one change only.
    if (!event.repeat && !pointer.carried) void undoChange()
  }

  let surface = $state<HTMLElement>()
  let gone = false

  function focusCard(taskId: number) {
    // Not the one in a layer that is fading out.
    surface
      ?.querySelector<HTMLElement>(`.cards:not([inert]) [data-task-id="${taskId}"] [role="button"]`)
      ?.focus({ preventScroll: true })
  }

  // Going to a search result.

  const seek = new Seek({
    schedule: scheduleLoad,
    flyTo: (card) => {
      const box = cardBox(card)
      camera.flyTo({ cx: box.x + box.w / 2, cy: box.y + box.h / 2, scale: 1 })
    },
  })

  $effect(() => {
    const task = search.picked
    if (!task) return
    search.picked = null
    untrack(() => seek.start(task))
  })

  // More typing, or another filter, is turning to something else.
  $effect(() => {
    void filter.search
    void filterKey
    untrack(() => seek.follow())
  })

  // So is opening a popover: the card found must not take the focus from it.
  $effect(() => {
    if (popover.open !== null) untrack(() => seek.stop())
  })

  // Keys, buttons and the card menu.

  function addSelectionToGroup(opener: HTMLElement | null) {
    if (selected.size === 0) seek.note = 'Select tasks first, then press G to add them to a group.'
    else {
      seek.note = ''
      openPopover('addToGroup', opener)
    }
  }

  function fitSelection() {
    const bounds = selectionBounds(map.placed, selected)
    if (bounds) {
      seek.stop()
      camera.flyTo(focusRect(bounds, camera.size))
    } else if (selected.size === 0) seek.note = 'Select tasks first, then press F to show them.'
    else seek.note = 'No selected task has a card on the map.'
  }

  function onwindowkeydown(event: KeyboardEvent) {
    if (event.defaultPrevented) return
    if (isUndoKey(event)) {
      onundokey(event)
      return
    }
    const target = event.target as Node
    const shortcut = mapShortcut(event, {
      typing: isTextEntry(target) || (target instanceof Element && target.closest('.search') !== null),
      overlay: popover.open !== null || menu !== null,
      onMap: target === document.body || (surface?.contains(target) ?? false),
    })
    if (!shortcut || !camera.ready) return
    if (shortcut === 'camera') {
      seek.stop()
      camera.onkeydown(event, map.rects)
      return
    }
    // Or the letter would be typed into the popover it opens.
    event.preventDefault()
    if (shortcut === 'fitSelection') fitSelection()
    else if (!pointer.carried) {
      const focused = document.activeElement as HTMLElement | null
      addSelectionToGroup(focused === document.body ? (surface ?? null) : focused)
    }
  }

  async function onretidy() {
    seek.stop()
    // The rectangles may be anywhere afterwards, so all of them are shown.
    if ((await retidy()) && !gone) camera.flyTo(fitRects([...map.rects.values()], camera.size, FIT_PADDING))
  }

  function remove(taskId: number, groupId: number) {
    // The button or menu used goes away, and would take the focus with it.
    focusCard(taskId)
    menu = null
    const task = map.tasks.get(taskId)
    if (changes.busy) seek.note = 'The last change is still saving. Try again.'
    else if (task) void removeFromGroup(task, groupId)
  }

  let menu = $state.raw<{ taskId: number; x: number; y: number } | null>(null)

  // The menu belongs where its card was.
  $effect(() => {
    void camera.viewport
    untrack(() => (menu = null))
  })

  // A menu whose task has gone, or has no group of its own left, offers nothing, and would still keep
  // the shortcuts off.
  $effect(() => {
    if (!menu) return
    const task = map.tasks.get(menu.taskId)
    if (!task || groupsOf(task, data.groups).length === 0) menu = null
  })

  function oncontextmenu(event: MouseEvent & { currentTarget: HTMLElement }) {
    // A finger resting on a card picks it up instead; selected, a full card has its own remove buttons.
    const press = (event as MouseEvent & { pointerType?: string }).pointerType
    if (press === 'touch' || press === 'pen') return event.preventDefault()
    const slot = (event.target as Element).closest<HTMLElement>('.slot')
    if (!slot || pointer.carried) return
    const task = map.tasks.get(Number(slot.dataset.taskId))
    // Without a group there is nothing to offer, so the browser's own menu shows.
    if (!task || groupsOf(task, data.groups).length === 0) return
    event.preventDefault()
    menu = { taskId: task.id, ...pointIn(event.currentTarget, event) }
  }

  function closeMenu(refocus: boolean) {
    if (refocus && menu) focusCard(menu.taskId)
    menu = null
  }

  function onsurfacepointerdown(event: PointerEvent & { currentTarget: HTMLElement }) {
    seek.stop()
    pointer.onpointerdown(event)
  }

  // What is drawn.

  const lod = $derived(lodFor(camera.viewport.scale))
  const parents = $derived(groupParents())
  // The minimap would only repeat the screen.
  const allShown = $derived(camera.ready && showsAll(camera.viewport, camera.size, map.rects))
  const order = $derived(drawOrder(map.rects, parents))
  const hatched = $derived(overlapAreas(map.rects, parents))
  const labelAreas = $derived(new Map(order.map((id) => [id, labelArea(id, map.rects, parents)])))
  const boxAreas = $derived(new Map(order.map((id) => [id, boxLabelArea(id, map.rects, parents)])))
  const groupsById = $derived(new Map(data.groups.map((g) => [g.id, g])))
  const hidden = $derived(new Map(map.overflow.map((o) => [o.main, o.count])))
  // A plain copy: filtering it on every pan is much quicker than reading through the state proxy.
  const placed = $derived($state.snapshot(map.placed))
  // In reading order, which is the order Tab takes.
  const cards = $derived(
    camera.ready ? readingOrder(visibleCards(placed, visibleWorldRect(camera.viewport, camera.size)), map.rects) : [],
  )
  const menuTask = $derived(menu ? map.tasks.get(menu.taskId) : undefined)

  const carried = $derived(pointer.carried ?? [])
  const lifted = $derived(new Set(carried.map((t) => t.id)))
  const target = $derived(new Set(pointer.over))
  const preview = $derived(
    carried.length > 0 && pointer.over.length > 0
      ? previewDrop(carried, pointer.over, parents, map.rects, (id) => groupsById.get(id)?.name ?? 'No group')
      : null,
  )
  const landing = $derived(
    preview ? landingSlots([...map.tasks.values()], preview.changes, map.rects, parents, placed) : [],
  )
  const groupsOfIds = (ids: number[]) => ids.flatMap((id) => groupsById.get(id) ?? [])

  // Down here because it runs at once, and so needs what it reads to be there.
  // A card moved in the page to its place in the Tab order, or redrawn at another zoom, drops the focus.
  $effect.pre(() => {
    void cards
    void lod
    const slot = document.activeElement?.closest<HTMLElement>('.slot')
    if (!slot || !surface?.contains(slot)) return
    const id = Number(slot.dataset.taskId)
    void tick().then(() => {
      const active = document.activeElement
      if (active !== document.body && !active?.closest('[inert]')) return
      // The overview has no card to give it to.
      if (lodFor(camera.viewport.scale) === 'overview') surface?.focus({ preventScroll: true })
      else focusCard(id)
    })
  })
</script>

<svelte:window
  onpointermove={pointer.onpointermove}
  onpointerup={pointer.onpointerup}
  onpointercancel={pointer.onpointercancel}
  onkeydowncapture={pointer.onkeydown}
  onkeydown={onwindowkeydown}
  onkeyup={pointer.onkeyup}
/>

<div class={['group-map', { carrying: pointer.carried }]} {@attach camera.wheelZoom}>
  <!-- The map is a widget of its own: it takes focus, keys and pointers. -->
  <!-- svelte-ignore a11y_no_noninteractive_tabindex, a11y_no_noninteractive_element_interactions -->
  <div
    bind:this={surface}
    class={['surface', { dragging: pointer.panning, overview: lod === 'overview' }]}
    role="application"
    aria-label="Map. Arrow keys move, plus and minus zoom, 0 shows everything, G adds the selected tasks to a group, F shows them. Zoomed far out, Tab goes through the groups and Enter zooms in."
    tabindex="0"
    bind:clientWidth={camera.width}
    bind:clientHeight={camera.height}
    onpointerdown={onsurfacepointerdown}
    {oncontextmenu}
    onlostpointercapture={pointer.onlostpointercapture}
    onclickcapture={pointer.onclickcapture}
    ondblclick={pointer.ondblclick}
  >
    {#if camera.ready}
      {@const { cx, cy, scale } = camera.viewport}
      <div
        class="world"
        style:transform="translate({camera.width / 2 - cx * scale}px, {camera.height / 2 -
          cy * scale}px) scale({scale})"
        style:--scale={scale}
        style:--inv={1 / scale}
        style:--px="{1 / scale}px"
      >
        {#each order as id (id)}
          {@const group = groupsById.get(id) ?? null}
          <!-- A group that has just gone keeps its rectangle until the next layout. -->
          {#if group || id === NO_GROUP}
            <GroupRect
              {group}
              rect={map.rects.get(id)!}
              stats={map.stats.get(id)}
              {lod}
              labelArea={labelAreas.get(id)}
              aboveWidth={aboveLabelWidth(id, labelAreas, parents)}
              hidden={hidden.get(id)}
              target={target.has(id)}
              boxArea={boxAreas.get(id)}
              onzoom={() => zoomToGroup(id)}
            />
          {/if}
        {/each}

        {#each hatched as { key, rect } (key)}
          <div
            class="hatch"
            style:left="{rect.x}px"
            style:top="{rect.y}px"
            style:width="{rect.w}px"
            style:height="{rect.h}px"
          ></div>
        {/each}

        <!-- A layer for each zoom level, so that the old one and the new fade across each other. -->
        {#key lod}
          <div class="cards" transition:fade={{ duration: FADE_MS }}>
            {#if lod !== 'overview'}
              {#each cards as card (card.id)}
                <!-- A card can be there a moment longer than its task. -->
                {@const task = map.tasks.get(card.id)}
                {#if task}
                  {@const dimmed =
                    ui.highlightGroupId !== null &&
                    !isInGroup(task.groupIds, ui.highlightGroupId, [...data.groups, ...data.archivedGroups])}
                  <div
                    class={['slot', { lifted: lifted.has(card.id), held: pointer.held === card.id, found: seek.marked?.id === card.id }]}
                    {@attach glide(card.x, card.y)}
                    {@attach seek.marked?.id === card.id ? seek.takeFocus : undefined}
                    data-task-id={card.id}
                    style:left="{card.x}px"
                    style:top="{card.y}px"
                    style:width="{CARD.w}px"
                    style:height="{cardBox(card).h}px"
                  >
                    <TaskCard
                      {task}
                      groups={groupsOf(task, data.groups)}
                      size={lod}
                      selected={selected.has(card.id)}
                      onselect={(event) => selectOnClick(card.id, event)}
                      onopen={(element) => void openTask(card.id, element, undefined, task)}
                      oncomplete={() => void moveTasks([task], 'Done')}
                      showContent={showsContent(lod, card.rows)}
                      onremovegroup={(groupId) => remove(card.id, groupId)}
                      touchSelects
                    />
                    {#if card.echoes.length > 0}
                      <!-- Three marks fit in the height of a card; past that, two and a count. -->
                      {@const shown = card.echoes.length > 3 ? 2 : card.echoes.length}
                      <span class={['echoes', { dimmed }]}>
                        <span class="sr-only">Also in</span>
                        {#each card.echoes.slice(0, shown) as echo (echo)}
                          {@const group = groupsById.get(echo)}
                          {#if group}
                            <GroupMark groups={[group]} size={13} />
                          {/if}
                        {/each}
                        {#if card.echoes.length > shown}
                          <span>+{card.echoes.length - shown}</span>
                        {/if}
                      </span>
                    {/if}
                  </div>
                {/if}
              {/each}
            {/if}
          </div>
        {/key}

        <!-- Where the dragged cards would go. -->
        {#each lod === 'overview' ? [] : landing as slot (slot.id)}
          <div
            class="landing"
            style:left="{slot.x}px"
            style:top="{slot.y}px"
            style:width="{CARD.w}px"
            style:height="{cardBox(slot).h}px"
          ></div>
        {/each}
      </div>
    {/if}
  </div>

  {#if pointer.marquee}
    <div
      class="marquee"
      style:left="{pointer.marquee.x}px"
      style:top="{pointer.marquee.y}px"
      style:width="{pointer.marquee.w}px"
      style:height="{pointer.marquee.h}px"
    ></div>
  {/if}

  {#if !data.loadError}<FirstSteps where="map" />{/if}

  <div class="messages">
    {#if map.error}
      <p class="error" role="alert">{map.error}</p>
      <button type="button" onclick={reload}>Retry</button>
    {:else if !camera.ready || map.loadingSample}
      <p role="status">Loading…</p>
    {/if}
    {#if pointer.note}
      <p role="status">{pointer.note}</p>
    {/if}
    <!-- Always there, so that screen readers hear what is put into it. -->
    <div role="status">
      {#if seek.note}
        <p>{seek.note}</p>
      {/if}
    </div>
  </div>

  <div class="actions">
    {#if selected.size > 0}
      <!-- The way to add to a group without dragging or a keyboard. -->
      <button
        type="button"
        aria-haspopup="dialog"
        aria-expanded={popover.open === 'addToGroup'}
        aria-keyshortcuts="G"
        onclick={(event) => addSelectionToGroup(event.currentTarget)}
      >
        Add to group
      </button>
    {/if}
    <button
      type="button"
      title="Lay the groups out again"
      disabled={map.rects.size === 0 || map.loadingSample}
      onclick={onretidy}
    >
      Re-tidy
    </button>
  </div>

  {#if menu && menuTask}
    <!-- Keyed, so that another card gets a menu that takes the focus again. -->
    {#key menu}
      <CardMenu
        title={menuTask.title}
        groups={groupsOf(menuTask, data.groups)}
        at={menu}
        busy={changes.busy}
        onremove={(groupId) => remove(menuTask.id, groupId)}
        onclose={closeMenu}
      />
    {/key}
  {/if}

  <!-- Scrolling the key moves its entries under a drag. -->
  <div class="key" onscrollcapture={() => pointer.retarget()}>
    <GroupKey
      onpick={(id) => {
        seek.stop()
        camera.flyToRect(map.rects.get(id))
      }}
      dropTarget={pointer.overKey}
    />
  </div>

  {#if camera.ready}
    <div class={['corner', { hidden: allShown }]}>
      <Minimap
        rects={map.rects}
        viewport={camera.viewport}
        size={camera.size}
        onjump={(p) => {
          seek.stop()
          camera.jumpTo(p)
        }}
      />
    </div>
  {/if}

  <div class="toast-place">
    <Toast
      shortcut="Control+Z"
      message={changes.message}
      lasting={changes.busy}
      onundo={changes.undoable ? () => void undoChange() : undefined}
    />
  </div>

  <!-- The dragged stack, on the side of the pointer with more room, so that it covers no target. -->
  {#if carried.length > 0}
    <div
      class={['follower', { before: pointer.at.x > camera.width / 2, over: pointer.at.y > camera.height / 2 }]}
      style:left="{pointer.at.x}px"
      style:top="{pointer.at.y}px"
    >
      <div class={['stack', { many: carried.length > 1 }]}>
        <span class="stack-title">{carried[0].title}</span>
        <span class="count"><span class="sr-only">Tasks:</span> {carried.length}</span>
      </div>
      {#if preview}
        <DropChip
          kept={groupsOfIds(preview.kept)}
          added={groupsOfIds(preview.added)}
          count={preview.count}
          note={dragNote(preview.notes, pointer.notOnMap, changes.busy)}
        />
      {/if}
    </div>
  {/if}
</div>

<style>
  /* The map fills the window below the top bar, with no padding and nothing for the page to scroll. */
  :global(main:has(> .group-map)) {
    display: flex;
    flex: none;
    flex-direction: column;
    box-sizing: border-box;
    height: calc(100dvh - var(--topbar-height, 3.5rem));
    padding: 0;
  }

  .group-map {
    position: relative;
    /* Keeps the map's layers under the top bar's popovers. */
    isolation: isolate;
    flex: 1;
    min-height: 0;
    overflow: clip;
  }

  .surface {
    position: absolute;
    inset: 0;
    /* Not hidden: a box that clips with hidden can still be scrolled by the browser. */
    overflow: clip;
    cursor: grab;
    touch-action: none;
    user-select: none;
  }

  .surface.overview :global(.area) {
    cursor: zoom-in;
  }

  .surface.dragging,
  .surface.overview.dragging :global(.area),
  .carrying .surface.overview :global(.area),
  .carrying,
  .carrying :global(*),
  .carrying .slot :global(.card) {
    cursor: grabbing;
  }

  .surface:focus-visible {
    outline-offset: -3px;
  }

  .world {
    position: absolute;
    top: 0;
    left: 0;
    transform-origin: 0 0;
  }

  .hatch {
    position: absolute;
    border-radius: calc(10 * var(--px));
    background: repeating-linear-gradient(
      45deg,
      color-mix(in srgb, var(--fg) 22%, transparent) 0 var(--px),
      transparent 0 calc(8 * var(--px))
    );
  }

  /* Over the groups' outlines, under their labels, also while it fades. */
  .cards {
    position: absolute;
    top: 0;
    left: 0;
    z-index: 2;
  }

  .slot {
    position: absolute;
    z-index: 2;
    display: flex;
    cursor: grab;
  }

  /* A card with remove buttons comes wrapped in a frame, which then takes the card's room. */
  .slot > :global(.card),
  .slot > :global(.frame) {
    flex: 1;
  }

  .slot :global(.card) {
    cursor: grab;
  }

  /* The card gone to from the search. */
  .slot.found {
    border-radius: 0.4rem;
    outline: calc(2 * var(--px)) dashed var(--accent);
    outline-offset: calc(7 * var(--px));
  }

  /* The ring keeps its width on screen when zoomed far out. */
  .slot :global(.card.selected) {
    box-shadow: 0 0 0 calc(2.5 * var(--px)) var(--accent);
  }

  /* Beside the card inside its box, so that they cover none of its text. */
  .echoes {
    display: flex;
    flex: none;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    gap: 1px;
    padding-left: 2px;
    font-size: 0.625rem;
    font-weight: 700;
    line-height: 1;
  }

  .dimmed {
    opacity: 0.35;
  }

  /* As does the focus outline, kept apart from the ring. */
  .slot :global(.card:focus-visible) {
    outline-width: calc(2 * var(--px));
    outline-offset: calc(2 * var(--px));
  }

  .slot :global(.card.selected:focus-visible) {
    outline-offset: calc(4 * var(--px));
  }

  /* Picked up by a finger. */
  .held {
    scale: 1.06;
    filter: drop-shadow(0 calc(4 * var(--px)) calc(8 * var(--px)) rgb(0 0 0 / 0.35));
  }

  /* The originals of a drag stay where they are: nothing leaves a group. */
  .lifted {
    opacity: 0.35;
  }

  .landing {
    position: absolute;
    z-index: 2;
    box-sizing: border-box;
    border: calc(1.5 * var(--px)) dashed var(--fg);
    border-radius: 0.4rem;
    pointer-events: none;
  }

  .marquee {
    position: absolute;
    box-sizing: border-box;
    background: color-mix(in srgb, var(--accent) 12%, transparent);
    border: 1px dashed var(--accent);
    pointer-events: none;
  }

  .messages {
    position: absolute;
    top: 0.75rem;
    left: 0.75rem;
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.5rem;
    /* Clear of the buttons beside them. */
    max-width: calc(100% - 17rem);
  }

  .messages p {
    margin: 0;
    padding: 0.25rem 0.6rem;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.4rem;
  }

  .actions {
    position: absolute;
    top: 0.75rem;
    right: 0.75rem;
    display: flex;
    gap: 0.5rem;
  }

  /* Clear of the minimap beside it, also in a narrow window. */
  .key {
    position: absolute;
    bottom: 0.75rem;
    left: 0.75rem;
    display: flex;
    flex-direction: column;
    width: max-content;
    max-width: min(16rem, 100% - 13.5rem);
    max-height: 45%;
  }

  .corner {
    position: absolute;
    right: 0.75rem;
    bottom: 0.75rem;
    transition:
      opacity 120ms,
      visibility 120ms;
  }

  .corner.hidden {
    visibility: hidden;
    opacity: 0;
  }

  /* On a phone the minimap would take half the width, and a pinch does its job. */
  @media (max-width: 40rem) {
    .corner {
      display: none;
    }

    .key {
      max-width: calc(100% - 1.5rem);
    }

    .messages {
      max-width: calc(100% - 9rem);
    }
  }

  /* Below the messages and buttons. */
  .toast-place {
    position: absolute;
    top: 3.25rem;
    left: 50%;
    width: max-content;
    max-width: calc(100% - 1.5rem);
    transform: translateX(-50%);
  }

  /* Never under the pointer: what is there is found from the pointer's place. */
  .follower {
    position: absolute;
    z-index: 1;
    display: flex;
    flex-direction: column;
    align-items: flex-start;
    gap: 0.375rem;
    width: max-content;
    max-width: 18rem;
    margin: 0.75rem 0 0 0.75rem;
    pointer-events: none;
  }

  .follower.before {
    align-items: flex-end;
    translate: calc(-100% - 1.5rem) 0;
  }

  .follower.over {
    translate: 0 calc(-100% - 1.5rem);
  }

  .follower.before.over {
    translate: calc(-100% - 1.5rem) calc(-100% - 1.5rem);
  }

  .stack {
    position: relative;
    box-sizing: border-box;
    width: 10rem;
    padding: 0.5rem;
    font-size: 0.8125rem;
    background: var(--bg);
    border: 1px solid var(--accent);
    border-radius: 0.4rem;
  }

  /* The edges of the cards under the top one. */
  .stack.many {
    box-shadow:
      3px 3px 0 -1px var(--bg),
      3px 3px 0 0 var(--accent),
      6px 6px 0 -1px var(--bg),
      6px 6px 0 0 var(--accent);
  }

  .stack-title {
    display: block;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .count {
    position: absolute;
    top: -0.6rem;
    right: -0.6rem;
    box-sizing: border-box;
    min-width: 1.25rem;
    padding: 0 0.25rem;
    color: var(--bg);
    background: var(--accent);
    border-radius: 0.75rem;
    font-weight: 700;
    line-height: 1.25rem;
    text-align: center;
  }
</style>
