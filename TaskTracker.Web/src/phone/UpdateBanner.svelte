<script lang="ts">
  import { t } from '../i18n'
  import { phone } from './app-state.svelte'
  import { apiBase } from './config'

  // When the server's screens need a newer installed app than this one: the screens stay as they are until the
  // new APK is installed over this one (the tasks on the server and the outbox are kept).
</script>

{#if phone.needsInstall}
  <div class="update-banner" role="status">
    <span>{t.phone.newVersion}</span>
    <a href="{apiBase}/app-update/apk/TaskTracker.apk">{t.phone.download}</a>
  </div>
{/if}
