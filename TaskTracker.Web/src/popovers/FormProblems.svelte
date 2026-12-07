<script lang="ts">
  let { problems }: { problems: string[] } = $props()
</script>

{#if problems.length > 0}
  <ul class="error problems" role="alert">
    {#each problems as problem (problem)}
      <li>{problem}</li>
    {/each}
  </ul>
{/if}
