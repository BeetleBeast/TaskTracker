<script lang="ts">
  import { SWATCHES, closestGroup } from '../lib/colors'
  import { groupOptions } from '../lib/groups'
  import { data } from '../state/data.svelte'
  import { drafts, submission } from '../state/popover.svelte'
  import { submitGroup } from '../state/submit.svelte'
  import FormProblems from './FormProblems.svelte'
  import Dropdown from './task/Dropdown.svelte'

  // Spoken names for the swatches; a hex code says nothing when read aloud.
  const swatchNames: Record<string, string> = {
    '#E69F00': 'Orange',
    '#56B4E9': 'Sky blue',
    '#009E73': 'Bluish green',
    '#F0E442': 'Yellow',
    '#0072B2': 'Blue',
    '#CC79A7': 'Pink',
    '#332288': 'Indigo',
    '#117733': 'Green',
    '#88CCEE': 'Light blue',
    '#AA4499': 'Purple',
    '#882255': 'Wine',
    '#999933': 'Olive',
  }

  const custom = $derived(drafts.group.color !== '' && !SWATCHES.includes(drafts.group.color))
  const parentName = $derived(groupOptions(data.groups).find((g) => g.id === drafts.group.parentId)?.label ?? '')
  const lookalike = $derived(closestGroup(drafts.group.color, data.groups))

  function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    submitGroup()
  }
</script>

<form {onsubmit}>
  <input class="big-input" type="text" autocomplete="off" aria-label="Group name" aria-required="true" placeholder="Group name" bind:value={drafts.group.name} />
  <fieldset>
    <legend class="sr-only">Colour</legend>
    <div class="swatches">
      <label class={['auto', { chosen: drafts.group.color === '' }]}>
        <input type="radio" class="sr-only" name="swatch" value="" bind:group={drafts.group.color} />
        Auto
      </label>
      {#each SWATCHES as hex (hex)}
        <label class="swatch" style:background={hex} title={swatchNames[hex]}>
          <input type="radio" class="sr-only" name="swatch" value={hex} bind:group={drafts.group.color} />
          <span class="sr-only">{swatchNames[hex] ?? hex}</span>
        </label>
      {/each}
      <label class={['custom', { chosen: custom }]} title="Custom colour">
        <input
          type="color"
          aria-label="Custom colour"
          value={drafts.group.color || '#808080'}
          oninput={(event) => (drafts.group.color = event.currentTarget.value)}
        />
      </label>
    </div>
  </fieldset>
  <!-- Always in the page, so screen readers announce the warning when it appears. -->
  <p class="lookalike" role="status">
    {#if lookalike}This colour looks a lot like {lookalike.name}{/if}
  </p>
  <div class="chip-row">
    <Dropdown class="chip" filled={drafts.group.parentId !== null} title="Put it inside another group">
      {#snippet label()}↳ {parentName ? `Inside: ${parentName}` : 'Top level'}{/snippet}
      {#snippet children(close)}
        <button type="button" class="option" role="menuitemradio" aria-checked={drafts.group.parentId === null} onclick={() => ((drafts.group.parentId = null), close())}>Top level</button>
        {#each groupOptions(data.groups) as { id, label } (id)}
          <button type="button" class="option" role="menuitemradio" aria-checked={drafts.group.parentId === id} onclick={() => ((drafts.group.parentId = id), close())}>{label}</button>
        {/each}
      {/snippet}
    </Dropdown>
    <span class="preview">
      {#if drafts.group.color}
        <span class="dot" style:background={drafts.group.color}></span> How it looks on cards
      {:else}
        A colour is picked for it
      {/if}
    </span>
  </div>
  <FormProblems problems={submission.group.problems} />
  <div class="form-footer">
    <span><kbd>Enter</kbd> add</span>
    <button type="submit" class="primary" disabled={submission.group.busy}>Add group</button>
  </div>
</form>

<style>
  .swatches {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.5rem;
  }

  .auto {
    display: inline-flex;
    align-items: center;
    height: 1.5rem;
    padding: 0 0.5rem;
    font-size: 0.75rem;
    border: 1px solid var(--border);
    border-radius: 999px;
    cursor: pointer;
  }

  .auto.chosen {
    color: var(--bg);
    background: var(--accent);
    border-color: var(--accent);
  }

  .auto:has(:focus-visible) {
    outline: 2px solid var(--accent);
    outline-offset: 2px;
  }

  .swatch {
    position: relative;
    width: 1.5rem;
    height: 1.5rem;
    border-radius: 50%;
    box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--fg) 30%, transparent);
    cursor: pointer;
  }

  .swatch:has(:checked) {
    box-shadow:
      0 0 0 2px var(--surface),
      0 0 0 4px var(--accent);
  }

  .swatch:has(:focus-visible) {
    outline: 2px solid var(--accent);
    outline-offset: 5px;
  }

  .custom {
    display: flex;
    align-items: center;
    gap: 0.5rem;
  }

  .custom input {
    width: 1.75rem;
    height: 1.75rem;
    padding: 0;
    border-radius: 50%;
    cursor: pointer;
  }

  .custom.chosen input {
    outline: 2px solid var(--accent);
  }

  .preview {
    display: inline-flex;
    align-items: center;
    gap: 0.375rem;
    color: var(--muted);
    font-size: 0.8125rem;
  }

  .lookalike {
    margin: 0;
    min-height: 0;
    font-size: 0.8125rem;
  }
</style>
