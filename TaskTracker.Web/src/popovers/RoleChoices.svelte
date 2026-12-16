<script lang="ts">
  import { t } from '../i18n'

  // What is in a person's role menu: the two roles, and for somebody already in, handing over and removing.

  let {
    coOwner,
    onpick,
    onhand,
    onremove,
  }: {
    coOwner: boolean
    onpick: (coOwner: boolean) => void
    onhand?: () => void
    onremove?: () => void
  } = $props()

  const roles = [
    { coOwner: false, name: t.manage.member, may: t.manage.memberMay },
    { coOwner: true, name: t.manage.coOwner, may: t.manage.coOwnerMay },
  ]
</script>

{#each roles as role (role.coOwner)}
  <button type="button" class="option role-choice" role="menuitemradio" aria-checked={coOwner === role.coOwner} onclick={() => onpick(role.coOwner)}>
    <span>{role.name}</span>
    <span class="may">{role.may}</span>
  </button>
{/each}
{#if onhand || onremove}<hr />{/if}
{#if onhand}<button type="button" class="option" onclick={onhand}>{t.manage.makeOwnerMore}</button>{/if}
{#if onremove}<button type="button" class="option danger" onclick={onremove}>{t.manage.remove}</button>{/if}

<style>
  /* Name over what it allows; the menu's own rows put them side by side. */
  .role-choice {
    flex-direction: column;
    gap: 0 !important;
  }

  .may {
    color: var(--muted);
    font-size: 0.75rem;
  }

  hr {
    width: 100%;
    margin: 0.25rem 0;
    border: 0;
    border-top: 1px solid var(--border);
  }
</style>
