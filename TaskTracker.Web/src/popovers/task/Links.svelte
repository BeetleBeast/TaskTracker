<script lang="ts">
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
      return parsed.protocol === 'http:' || parsed.protocol === 'https:' ? '' : 'A link must start with http:// or https://.'
    } catch {
      return 'A link must be a full address, such as https://example.com.'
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
  <p class="empty">No links yet.</p>
{:else}
  <ul>
    {#each links as link, i (`${link.url}${i}`)}
      <li>
        {#if editing === i}
          <input type="url" aria-label="Address" bind:value={draft.url} onkeydown={(e) => enter(e, () => update(i, draft))} />
          <input type="text" aria-label="Label" placeholder="Label" bind:value={draft.label} onkeydown={(e) => enter(e, () => update(i, draft))} />
          <button type="button" disabled={extras.busy} onclick={() => update(i, draft)}>Save</button>
          <button type="button" class="link" onclick={() => (editing = null)}>Cancel</button>
        {:else}
          <a href={link.url} target="_blank" rel="noopener noreferrer">{link.label || link.url}</a>
          <button type="button" class="link" disabled={extras.busy} onclick={() => edit(i)}>Edit</button>
          <button type="button" class="link" aria-label="Remove {link.label || link.url}" disabled={extras.busy} onclick={() => save(links.filter((_, j) => j !== i))}>Remove</button>
        {/if}
      </li>
    {/each}
  </ul>
{/if}
{#if links.length < MAX}
  <div class="add">
    <input type="url" placeholder="https://…" aria-label="New link address" bind:value={url} onkeydown={(e) => enter(e, add)} />
    <input type="text" placeholder="Label (optional)" aria-label="New link label" maxlength="200" bind:value={label} onkeydown={(e) => enter(e, add)} />
    <button type="button" disabled={extras.busy || !url.trim()} onclick={add}>Add link</button>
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
