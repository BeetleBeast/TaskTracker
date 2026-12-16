<script lang="ts">
  import { t } from '../../i18n'
  import { formatDateTime } from '../../i18n/format'
  import type { NoteKind } from '../../api/tasks'
  import { addTaskNote, extras } from '../../state/task-extras.svelte'

  let { taskId }: { taskId: number } = $props()

  const KINDS: NoteKind[] = ['Feedback', 'Decision', 'Log']
  let body = $state('')
  let kind = $state<NoteKind | null>(null)

  const notes = $derived(extras.of === taskId ? [...extras.notes].reverse() : [])
  const when = (value: string) =>
    formatDateTime(new Date(value), { weekday: 'short', day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' })

  async function add() {
    if (await addTaskNote(taskId, body, kind)) {
      body = ''
      kind = null
    }
  }

  // Ctrl+Enter adds; Enter alone is a new line.
  function onkeydown(event: KeyboardEvent) {
    if (event.key !== 'Enter' || !(event.ctrlKey || event.metaKey) || event.isComposing) return
    event.preventDefault()
    void add()
  }
</script>

<div class="add">
  <textarea rows="2" maxlength="4000" placeholder={t.form.addNotePlaceholder} aria-label={t.form.newNote} bind:value={body} {onkeydown}></textarea>
  <div class="row">
    <select aria-label={t.form.kindOfNote} bind:value={kind}>
      <option value={null}>{t.form.note}</option>
      {#each KINDS as k (k)}<option value={k}>{t.form.noteKinds[k]}</option>{/each}
    </select>
    <span class="hint">{t.form.notesStay}</span>
    <button type="button" disabled={extras.busy || !body.trim()} onclick={add}>{t.form.addNote}</button>
  </div>
</div>
{#if notes.length === 0}
  <p class="empty">{t.form.noNotes}</p>
{:else}
  <ul>
    {#each notes as note (note.id)}
      <li>
        <p>{note.body}{#if note.kind}<span class="kind">{t.form.noteKinds[note.kind]}</span>{/if}</p>
        <small>{when(note.createdAt)}</small>
      </li>
    {/each}
  </ul>
{/if}

<style>
  .add {
    display: grid;
    gap: 0.375rem;
  }

  .row {
    display: flex;
    align-items: center;
    gap: 0.5rem;
  }

  .hint {
    flex: 1;
    color: var(--muted);
    font-size: 0.75rem;
  }

  ul {
    display: grid;
    gap: 0.5rem;
    margin: 0.5rem 0 0;
    padding: 0;
    list-style: none;
  }

  li {
    padding-left: 0.625rem;
    border-left: 2px solid var(--border);
  }

  p {
    margin: 0;
    white-space: pre-wrap;
    overflow-wrap: anywhere;
  }

  small,
  .empty {
    color: var(--muted);
  }

  .empty {
    margin: 0.5rem 0 0;
  }

  .kind {
    margin-left: 0.375rem;
    padding: 0 0.4rem;
    font-size: 0.6875rem;
    background: var(--bg);
    border: 1px solid var(--border);
    border-radius: 999px;
  }
</style>
