<script lang="ts">
  import type { Snippet } from 'svelte'
  import { t } from '../i18n'
  import { chooseLanguage, language, LANGUAGE_NAMES, LANGUAGES } from '../i18n/language'
  import { alerts } from '../state/alerts.svelte'
  import type { PopoverKind } from '../state/popover.svelte'
  import { requests } from '../state/requests.svelte'
  import { phoneData, session, signOut } from '../state/session.svelte'
  import { chooseTheme, theme, THEME_LABELS, THEMES } from '../state/theme.svelte'
  import { reloadForNextUser } from '../state/view.svelte'
  import CalendarIcon from '../components/CalendarIcon.svelte'

  // What is in the menu at the top right: who is signed in, the preferences, the account and signing out.

  let { close, onopen }: { close: () => void; onopen: (kind: PopoverKind) => void } = $props()

  let signOutError = $state('')

  const alertsOn = $derived(alerts.on && alerts.permission === 'granted')

  async function onsignout() {
    signOutError = ''
    const waiting = phoneData.waiting()
    if (waiting > 0 && !confirm(t.shell.unsentStay(waiting))) return
    // A reload drops the signed-out user's drafts, filter and loaded data before anyone else signs in.
    if (await signOut()) reloadForNextUser()
    else signOutError = t.shell.signOutFailed
  }
</script>

{#snippet icon(shape: Snippet)}
  <svg width="16" height="16" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">{@render shape()}</svg>
{/snippet}

{#snippet row(label: string, kind: PopoverKind, drawing: Snippet, end?: Snippet)}
  <button type="button" class="option" data-popover={kind} onclick={() => onopen(kind)}>
    <span class="icon">{@render drawing()}</span>
    <span class="label">{label}</span>
    {#if end}{@render end()}{/if}
  </button>
{/snippet}

{#snippet approvalIcon()}{@render icon(approvalShape)}{/snippet}
{#snippet approvalShape()}<circle cx="6" cy="5.5" r="2.5" /><path d="M1.75 13.25c.45-2.5 2.1-3.75 4.25-3.75s3.8 1.25 4.25 3.75" /><path d="m10.75 7 1.5 1.5L15 5.75" />{/snippet}
{#snippet approvalEnd()}{#if requests.waiting.length}<span class="count">{requests.waiting.length}</span>{/if}{/snippet}

{#snippet alertsIcon()}{@render icon(alertsShape)}{/snippet}
{#snippet alertsShape()}<path d="M3.5 11.25c.9-.9 1-1.9 1-4.25a3.5 3.5 0 0 1 7 0c0 2.35.1 3.35 1 4.25Z" /><path d="M6.75 13.25a1.35 1.35 0 0 0 2.5 0" />{/snippet}
{#snippet alertsEnd()}<span class="hint">{alertsOn ? t.shell.alertsOn : t.shell.alertsOff}</span>{/snippet}

{#snippet calendarIcon()}<CalendarIcon size={16} />{/snippet}

{#snippet shortcutsIcon()}{@render icon(shortcutsShape)}{/snippet}
{#snippet shortcutsShape()}<rect x="1.75" y="4" width="12.5" height="8" rx="1.5" /><path d="M4.5 6.5h.01M7 6.5h.01M9.5 6.5h.01M12 6.5h.01M5.5 9.5h5" />{/snippet}
{#snippet shortcutsEnd()}<kbd>?</kbd>{/snippet}

{#snippet usernameIcon()}{@render icon(usernameShape)}{/snippet}
{#snippet usernameShape()}<circle cx="8" cy="5.5" r="2.75" /><path d="M2.75 14c.6-2.9 2.7-4.25 5.25-4.25S12.65 11.1 13.25 14" />{/snippet}

{#snippet passwordIcon()}{@render icon(passwordShape)}{/snippet}
{#snippet passwordShape()}<rect x="3" y="7" width="10" height="7" rx="1.5" /><path d="M5.25 7V5a2.75 2.75 0 0 1 5.5 0v2" />{/snippet}

{#snippet signOutShape()}<path d="M6.5 2.5h-3a1 1 0 0 0-1 1v9a1 1 0 0 0 1 1h3M10.5 11l3-3-3-3M13.5 8H6.25" />{/snippet}

{#if session.accountsOn && (session.email || requests.admin)}
  <section>
    {#if session.email}<p class="who" title={session.email}>{session.email}</p>{/if}
    {#if requests.admin}{@render row(t.shell.waitingForApproval, 'requests', approvalIcon, approvalEnd)}{/if}
  </section>
{/if}

<section>
  <h2>{t.shell.preferences}</h2>
  <div class="choice" role="group" aria-label={t.shell.theme}>
    <span>{t.shell.theme}</span>
    <span class="switch">
      {#each THEMES as choice (choice)}
        <button type="button" title={THEME_LABELS[choice]} aria-pressed={theme.choice === choice} onclick={() => chooseTheme(choice)}>{t.shell.themesShort[choice]}</button>
      {/each}
    </span>
  </div>
  <div class="choice" role="group" aria-label={t.shell.language}>
    <span>{t.shell.language}</span>
    <span class="switch">
      {#each LANGUAGES as choice (choice)}
        <button type="button" lang={choice} title={LANGUAGE_NAMES[choice]} aria-pressed={language === choice} onclick={() => (close(), chooseLanguage(choice))}
          >{choice.toUpperCase()} <span class="sr-only">{LANGUAGE_NAMES[choice]}</span></button
        >
      {/each}
    </span>
  </div>
  {@render row(t.shell.alertsAndApp, 'app', alertsIcon, alertsEnd)}
  {@render row(t.shell.calendarFeed, 'calendar', calendarIcon)}
  {@render row(t.shell.shortcuts, 'shortcuts', shortcutsIcon, shortcutsEnd)}
</section>

{#if session.accountsOn}
  <section>
    <h2>{t.shell.account}</h2>
    {@render row(t.shell.username, 'username', usernameIcon)}
    {@render row(t.shell.changePassword, 'password', passwordIcon)}
  </section>
  <section>
    <button type="button" class="option" onclick={onsignout}>
      <span class="icon">{@render icon(signOutShape)}</span>
      <span class="label">{t.shell.signOut}</span>
    </button>
    {#if signOutError}<p class="error" role="alert">{signOutError}</p>{/if}
  </section>
{/if}

<style>
  section {
    display: grid;
    gap: 0.125rem;
    /* Never wider than the menu: a long email is cut off instead. */
    grid-template-columns: minmax(0, 1fr);
  }

  section + section {
    margin-top: 0.25rem;
    padding-top: 0.375rem;
    border-top: 1px solid var(--border);
  }

  h2 {
    margin: 0;
    padding: 0.125rem 0.5rem;
    color: var(--muted);
    font-size: 0.75rem;
    font-weight: 600;
  }

  .who {
    margin: 0;
    padding: 0.25rem 0.5rem;
    overflow: hidden;
    font-weight: 600;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .option {
    align-items: center;
    min-height: 2.125rem;
  }

  section .option {
    justify-content: flex-start;
    gap: 0.625rem;
  }

  .icon {
    display: grid;
    flex: none;
    color: var(--muted);
  }

  .label {
    flex: 1;
  }

  .count {
    min-width: 1.25rem;
    box-sizing: border-box;
    padding: 0 0.375rem;
    border-radius: 1rem;
    background: var(--accent);
    color: var(--bg);
    font-size: 0.75rem;
    font-weight: 600;
    line-height: 1.25rem;
    text-align: center;
  }

  kbd {
    min-width: 1.25rem;
    box-sizing: border-box;
    padding: 0 0.25rem;
    border: 1px solid var(--border);
    border-radius: 0.25rem;
    color: var(--muted);
    font: inherit;
    font-size: 0.75rem;
    text-align: center;
  }

  .choice {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 0.75rem;
    min-height: 2.125rem;
    padding-left: 0.5rem;
  }

  .switch {
    display: flex;
    padding: 0.125rem;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 0.5rem;
  }

  .switch button {
    /* Holds the full name, which only a screen reader gets. */
    position: relative;
    padding: 0.125rem 0.5rem;
    color: var(--muted);
    background: transparent;
    border: 1px solid transparent;
    border-radius: 0.375rem;
    font-size: 0.8125rem;
  }

  .switch button:hover {
    color: var(--fg);
  }

  .switch button[aria-pressed='true'] {
    color: var(--fg);
    background: var(--bg);
    border-color: var(--accent);
    box-shadow: none;
  }

  .error {
    margin: 0;
    padding: 0 0.5rem 0.25rem;
  }

  /* Fingers need more room than a mouse. */
  @media (pointer: coarse) {
    .option,
    .choice {
      min-height: 2.75rem;
    }

    .switch button {
      min-height: 2.25rem;
    }
  }
</style>
