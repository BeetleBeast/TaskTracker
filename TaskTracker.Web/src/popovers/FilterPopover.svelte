<script lang="ts">
  import { milestoneOptions } from '../lib/groups'
  import { ALL_STATUSES, STATUS_LABELS } from '../lib/status'
  import { data } from '../state/data.svelte'
  import { filter, resetFilter } from '../state/filter.svelte'
  import GroupChecks from './GroupChecks.svelte'
</script>

<div class="fields">
  <fieldset>
    <legend>Status</legend>
    <div class="checks">
      {#each ALL_STATUSES as status (status)}
        <label><input type="checkbox" value={status} bind:group={filter.statuses} /> {STATUS_LABELS[status]}</label>
      {/each}
    </div>
  </fieldset>
  <GroupChecks bind:selected={filter.groupIds} />
  <label>
    Milestone
    <select bind:value={filter.milestoneId}>
      <option value={null}>Any</option>
      {#each milestoneOptions(data.milestones, data.groups) as { id, label } (id)}
        <option value={id}>{label}</option>
      {/each}
    </select>
  </label>
  <!-- An emptied date input gives '', which the filter holds as null. -->
  <label>
    Due from
    <input type="date" bind:value={() => filter.dueFrom ?? '', (value) => (filter.dueFrom = value || null)} />
  </label>
  <label>
    Due to
    <input type="date" bind:value={() => filter.dueTo ?? '', (value) => (filter.dueTo = value || null)} />
  </label>
  <button type="button" onclick={resetFilter}>Reset</button>
</div>
