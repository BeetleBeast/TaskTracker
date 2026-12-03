<script lang="ts">
  import type { Group } from '../../api/types'
  import { groupColor } from '../../lib/colors'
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
  } = $props()

  const colors = $derived(group && groupCss(groupColor(group)))
  const milestone = $derived(
    group?.activeMilestoneId == null ? undefined : data.milestones.find((m) => m.id === group.activeMilestoneId),
  )
  const highlighted = $derived(group !== null && ui.highlightGroupId === group.id)
  const above = $derived(lod !== 'dot')
  // Inside the rectangle the label keeps to its own area.
  const room = $derived(above ? aboveWidth : labelArea.w)
</script>

<div
  class={['area', { none: !group, highlighted, target }]}
  style:left="{rect.x}px"
  style:top="{rect.y}px"
  style:width="{rect.w}px"
  style:height="{rect.h}px"
  style:--fill={colors?.fill}
  style:--outline={colors?.outline}
></div>

<!--
  Zoomed far out the label lies inside the rectangle. Closer in there are cards there, which fill it from
  the top left, so the label sits on top of the edge instead, as one line: a badge that does not fit
  goes to a second line, which is not shown. So the badges are in order of importance.
-->
<div
  class={['heading', { above, open: room === Infinity, highlighted: highlighted || target }]}
  style:left="{labelArea.x}px"
  style:top="{rect.y}px"
  style:--area={room === Infinity ? null : room}
  style:--outline={colors?.outline}
>
  <span class="name">{group?.name ?? 'No group'}</span>
  {#if hidden > 0}
    <span class="badge" title="{hidden} more tasks are not shown on the map">+{hidden} more</span>
  {/if}
  {#if stats}
    <span class="badge">{stats.open} open</span>
    {#if stats.overdue > 0}
      <span class="badge overdue"><span aria-hidden="true">!</span> {stats.overdue} overdue</span>
    {/if}
    {#if stats.waiting > 0}
      <span class={['badge', { chase: stats.followUpDue > 0 }]}>
        {stats.waiting} waiting{stats.followUpDue > 0 ? `, ${stats.followUpDue} to chase` : ''}
      </span>
    {/if}
    {#if stats.dueThisWeek > 0}
      <span class="badge"><span class="sr-only">due </span>{stats.dueThisWeek} this week</span>
    {/if}
  {/if}
  {#if milestone}
    <span class="badge">{milestoneText(milestone, new Date())}</span>
  {/if}
</div>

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

  /* Scaled back, so that the text keeps its size on screen at every zoom. */
  .heading {
    position: absolute;
    z-index: 3;
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0 0.375rem;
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
    transform: scale(var(--inv));
    pointer-events: none;
  }

  .heading.open {
    max-width: none;
  }

  /*
   * One line, so that it reaches as little as possible over what lies above. What wraps is pushed out
   * of sight by the row gap, so a badge is shown whole or not at all.
   */
  .heading.above {
    row-gap: 1em;
    max-height: 1.35em;
    transform: scale(var(--inv)) translateY(-100%);
  }

  .heading.highlighted {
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

  /* Inside the rectangle there are several lines, and a badge too long for one breaks. */
  .heading:not(.above) .badge {
    max-width: 100%;
    white-space: normal;
  }

  .overdue {
    color: var(--overdue);
    font-weight: 700;
  }

  .chase {
    padding: 0 0.25rem;
    color: var(--bg);
    background: var(--fg);
    border-radius: 0.25rem;
    font-weight: 700;
  }
</style>
