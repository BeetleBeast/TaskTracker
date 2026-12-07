<script lang="ts">
  import type { Group } from '../api/types'
  import { groupColor, markBackground, monogram, textOn } from '../lib/colors'

  let { groups, size = 16 }: { groups: Group[]; size?: number } = $props()

  const colors = $derived(groups.map(groupColor))
  const names = $derived(groups.map((g) => g.name).join(', '))
</script>

{#if groups.length > 0}
  <span class="mark" role="img" aria-label={names} title={names} style:--size="{size}px">
    <span class="disc" style:background={markBackground(colors)}>
      <!-- A blend has no single readable text colour, so only a single group gets a monogram. -->
      {#if groups.length === 1}
        <span style:color={textOn(colors[0])}>{monogram(groups[0].name)}</span>
      {/if}
    </span>
    {#if groups.length > 3}
      <span class="more">+{groups.length - 3}</span>
    {/if}
  </span>
{/if}

<style>
  .mark {
    display: inline-flex;
    flex: none;
    align-items: center;
    gap: 2px;
    line-height: 1;
  }

  .disc {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    width: var(--size);
    height: var(--size);
    border-radius: 50%;
    /* Keeps the edge of a very light or very dark colour visible on the page. */
    box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--fg) 30%, transparent);
    font-size: calc(var(--size) * 0.5);
    font-weight: 700;
  }

  .more {
    font-size: calc(var(--size) * 0.625);
    font-weight: 600;
    color: var(--fg);
  }
</style>
