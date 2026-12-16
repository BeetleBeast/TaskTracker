<script lang="ts">
  import { t } from '../i18n'
  import { chooseLanguage, language, LANGUAGE_NAMES, LANGUAGES } from '../i18n/language'

  // Under the sign-in and sign-up forms, for someone who can't read the language shown: the top bar's menu
  // is out of reach until then.
</script>

<div class="languages" role="group" aria-label={t.shell.language}>
  {#each LANGUAGES as choice (choice)}
    <button type="button" class="link" lang={choice} aria-pressed={language === choice} onclick={() => chooseLanguage(choice)}>{LANGUAGE_NAMES[choice]}</button>
  {/each}
</div>

<style>
  .languages {
    display: flex;
    justify-content: center;
    gap: 1rem;
    font-size: 0.875rem;
  }

  .languages button[aria-pressed='true'] {
    font-weight: 600;
    text-decoration: none;
  }
</style>
