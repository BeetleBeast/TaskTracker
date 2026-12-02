<script lang="ts">
  import { onMount } from 'svelte'
  import Login from './account/Login.svelte'
  import PopoverHost from './shell/PopoverHost.svelte'
  import TopBar from './shell/TopBar.svelte'
  import { bump, data, loadReference } from './state/data.svelte'
  import { checkSignedIn, session, signedIn } from './state/session.svelte'
  import { view } from './state/view.svelte'
  import Board from './views/board/Board.svelte'
  import Dashboard from './views/dashboard/Dashboard.svelte'
  import GroupMap from './views/group-map/GroupMap.svelte'

  function load() {
    // A failure is shown below, from data.loadError.
    loadReference().catch((e) => console.error('Could not load groups and milestones.', e))
  }

  function onsignedin() {
    signedIn()
    load()
    bump()
  }

  onMount(() => {
    checkSignedIn()
    load()
  })
</script>

{#if session.needsLogin}
  <Login {onsignedin} />
{:else}
  <TopBar />
  <main>
    {#if data.loadError}<p class="error" role="alert">{data.loadError}</p>{/if}
    {#if view.current === 'board'}
      <Board />
    {:else if view.current === 'groups'}
      <GroupMap />
    {:else}
      <Dashboard />
    {/if}
  </main>
  <PopoverHost />
{/if}
