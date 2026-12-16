<script lang="ts">
  import { t } from '../../i18n'
  import { formatDate } from '../../i18n/format'
  import type { Milestone } from '../../api/types'
  import { daysBetween } from '../../lib/week'
  import { DATED_END, timeline } from '../../lib/milestones'

  let { milestones, now, onpick }: { milestones: Milestone[]; now: Date; onpick: (id: number) => void } = $props()

  const line = $derived(timeline(milestones, now))
  const byId = $derived(new Map(milestones.map((m) => [m.id, m])))
  const hasUndated = $derived(line.items.some((i) => i.undated))

  /** A Monday every week from the start, labelled "Mon 7". */
  const ticks = $derived.by(() => {
    const span = daysBetween(line.start, line.end)
    const [y, m, d] = line.start.split('-').map(Number)
    const out: { x: number; label: string }[] = []
    for (let day = 0; day <= span; day += 7) {
      const date = new Date(y, m - 1, d + day)
      out.push({ x: (day / span) * DATED_END, label: formatDate(date, { weekday: 'short', day: 'numeric' }) })
    }
    return out
  })

  const pct = (x: number) => `${x * 100}%`
</script>

<div class="timeline" aria-hidden="true">
  {#each ticks as tick (tick.x)}
    <span class="tick" style:left={pct(tick.x)}>{tick.label}</span>
  {/each}
  {#if hasUndated}<span class="tick" style:left={pct(0.94)}>{t.views.noDateTick}</span>{/if}
  <span class="line" style:width={pct(DATED_END)}></span>
  {#if hasUndated}<span class="gap" style:left={pct(DATED_END + 0.02)}></span>{/if}
  {#each line.items as item (item.id)}
    {#if item.forecastX !== null}
      <span class="slip" style:left={pct(item.x)} style:width={pct(item.forecastX - item.x)}></span>
      <span class="ghost" style:left={pct(item.forecastX)} title={t.views.landsHere}></span>
    {/if}
  {/each}
  <span class="today" style:left={pct(line.todayX)}><span>{t.views.todayMark}</span></span>
  {#each line.items as item (item.id)}
    {@const m = byId.get(item.id)}
    <button
      type="button"
      class="mark"
      class:undated={item.undated}
      style:left={pct(item.x)}
      style:--fill="{item.percent}%"
      tabindex="-1"
      title="{m?.name} · {item.percent}%"
      onclick={() => onpick(item.id)}
    >
      <span class="diamond"></span>
      <span class="label">{m?.name}</span>
    </button>
  {/each}
</div>

<style>
  .timeline {
    --track: color-mix(in oklch, var(--fg) 14%, transparent);
    container-type: inline-size;
    position: relative;
    height: 3.75rem;
    margin: 0 0.75rem 0.75rem;
  }

  .tick {
    position: absolute;
    top: 0;
    transform: translateX(-50%);
    color: var(--muted);
    font-size: 0.6875rem;
    white-space: nowrap;
  }

  .line,
  .gap {
    position: absolute;
    top: 1.6rem;
    left: 0;
    height: 2px;
    background: var(--track);
  }

  .gap {
    width: 8%;
    height: 0;
    background: none;
    border-top: 2px dotted var(--track);
  }

  .slip {
    position: absolute;
    top: calc(1.6rem - 1px);
    height: 0;
    border-top: 2px dashed var(--overdue);
  }

  .ghost {
    position: absolute;
    top: calc(1.6rem - 0.4rem);
    width: 0.8rem;
    height: 0.8rem;
    margin-left: -0.4rem;
    background: var(--bg);
    border: 2px dashed var(--overdue);
    border-radius: 3px;
    box-sizing: border-box;
    rotate: 45deg;
  }

  .today {
    position: absolute;
    top: 0.95rem;
    height: 1.4rem;
    width: 2px;
    margin-left: -1px;
    background: var(--accent);
  }

  .today span {
    position: absolute;
    top: 1.45rem;
    left: 50%;
    transform: translateX(-50%);
    color: var(--accent);
    font-size: 0.6875rem;
    font-weight: 600;
  }

  .mark {
    position: absolute;
    top: calc(1.6rem - 0.55rem);
    display: grid;
    justify-items: center;
    gap: 0.3rem;
    width: 0;
    padding: 0;
    background: none;
    border: 0;
    cursor: pointer;
  }

  .diamond {
    width: 1.1rem;
    height: 1.1rem;
    rotate: 45deg;
    background: linear-gradient(to top right, var(--status-Done) var(--fill), var(--bg) var(--fill));
    border: 2px solid var(--fg);
    border-radius: 3px;
    box-sizing: border-box;
  }

  .undated .diamond {
    border-style: dashed;
  }

  .mark:hover .diamond {
    border-color: var(--accent);
  }

  .label {
    max-width: 5.5rem;
    overflow: hidden;
    color: var(--muted);
    font-size: 0.6875rem;
    font-weight: 500;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  /* Too narrow for names: the diamonds say enough, and name themselves on hover or press. */
  @container (max-width: 25rem) {
    .label,
    .today span {
      display: none;
    }
  }
</style>
