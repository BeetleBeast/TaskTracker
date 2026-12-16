<script lang="ts">
  import { formatDate } from '../i18n/format'
  import { onMount } from 'svelte'
  import { t } from '../i18n'
  import { approveRequest, declineRequest, loadRequests, requests, type SignUpRequest } from '../state/requests.svelte'

  let busy = $state(false)

  onMount(() => {
    requests.problem = ''
    void loadRequests()
  })

  const asked = (request: SignUpRequest) =>
    formatDate(new Date(request.requestedAt), { day: 'numeric', month: 'short' })

  async function act(work: () => Promise<void>) {
    busy = true
    await work()
    busy = false
  }

  function decline(request: SignUpRequest) {
    if (confirm(t.account.declineConfirm(request.email))) void act(() => declineRequest(request.id))
  }
</script>

{#if requests.problem}<p class="error" role="alert">{requests.problem}</p>{/if}
{#if requests.waiting.length === 0}
  <p>{t.account.nobodyWaiting}</p>
{:else}
  <ul>
    {#each requests.waiting as request (request.id)}
      <li>
        <div class="who">
          <strong>{request.username}</strong>
          <span>{request.email}</span>
          <span class="when">{t.account.asked(asked(request))}</span>
        </div>
        <div class="actions">
          <button type="button" class="primary" disabled={busy} onclick={() => act(() => approveRequest(request.id))}>{t.account.approve}</button>
          <button type="button" disabled={busy} onclick={() => decline(request)}>{t.account.decline}</button>
        </div>
      </li>
    {/each}
  </ul>
{/if}

<style>
  ul {
    display: grid;
    gap: 0.75rem;
    margin: 0;
    padding: 0;
    list-style: none;
  }

  li {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    justify-content: space-between;
    gap: 0.5rem;
  }

  .who {
    display: grid;
    min-width: 0;
    overflow-wrap: anywhere;
  }

  .when {
    color: var(--muted);
    font-size: 0.75rem;
  }

  .actions {
    display: flex;
    gap: 0.5rem;
  }
</style>
