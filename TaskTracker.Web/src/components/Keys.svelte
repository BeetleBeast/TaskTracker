<script lang="ts">
  import type { Combo } from '../lib/shortcuts'

  // Keys drawn as keycaps: alternatives side by side, the keys of one joined by "+".
  let { combo }: { combo: Combo } = $props()
</script>

<span class="keys">
  {#each combo as alt, i (i)}
    <span class="alt">
      {#each alt as key, j (j)}
        {#if j > 0}<span class="plus" aria-hidden="true">+</span>{/if}<kbd>{key}</kbd>
      {/each}
    </span>
  {/each}
</span>

<style>
  .keys {
    display: inline-flex;
    flex-wrap: wrap;
    align-items: baseline;
    gap: 0.3rem;
  }

  .alt {
    display: inline-flex;
    align-items: baseline;
    gap: 0.15rem;
  }

  .plus {
    font-size: 0.75em;
    opacity: 0.7;
  }
</style>
