<script lang="ts">
  import { t } from '../../i18n'
  import type { Link } from '../../api/tasks'
  import type { Task } from '../../api/types'
  import { extras, saveLinks } from '../../state/task-extras.svelte'

  // Each change saves at once; links stay changeable on a Done task.

  let { task }: { task: Task } = $props()

  const MAX = 20
  let url = $state('')
  let label = $state('')
  /** The link being edited, by its place in the list. */
  let editing = $state<number | null>(null)
  let problem = $state('')

  const links = $derived(task.links ?? [])

  function check(text: string): string {
    try {
      const parsed = new URL(text.trim())
      return parsed.protocol === 'http:' || parsed.protocol === 'https:' ? '' : t.form.linkScheme
    } catch {
      return t.form.linkFull
    }
  }

  const clean = (link: Link): Link => ({ url: (link.url ?? "").trim(), ...(link.label?.trim() && { label: link.label.trim() }) })

  async function save(next: Link[]) {
    problem = ''
    return saveLinks(next.map(clean))
  }

  async function add() {
    problem = check(url)
    if (problem) return
    if (await save([...links, { url, label }])) {
      url = ''
      label = ''
    }
  }

  async function update(i: number, link: Link) {
    problem = check(link.url ?? "")
    if (problem) return
    if (await save(links.map((l, j) => (j === i ? link : l)))) editing = null
  }

  // Enter adds the link; it must not save the task.
  function enter(event: KeyboardEvent, then: () => void) {
    if (event.key !== 'Enter' || event.isComposing) return
    event.preventDefault()
    then()
  }

  let draft = $state<Link>({ url: '', label: '' })
  function edit(i: number) {
    draft = { url: links[i].url ?? "", label: links[i].label ?? '' }
    editing = i
  }
</script>

{#if links.length === 0}
  <p class="empty">{t.form.noLinks}</p>
{:else}
  <ul>
    {#each links as link, i (`${link.url}${i}`)}
      <li>
        {#if editing === i}
          <input type="url" aria-label={t.form.address} bind:value={draft.url} onkeydown={(e) => enter(e, () => update(i, draft))} />
          <input type="text" aria-label={t.form.label} placeholder={t.form.label} bind:value={draft.label} onkeydown={(e) => enter(e, () => update(i, draft))} />
          <button type="button" disabled={extras.busy} onclick={() => update(i, draft)}>{t.common.save}</button>
          <button type="button" class="link" onclick={() => (editing = null)}>{t.common.cancel}</button>
        {:else}
          <a href={link.url} target="_blank" rel="noopener noreferrer">{link.label || link.url}</a>
          <button type="button" class="link" disabled={extras.busy} onclick={() => edit(i)}>{t.form.edit}</button>
          <button type="button" class="link" aria-label={t.form.removeNamed(link.label || link.url || '')} disabled={extras.busy} onclick={() => save(links.filter((_, j) => j !== i))}>{t.form.remove}</button>
        {/if}
      </li>
    {/each}
  </ul>
{/if}
{#if links.length < MAX}
  <div class="add">
    <input type="url" placeholder="https://…" aria-label={t.form.newAddress} bind:value={url} onkeydown={(e) => enter(e, add)} />
    <input type="text" placeholder={t.form.labelOptional} aria-label={t.form.newLabel} maxlength="200" bind:value={label} onkeydown={(e) => enter(e, add)} />
    <button type="button" disabled={extras.busy || !url.trim()} onclick={add}>{t.form.addLink}</button>
  </div>
{/if}
{#if problem || extras.problem}
  <p class="error" role="alert">{problem || extras.problem}</p>
{/if}

<style>
  ul {
    display: grid;
    gap: 0.25rem;
    margin: 0 0 0.5rem;
    padding: 0;
    list-style: none;
  }

  li,
  .add {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    min-width: 0;
  }

  a {
    flex: 1;
    min-width: 0;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
    color: var(--fg);
  }

  input {
    flex: 1;
    min-width: 0;
  }

  .empty {
    margin: 0 0 0.5rem;
    color: var(--muted);
  }

  .error {
    margin: 0.375rem 0 0;
  }
</style>
