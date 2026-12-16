<script lang="ts">
  import type { Task } from '../api/types'
  import GroupMark from '../components/GroupMark.svelte'
  import StatusGlyph from '../components/StatusGlyph.svelte'
  import { t } from '../i18n'
  import { data } from '../state/data.svelte'

  // One task on the Week or Progress screen: tap it to open it; tap its bar to change its progress.
  let {
    task,
    pending = null,
    overdue = false,
    note = '',
    onopen,
    onprogress,
  }: {
    task: Task
    /** Set for a task still in the outbox: 'waiting' (not sent yet) or 'needs-look'. */
    pending?: 'waiting' | 'needs-look' | null
    overdue?: boolean
    /** A line under the title, such as "due Tue". */
    note?: string
    onopen: (opener: HTMLElement) => void
    onprogress?: (opener: HTMLElement) => void
  } = $props()

  const groups = $derived(data.groups.filter((g) => task.groupIds?.includes(g.id)))
  const target = $derived(task.progressTarget ?? null)
  const percent = $derived(target ? Math.min(100, ((task.progress ?? 0) / target) * 100) : 0)
  const amount = $derived(target ? t.phone.amount(task.progress ?? 0, target, task.progressUnit ?? '') : '')
</script>

<li class="row" class:overdue class:pending={pending !== null}>
  <button type="button" class="open" onclick={(e) => onopen(e.currentTarget)}>
    <span class="glyph"><StatusGlyph status={task.status} size={18} /></span>
    <span class="text">
      <span class="title">{task.title}</span>
      <span class="meta">
        {#if groups.length > 0}<GroupMark {groups} size={14} />{/if}
        {#if note}<span>{note}</span>{/if}
        {#if amount}<span>{amount}</span>{/if}
        {#if pending === 'waiting'}<span class="badge">{t.phone.notSentBadge}</span>{/if}
        {#if pending === 'needs-look'}<span class="badge problem">{t.phone.needsLook}</span>{/if}
      </span>
    </span>
  </button>
  {#if target && pending === null}
    <button
      type="button"
      class="bar"
      aria-label={t.phone.changeProgress(task.title, amount)}
      onclick={(e) => (onprogress ?? onopen)(e.currentTarget)}
    >
      <span class="track"><span class="fill" style:width="{percent}%"></span></span>
    </button>
  {/if}
</li>

<style>
  .row {
    list-style: none;
    margin: 0 0 0.375rem;
    border-radius: 0.75rem;
    background: var(--surface);
  }

  .row.overdue {
    box-shadow: inset 3px 0 0 var(--overdue);
  }

  .row.pending {
    background: transparent;
    outline: 1.5px dashed var(--accent);
    outline-offset: -1.5px;
  }

  button {
    font: inherit;
    color: inherit;
    background: none;
    border: 0;
    width: 100%;
    text-align: left;
    cursor: pointer;
  }

  .open {
    display: flex;
    gap: 0.625rem;
    align-items: flex-start;
    min-height: 3rem;
    padding: 0.5625rem 0.625rem;
    box-sizing: border-box;
  }

  .glyph {
    flex: none;
    margin-top: 0.125rem;
    color: var(--muted);
  }

  .text {
    display: grid;
    min-width: 0;
  }

  .title {
    overflow-wrap: anywhere;
  }

  .meta {
    display: flex;
    flex-wrap: wrap;
    gap: 0.375rem;
    align-items: center;
    font-size: 0.75rem;
    color: var(--muted);
  }

  .badge {
    color: var(--accent);
    font-weight: 600;
  }

  .badge.problem {
    color: var(--error);
  }

  /* The bar is its own target: 48px tall, the track thin inside it. */
  .bar {
    display: block;
    min-height: 1.75rem;
    padding: 0 0.625rem 0.625rem 2.375rem;
    box-sizing: border-box;
  }

  .track {
    display: block;
    height: 0.3125rem;
    border-radius: 3px;
    background: var(--border);
    overflow: hidden;
  }

  .fill {
    display: block;
    height: 100%;
    border-radius: 3px;
    background: var(--accent);
  }
</style>
