<script lang="ts">
  import { t } from '../i18n'
  import type { AddKind } from '../state/popover.svelte'

  // Task, group or milestone: at the top of what the phone's + opens.

  let { kind, away, onpick }: { kind: AddKind; away: boolean; onpick: (kind: AddKind) => void } = $props()

  const kinds: { kind: AddKind; label: string }[] = [
    { kind: 'task', label: t.form.addKinds.task },
    { kind: 'group', label: t.form.addKinds.group },
    { kind: 'milestone', label: t.form.addKinds.milestone },
  ]
</script>

<div class="add-switch" role="group" aria-label={t.form.whatToAdd}>
  {#each kinds as choice (choice.kind)}
    <button type="button" aria-pressed={kind === choice.kind} onclick={() => kind !== choice.kind && onpick(choice.kind)}>{choice.label}</button>
  {/each}
</div>
<!-- Only tasks are kept on the phone to send later. -->
{#if away && kind !== 'task'}
  <p class="needs" role="status">{t.form.needsConnection[kind]}</p>
{/if}

<style>
  .add-switch {
    display: flex;
    gap: 0.25rem;
    margin-bottom: 0.75rem;
    padding: 0.25rem;
    border-radius: 999px;
    background: var(--surface);
  }

  button {
    flex: 1;
    min-height: 2.25rem;
    border: 0;
    border-radius: 999px;
    background: transparent;
    color: var(--muted);
    font-size: 0.8125rem;
  }

  button[aria-pressed='true'] {
    background: var(--bg);
    color: var(--accent);
    font-weight: 600;
  }

  .needs {
    margin: 0 0 0.75rem;
    color: var(--muted);
    font-size: 0.8125rem;
  }
</style>
