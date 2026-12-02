<script lang="ts">
  import { groupOptions } from '../lib/groups'
  import { data } from '../state/data.svelte'

  let { selected = $bindable() }: { selected: number[] } = $props()

  const options = $derived(groupOptions(data.groups))
</script>

<fieldset>
  <legend>Groups</legend>
  {#if options.length === 0}
    <span>No groups yet.</span>
  {:else}
    <div class="checks">
      {#each options as { id, label } (id)}
        <label><input type="checkbox" value={id} bind:group={selected} /> {label}</label>
      {/each}
    </div>
  {/if}
</fieldset>
