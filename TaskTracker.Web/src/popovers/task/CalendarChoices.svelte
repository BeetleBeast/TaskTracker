<script lang="ts">
  import { t } from '../../i18n'
  import type { Task } from '../../api/types'
  import { eventsOf, googleLink, outlookLink } from '../../lib/calendar'
  import { dayLabel } from '../../lib/day-picks'
  import { apiBase } from '../../phone/config'

  // The calendars one task can be added to. Each choice makes a copy there.

  let { task, onchoose }: { task: Task; onchoose: () => void } = $props()

  const events = $derived(eventsOf(task))
  // Closed a moment later: a link taken out of the page before the click is done is not followed.
  const chosen = () => void setTimeout(onchoose)
</script>

{#each events as event (event.kind)}
  {#if events.length > 1}
    <p class="when">{event.kind === 'due' ? t.form.dueDate : t.form.scheduledDate} · {dayLabel(event.start.slice(0, 10))}</p>
  {/if}
  <a class="option" target="_blank" rel="noopener noreferrer" href={googleLink(event, task)} onclick={chosen}>{t.form.googleCalendar}</a>
  <a class="option" target="_blank" rel="noopener noreferrer" href={outlookLink('personal', event, task)} onclick={chosen}>Outlook.com</a>
  <a class="option" target="_blank" rel="noopener noreferrer" href={outlookLink('work', event, task)} onclick={chosen}>
    Outlook <span class="hint">{t.form.workOrSchool}</span>
  </a>
{/each}
<a class="option file" href="{apiBase}/api/tasks/{task.id}/calendar.ics" download onclick={chosen}>{t.form.calendarFile} <span class="hint">.ics</span></a>
<p class="note">{t.form.copiesNote}</p>

<style>
  .when,
  .note {
    margin: 0.25rem 0.5rem;
    color: var(--muted);
    font-size: 0.75rem;
  }

  .when {
    font-weight: 600;
  }
</style>
