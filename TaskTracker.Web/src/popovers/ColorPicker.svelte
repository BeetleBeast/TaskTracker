<script lang="ts">
  import { SWATCHES, closestGroup } from '../lib/colors'
  import { data } from '../state/data.svelte'

  // A group's colour: automatic, one of the swatches or any other, with a warning when another group
  // already looks much the same.

  let { value = $bindable(), except }: { value: string; except?: number } = $props()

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

  const custom = $derived(value !== '' && !SWATCHES.includes(value))
  const lookalike = $derived(closestGroup(value, data.groups.filter((g) => g.id !== except)))
</script>

  <fieldset>
    <legend class="sr-only">Colour</legend>
    <div class="swatches">
      <label class={['auto', { chosen: value === '' }]}>
        <input type="radio" class="sr-only" name="swatch" value="" bind:group={value} />
        Auto
      </label>
      {#each SWATCHES as hex (hex)}
        <label class="swatch" style:background={hex} title={swatchNames[hex]}>
          <input type="radio" class="sr-only" name="swatch" value={hex} bind:group={value} />
          <span class="sr-only">{swatchNames[hex] ?? hex}</span>
        </label>
      {/each}
      <label class={['custom', { chosen: custom }]} title="Custom colour">
        <input
          type="color"
          aria-label="Custom colour"
          value={value || '#808080'}
          oninput={(event) => (value = event.currentTarget.value)}
        />
      </label>
    </div>
  </fieldset>
  <!-- Always in the page, so screen readers announce the warning when it appears. -->
  <p class="lookalike" role="status">
    {#if lookalike}This colour looks a lot like {lookalike.name}{/if}
  </p>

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

  .lookalike {
    margin: 0;
    min-height: 0;
    font-size: 0.8125rem;
  }
</style>
