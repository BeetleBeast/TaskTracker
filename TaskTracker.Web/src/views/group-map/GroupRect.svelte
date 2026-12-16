<script lang="ts">
  import { t } from '../../i18n'
  import { fade } from 'svelte/transition'
  import type { Group } from '../../api/types'
  import { groupColor } from '../../lib/colors'
  import { FADE_MS } from '../../lib/group-map/camera'
  import { groupCss, milestoneText } from '../../lib/group-map/draw'
  import type { Rect } from '../../lib/group-map/geometry'
  import type { Lod } from '../../lib/group-map/viewport'
  import { data } from '../../state/data.svelte'
  import type { GroupStats } from '../../state/map.svelte'
  import { ui } from '../../state/ui.svelte'

  // Drawn in world units inside the map's scaled layer, which sets --scale (screen pixels per world
  // unit), --inv (its inverse) and --px (one screen pixel).
  let {
    group,
    rect,
    stats,
    lod,
    labelArea = rect,
    aboveWidth = labelArea.w,
    hidden = 0,
    target = false,
    boxArea = rect,
    onzoom,
  }: {
    /** Null for the area of the tasks in no group. */
    group: Group | null
    rect: Rect
    stats?: GroupStats
    lod: Lod
    /** The part of the rectangle's top edge no other group covers; the name and badges start there. */
    labelArea?: Rect
    /** How wide the label may be when it sits on top of the edge; Infinity for no limit. */
    aboveWidth?: number
    /** Tasks of this group that have no card on the map. */
    hidden?: number
    /** Whether a drag would drop on this group. */
    target?: boolean
    /** The part of the rectangle the overview's label is centred in. */
    boxArea?: Rect
    /** The overview's label was pressed with the keyboard; the mouse goes through it to the map. */
    onzoom?: () => void
  } = $props()

  const colors = $derived(group && groupCss(groupColor(group)))
  const milestone = $derived(
    group?.activeMilestoneId == null ? undefined : data.milestones.find((m) => m.id === group.activeMilestoneId),
  )
  const highlighted = $derived(group !== null && ui.highlightGroupId === group.id)
  const overview = $derived(lod === 'overview')
  const name = $derived(group?.name ?? t.manage.noGroup)
  const plus = $derived(stats?.more ? '+' : '')
  const summary = $derived(
    !stats
      ? t.views.zoomHint(name)
      : t.views.zoomSummary(name, `${stats.open}${plus}`, stats.overdue > 0 ? `${stats.overdue}${plus}` : ''),
  )
</script>

<div
  class={['area', { none: !group, highlighted, target }]}
  style:left="{rect.x}px"
  style:top="{rect.y}px"
  style:width="{rect.w}px"
  style:height="{rect.h}px"
  style:--fill={colors?.fill}
  style:--outline={colors?.outline}
  title={overview ? summary : undefined}
></div>

{#if overview}
  <!-- The box of the overview: the name and counts in the middle, in screen-sized text. -->
  <div
    class="box-place"
    style:left="{boxArea.x}px"
    style:top="{boxArea.y}px"
    style:--area={boxArea.w}
    style:--tall={boxArea.h}
    transition:fade={{ duration: FADE_MS }}
  >
    <button
      type="button"
      class={['box-label', { highlighted: highlighted || target }]}
      style:--outline={colors?.outline}
      onclick={onzoom}
    >
      <span class="name">{name}</span>
      {#if stats}
        <span>{t.views.openCount(`${stats.open}${plus}`)}</span>
        {#if stats.overdue > 0}
          <span class="overdue"><span aria-hidden="true">!</span> {t.views.lateCount(`${stats.overdue}${plus}`)}</span>
        {/if}
      {/if}
    </button>
  </div>
{:else}
  <!--
    There are cards in the rectangle, which fill it from the top left, so the label sits on top of the
    edge, as one line: a badge that does not fit goes to a second line, which is not shown. So the
    badges are in order of importance.
  -->
  <div
    class={['heading', { open: aboveWidth === Infinity, highlighted: highlighted || target }]}
    style:left="{labelArea.x}px"
    style:top="{rect.y}px"
    style:--area={aboveWidth === Infinity ? null : aboveWidth}
    style:--outline={colors?.outline}
    transition:fade={{ duration: FADE_MS }}
  >
    <span class="name">{name}</span>
    {#if hidden > 0}
      <span class="badge" title={t.views.hiddenOnMap(hidden)}>{t.views.plusMore(hidden)}</span>
    {/if}
    <!-- The no group area is counted anew only for the overview, so its counts may be old here. -->
    {#if stats && group}
      <span class="badge">{t.views.openCount(`${stats.open}${plus}`)}</span>
      {#if stats.overdue > 0}
        <span class="badge overdue"><span aria-hidden="true">!</span> {t.views.lateCount(`${stats.overdue}${plus}`)}</span>
      {/if}
      {#if stats.waiting > 0}
        <span class={['badge', { chase: stats.followUpDue > 0 }]}>
          {t.views.waiting(stats.waiting, stats.followUpDue)}
        </span>
      {/if}
      {#if stats.dueThisWeek > 0}
        <span class="badge"><span class="sr-only">{t.views.dueWord} </span>{t.views.inThisWeek(stats.dueThisWeek)}</span>
      {/if}
    {/if}
    {#if milestone}
      <span class="badge">{milestoneText(milestone, new Date())}</span>
    {/if}
  </div>
{/if}

<style>
  /*
   * No z-index, opacity or transform on .area: it must not make a stacking context, so that every
   * outline is drawn above every fill, also where two groups overlap.
   */
  .area {
    position: absolute;
    box-sizing: border-box;
    /* Rounded by the same amount on screen at every zoom. */
    border-radius: calc(10 * var(--px));
    /* Part see-through, so that both groups show where they overlap. */
    background: color-mix(in oklab, var(--fill, var(--surface)) 65%, transparent);
  }

  .area::after {
    content: '';
    position: absolute;
    inset: 0;
    z-index: 1;
    box-sizing: border-box;
    border: calc(1.5 * var(--px)) solid var(--outline, var(--muted));
    border-radius: inherit;
  }

  .none::after {
    border-style: dashed;
  }

  .area.highlighted {
    background: var(--fill);
  }

  .area.highlighted::after {
    border-width: calc(4 * var(--px));
  }

  /* A drag would drop here: dashed and tinted, so not by colour alone. */
  .area.target {
    background: color-mix(in oklab, var(--outline) 22%, var(--fill));
  }

  .area.target::after {
    border-width: calc(3 * var(--px));
    border-style: dashed;
  }

  /*
   * Scaled back, so that the text keeps its size on screen at every zoom. One line, so that it reaches
   * as little as possible over what lies above: what wraps is pushed out of sight by the row gap, so a
   * badge is shown whole or not at all.
   */
  .heading {
    position: absolute;
    z-index: 3;
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 1em 0.375rem;
    max-height: 1.35em;
    box-sizing: border-box;
    width: max-content;
    /* A little less than the room, to keep apart from the next label. */
    max-width: max(7rem, calc(var(--area) * var(--scale) * 1px - 0.25rem));
    padding: 0 0.375rem;
    overflow: hidden;
    font-size: 0.75rem;
    line-height: 1.35;
    color: var(--fg);
    background: color-mix(in srgb, var(--bg) 88%, transparent);
    border-left: 3px solid var(--outline, var(--muted));
    border-radius: 0.3rem;
    transform-origin: 0 0;
    transform: scale(var(--inv)) translateY(-100%);
    pointer-events: none;
  }

  .heading.open {
    max-width: none;
  }

  /* The label's room, at the size it has on screen. */
  .box-place {
    position: absolute;
    z-index: 3;
    display: flex;
    align-items: center;
    justify-content: center;
    width: calc(var(--area) * var(--scale) * 1px);
    height: calc(var(--tall) * var(--scale) * 1px);
    transform-origin: 0 0;
    transform: scale(var(--inv));
    pointer-events: none;
  }

  /*
   * The name on a line of its own, the counts side by side under it. It takes no pointer, so that a
   * drag from it moves the map and a drop lands on the group.
   */
  .box-label {
    display: flex;
    flex-wrap: wrap;
    align-content: flex-start;
    justify-content: center;
    gap: 0 0.375rem;
    max-width: calc(100% - 4px);
    max-height: 100%;
    overflow: hidden;
    padding: 0.125rem 0.375rem;
    font-size: 0.8125rem;
    line-height: 1.35;
    text-align: center;
    color: var(--fg);
    background: color-mix(in srgb, var(--bg) 88%, transparent);
    border: 0;
    border-radius: 0.4rem;
    pointer-events: none;
  }

  .box-label .name {
    flex: 0 0 100%;
    min-width: 0;
  }

  .heading.highlighted,
  .box-label.highlighted {
    outline: 2px solid var(--outline);
  }

  /* Never squeezed by the badges: it is cut short only when it alone is wider than the label. */
  .name {
    flex: none;
    max-width: 100%;
    overflow: hidden;
    font-weight: 700;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .badge {
    flex: none;
    white-space: nowrap;
  }

  /* Pulses inside its own box, as the label would cut off anything around it. */
  .overdue {
    padding: 0 0.25rem;
    white-space: nowrap;
    color: var(--overdue);
    font-weight: 700;
    border-radius: 0.5rem;
    box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--overdue) 35%, transparent);
    animation: overdue-pulse 2s ease-in-out infinite;
  }

  @keyframes overdue-pulse {
    50% {
      background: color-mix(in srgb, var(--overdue) 20%, transparent);
      box-shadow: inset 0 0 0 2px var(--overdue);
    }
  }

  /* A ring that stays still. */
  @media (prefers-reduced-motion: reduce) {
    .overdue {
      box-shadow: inset 0 0 0 1.5px var(--overdue);
      animation: none;
    }
  }

  .chase {
    padding: 0 0.25rem;
    color: var(--bg);
    background: var(--fg);
    border-radius: 0.25rem;
    font-weight: 700;
  }
</style>
