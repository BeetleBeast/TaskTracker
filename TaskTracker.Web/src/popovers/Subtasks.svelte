<script lang="ts">
  import { t } from '../i18n'
  import type { Task } from '../api/types'
  import StatusGlyph from '../components/StatusGlyph.svelte'
  import { progressLabel, tally } from '../lib/subtasks'
  import { statusNotice } from '../state/status-changes.svelte'
  import { addSubtask, newTitles, setSubtaskDone, subtasks } from '../state/subtasks.svelte'

  let { task, onshow }: { task: Task; onshow: (id: number) => void } = $props()

  /** A Done task takes no open work: its list can only be read. */
  const locked = $derived(task.status === 'Done')
  const ours = $derived(subtasks.of === task.id)
  const items = $derived(ours ? subtasks.items : [])
  const count = $derived(tally(items))
  const label = $derived(progressLabel(count.done, count.total))

  // The box sits in the task's own form, where Enter would save and close the task.
  function onkeydown(event: KeyboardEvent) {
    if (event.key !== 'Enter' || event.isComposing) return
    event.preventDefault()
    void addSubtask(task.id)
  }

  // The box is left as it was: it only ever shows what the server holds.
  function tick(event: MouseEvent, sub: Task) {
    event.preventDefault()
    if (!statusNotice.busy) void setSubtaskDone(sub, sub.status !== 'Done')
  }
</script>

{#if ours && (items.length > 0 || !locked || subtasks.loadFailed)}
  <section aria-label={t.form.subtasks}>
    <h3>{label ? t.form.subtasksProgress(label) : t.form.subtasks}</h3>
    {#if count.total > 0}
      <div class="bar" aria-hidden="true"><span style:width="{(100 * count.done) / count.total}%"></span></div>
    {/if}
    {#if subtasks.loadFailed}
      <p class="error" role="alert">{t.form.subtasksFailed}</p>
    {/if}
    {#if items.length > 0}
      <ul>
        {#each items as sub (sub.id)}
          <li class:done={sub.status === 'Done'}>
            {#if sub.status === 'Cancelled'}
              <span class="mark"><span class="dropped" role="img" aria-label={t.tasks.statuses.Cancelled} title={t.tasks.statuses.Cancelled}></span></span>
              <button type="button" class="title" onclick={() => onshow(sub.id)}><s>{sub.title}</s></button>
            {:else}
              <input
                type="checkbox"
                class="mark tick"
                aria-label={t.form.subtaskDone(sub.title)}
                checked={sub.status === 'Done'}
                disabled={locked}
                onclick={(event) => tick(event, sub)}
              />
              <button type="button" class="title" onclick={() => onshow(sub.id)}>{sub.title}</button>
              {#if sub.status !== 'ToDo' && sub.status !== 'Done'}
                <span class="status"><StatusGlyph status={sub.status} size={14} /></span>
              {/if}
            {/if}
          </li>
        {/each}
      </ul>
    {/if}
    {#if subtasks.total > items.length}
      <p>{t.form.showingFirst(items.length)}</p>
    {/if}
    {#if !locked}
      <div class="add">
        <input
          type="text"
          autocomplete="off"
          maxlength="200"
          aria-label={t.form.newSubtask}
          placeholder={t.form.addSubtask}
          bind:value={() => newTitles[task.id] ?? '', (value) => (newTitles[task.id] = value)}
          {onkeydown}
        />
        <button type="button" disabled={subtasks.adding} onclick={() => addSubtask(task.id)}>{t.form.add}</button>
      </div>
      {#if subtasks.addProblem}
        <p class="error" role="alert">{subtasks.addProblem}</p>
      {/if}
    {/if}
  </section>
{/if}

<style>
  section {
    display: grid;
    gap: 0.375rem;
  }

  h3 {
    margin: 0;
    font-size: 0.875rem;
  }

  p {
    margin: 0;
  }

  ul {
    display: grid;
    gap: 0.125rem;
    margin: 0;
    padding: 0;
    list-style: none;
  }

  li {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    min-width: 0;
    padding: 0.125rem 0.375rem;
    border-radius: 0.375rem;
  }

  li:hover {
    background: var(--surface);
  }

  .done .title {
    color: var(--muted);
  }

  /* Done so far, in the Done status colour. */
  .bar {
    height: 4px;
    overflow: hidden;
    background: var(--border);
    border-radius: 999px;
  }

  .bar span {
    display: block;
    height: 100%;
    background: var(--status-Done);
    border-radius: inherit;
    transition: width 0.2s;
  }

  .mark {
    flex: none;
    display: flex;
    justify-content: center;
    width: 1.125rem;
    margin: 0;
  }

  /* A subtask's tick is round and turns the Done colour, unlike a setting's box. */
  .tick {
    height: 1.125rem;
    border-radius: 50%;
  }

  .tick:checked {
    background: var(--status-Done);
    border-color: var(--status-Done);
  }

  .tick:hover:not(:disabled) {
    border-color: var(--status-Done);
  }

  /* A faint tick on hover shows what a click does. */
  .tick:hover:not(:checked, :disabled)::before {
    background: var(--status-Done);
    transform: scale(1);
    opacity: 0.4;
  }

  .dropped {
    box-sizing: border-box;
    width: 1.125rem;
    height: 1.125rem;
    border: 1.5px dashed var(--status-Cancelled);
    border-radius: 50%;
  }

  /* Reads as the subtask's name, and opens it. */
  .title {
    flex: 1;
    min-width: 0;
    padding: 0.125rem 0.25rem;
    text-align: left;
    overflow-wrap: anywhere;
    background: transparent;
    border: 0;
  }

  .title:hover {
    text-decoration: underline;
  }

  .status {
    display: flex;
  }

  .add {
    display: flex;
    gap: 0.5rem;
  }

  .add input {
    flex: 1;
    min-width: 0;
  }
</style>
