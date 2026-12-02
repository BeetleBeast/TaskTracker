<script lang="ts">
  import { SWATCHES, closestGroup } from '../lib/colors'
  import { groupOptions } from '../lib/groups'
  import { data } from '../state/data.svelte'
  import { drafts, submission } from '../state/popover.svelte'
  import { submitGroup } from '../state/submit.svelte'
  import FormProblems from './FormProblems.svelte'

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
  const lookalike = $derived(closestGroup(drafts.group.color, data.groups))

  function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    submitGroup()
  }
</script>

<form {onsubmit}>
  <label>
    Name
    <input type="text" autocomplete="off" aria-required="true" bind:value={drafts.group.name} />
  </label>
  <fieldset>
    <legend>Colour</legend>
    <div class="swatches">
      <label class="automatic">
        <input type="radio" name="swatch" value="" bind:group={drafts.group.color} />
        Automatic
      </label>
      {#each SWATCHES as hex (hex)}
        <label class="swatch" style:background={hex} title={swatchNames[hex]}>
          <input type="radio" class="sr-only" name="swatch" value={hex} bind:group={drafts.group.color} />
          <span class="sr-only">{swatchNames[hex] ?? hex}</span>
        </label>
      {/each}
    </div>
    <label class={['custom', { chosen: custom }]}>
      Custom
      <input
        type="color"
        value={drafts.group.color || '#808080'}
        oninput={(event) => (drafts.group.color = event.currentTarget.value)}
      />
    </label>
  </fieldset>
  <!-- Always in the page, so screen readers announce the warning when it appears. -->
  <p class="lookalike" role="status">
    {#if lookalike}This colour looks a lot like {lookalike.name}{/if}
  </p>
  <label>
    Parent group
    <select bind:value={drafts.group.parentId}>
      <option value={null}>None</option>
      {#each groupOptions(data.groups) as { id, label } (id)}
        <option value={id}>{label}</option>
      {/each}
    </select>
  </label>
  <FormProblems problems={submission.group.problems} />
  <button type="submit" disabled={submission.group.busy}>Add group</button>
</form>

<style>
  .swatches {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.6rem;
    margin-bottom: 0.6rem;
  }

  .automatic {
    display: flex;
    flex-basis: 100%;
    align-items: center;
    gap: 0.35rem;
  }

  .swatch {
    position: relative;
    width: 1.75rem;
    height: 1.75rem;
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
    width: 3rem;
    height: 2rem;
    padding: 0.125rem;
  }

  .custom.chosen input {
    outline: 2px solid var(--accent);
  }

  .lookalike {
    margin: 0;
  }
</style>
