<script lang="ts">
  import { t } from '../i18n'
  import { SEARCH_DEBOUNCE_MS } from '../lib/filter'
  import { matching, suggestKey } from '../lib/suggest'

  // A username field that lists who matches what is typed. Picking one fills the field; its form adds them.

  let {
    value = $bindable(),
    names,
    searched,
    onsearch,
  }: {
    value: string
    /** Who was found for `searched`. */
    names: string[]
    /** The text the names are the answer to; '' before the first answer. */
    searched: string
    onsearch: (text: string) => void
  } = $props()

  const id = $props.id()
  let active = $state(0)
  /** Closed by Escape, Tab, picking or a click elsewhere, until you type or come back. */
  let dismissed = $state(false)
  let root: HTMLElement

  const shown = $derived(matching(names, value))
  const nobody = $derived(shown.length === 0 && value.trim().length >= 2 && searched === value.trim())
  const open = $derived(!dismissed && (shown.length > 0 || nobody))
  const highlighted = $derived(Math.min(active, shown.length - 1))

  $effect(() => {
    const text = value
    const timer = setTimeout(() => onsearch(text), SEARCH_DEBOUNCE_MS)
    return () => clearTimeout(timer)
  })

  function pick(name: string) {
    value = name
    dismissed = true
  }

  function onkeydown(event: KeyboardEvent) {
    if (event.isComposing) return
    if (event.key === 'Tab') return void (dismissed = true)
    const step = suggestKey(event.key, highlighted, open ? shown : [], value)
    // A closed list leaves Escape to the window.
    if (!step || ('dismiss' in step && !open)) return
    event.preventDefault()
    if ('move' in step) active = step.move
    else if ('pick' in step) pick(step.pick)
    else {
      event.stopPropagation()
      dismissed = true
    }
  }
</script>

<!-- After the click, not on blur: closing moves what is below, which would take a button from under the pointer. -->
<svelte:window onclick={(event) => !root.contains(event.target as Node) && (dismissed = true)} />

<div class="people-field" bind:this={root}>
  <input
    type="text"
    role="combobox"
    aria-autocomplete="list"
    aria-expanded={open}
    aria-controls={id}
    aria-activedescendant={open && shown.length > 0 ? `${id}-${highlighted}` : undefined}
    aria-label={t.manage.personName}
    autocomplete="off"
    autocapitalize="off"
    spellcheck="false"
    maxlength="30"
    placeholder={t.manage.findByName}
    bind:value
    oninput={() => ((dismissed = false), (active = 0))}
    onfocus={() => (dismissed = false)}
    {onkeydown}
  />
  {#if open && shown.length > 0}
    <ul {id} role="listbox" aria-label={t.manage.peopleFound}>
      {#each shown as name, index (name)}
        <!-- The keyboard works from the field, which keeps the focus. -->
        <!-- svelte-ignore a11y_click_events_have_key_events -->
        <li
          id="{id}-{index}"
          role="option"
          aria-selected={index === highlighted}
          onpointerdown={(event) => event.preventDefault()}
          onpointerenter={() => (active = index)}
          onclick={() => pick(name)}
        >{name}</li>
      {/each}
    </ul>
  {:else if open}
    <p class="nobody" {id} role="status">{t.manage.nobodyMatches(value.trim())}</p>
  {/if}
</div>

<style>
  .people-field {
    display: grid;
    gap: 0.25rem;
  }

  input {
    box-sizing: border-box;
    width: 100%;
    min-width: 0;
    height: 2rem;
    padding: 0 0.75rem;
    background: transparent;
    border: 1px solid var(--border);
    border-radius: 999px;
    font-size: 0.8125rem;
  }

  /* The same ring as the pills beside it shows where the typing goes. */
  input:focus-visible,
  input[aria-expanded='true'] {
    outline: none;
    box-shadow: 0 0 0 2px var(--accent);
  }

  /* In the flow, so the window's scroll box never cuts it off. */
  ul {
    display: grid;
    gap: 0.125rem;
    margin: 0;
    padding: 0.25rem;
    list-style: none;
    background: var(--bg);
    border: 1px solid var(--border);
    border-radius: 0.6rem;
  }

  li {
    padding: 0.3rem 0.5rem;
    border-radius: 0.4rem;
    cursor: pointer;
    overflow-wrap: anywhere;
  }

  li[aria-selected='true'] {
    background: var(--surface);
  }

  .nobody {
    margin: 0;
    padding: 0 0.25rem;
    color: var(--muted);
  }
</style>
