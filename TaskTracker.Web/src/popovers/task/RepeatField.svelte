<script lang="ts">
  import { tick } from 'svelte'
  import { t } from '../../i18n'
  import {
    anchorIn,
    draftOf,
    monthPartsOf,
    NEEDS_DATE,
    NTH_NAMES,
    plainDraft,
    ruleOfDraft,
    skippedDay,
    WEEKDAY_NAMES,
    WEEKDAYS,
    type RepeatDraft,
    type Unit,
    type Weekday,
  } from '../../lib/repeat'
  import type { TaskForm } from '../../lib/task-edit'

  // How a task repeats, as controls: a quick pick, then the details. What they cannot say is typed as a rule.

  let { form = $bindable() }: { form: TaskForm } = $props()

  const draft = $derived(form.repeat)
  const anchor = $derived(anchorIn(form.dueDate, form.scheduledDate, form.repeat.dates))
  const skipped = $derived(skippedDay(form.repeat, anchor))

  const QUICK = ['days', 'weeks', 'months', 'years'] as const
  const UNITS = $derived<Unit[]>([...(draft.subDaily ? (['minutes', 'hours'] as const) : []), 'days', 'weeks', 'months', 'years'])
  const MONTH_DAYS = [...Array.from({ length: 31 }, (_, i) => i + 1), -1]

  /** The quick pick the draft is exactly, if it is one. */
  const picked = (unit: Unit) => draft.mode === 'controls' && ruleOfDraft(draft) === ruleOfDraft(plainDraft(draft, unit))

  function toggle(day: Weekday) {
    draft.weekdays = draft.weekdays.includes(day) ? draft.weekdays.filter((d) => d !== day) : [...draft.weekdays, day]
  }

  /** A monthly choice starts from the date as it is now. */
  function monthly(choice: RepeatDraft['monthly']) {
    const parts = monthPartsOf(anchor)
    if (choice === 'day') draft.monthDay = parts.monthDay
    if (choice === 'weekday') Object.assign(draft, { nth: parts.nth, weekday: parts.weekday })
    draft.monthly = choice
  }

  let root: HTMLElement

  // Switching replaces the focused button. Left on the page body, the next Escape would close the whole window.
  async function focusFirstBox() {
    await tick()
    root.querySelector('input')?.focus()
  }

  function typeIt() {
    form.repeat = { ...draft, mode: 'text', text: ruleOfDraft(draft) ?? '' }
    void focusFirstBox()
  }

  function useControls() {
    const typed = draftOf(draft.text, anchor)
    form.repeat = typed.mode === 'controls' ? { ...typed, dates: draft.dates } : plainDraft(draft, 'weeks')
    void focusFirstBox()
  }
</script>

<div class="repeat" bind:this={root}>
  <div class="picks" role="group" aria-label={t.form.quickPicks}>
    <button type="button" aria-pressed={draft.mode === 'never'} onclick={() => (draft.mode = 'never')}>{t.tasks.repeat.never}</button>
    {#each QUICK as unit (unit)}
      <button type="button" aria-pressed={picked(unit)} onclick={() => (form.repeat = plainDraft(draft, unit))}>{t.form.quick[unit]}</button>
    {/each}
  </div>

  {#if draft.mode === 'controls'}
    <div class="line">
      <span>{t.form.every(draft.unit)}</span>
      <input type="text" inputmode="numeric" class="amount" aria-label={t.form.everyHowMany} bind:value={draft.interval} />
      <select aria-label={t.form.unit} bind:value={draft.unit}>
        {#each UNITS as unit (unit)}
          <option value={unit}>{t.form.units[unit]}</option>
        {/each}
      </select>
    </div>

    {#if draft.unit === 'weeks'}
      <div class="line days" role="group" aria-label={t.form.onDays}>
        {#each WEEKDAYS as day (day)}
          <button type="button" aria-label={WEEKDAY_NAMES[day]} aria-pressed={draft.weekdays.includes(day)} onclick={() => toggle(day)}>
            {WEEKDAY_NAMES[day].slice(0, 2)}
          </button>
        {/each}
      </div>
    {:else if draft.unit === 'months'}
      <div class="line">
        <span>{t.form.on}</span>
        <select aria-label={t.form.whichDay} value={draft.monthly} onchange={(e) => monthly(e.currentTarget.value as RepeatDraft['monthly'])}>
          <option value="same">{t.form.sameDay}</option>
          <option value="day">{t.form.dayNumber}</option>
          <option value="weekday">{t.form.aWeekday}</option>
        </select>
        {#if draft.monthly === 'day'}
          <select aria-label={t.form.dayOfMonth} bind:value={draft.monthDay}>
            {#each MONTH_DAYS as day (day)}
              <option value={day}>{day === -1 ? t.form.lastDay : day}</option>
            {/each}
          </select>
        {/if}
      </div>
      {#if draft.monthly === 'weekday'}
        <div class="line">
          <span>{t.form.the}</span>
          <select aria-label={t.form.whichOne} bind:value={draft.nth}>
            {#each [1, 2, 3, 4, -1] as n (n)}
              <option value={n}>{NTH_NAMES[n]}</option>
            {/each}
          </select>
          <select aria-label={t.form.weekday} bind:value={draft.weekday}>
            {#each WEEKDAYS as day (day)}
              <option value={day}>{WEEKDAY_NAMES[day]}</option>
            {/each}
          </select>
        </div>
      {/if}
      {#if skipped}
        <small>{t.form.skippedMonths(skipped)}</small>
      {/if}
    {/if}

    <div class="line">
      <span>{t.form.ends}</span>
      <select aria-label={t.form.ends} bind:value={draft.ends}>
        <option value="never">{t.form.never}</option>
        <option value="date">{t.form.onADate}</option>
        <option value="count">{t.form.after}</option>
      </select>
      {#if draft.ends === 'date'}
        <input type="date" aria-label={t.form.endDay} bind:value={draft.until} />
      {:else if draft.ends === 'count'}
        <input type="text" inputmode="numeric" class="amount" aria-label={t.form.howManyTimes} bind:value={draft.count} />
        <span>{t.form.times}</span>
      {/if}
    </div>
    {#if draft.ends === 'count'}
      <small>{t.form.included}</small>
    {/if}
  {:else if draft.mode === 'text'}
    <input type="text" autocomplete="off" spellcheck="false" placeholder="FREQ=WEEKLY;BYDAY=MO" aria-label={t.form.repeatRule} bind:value={draft.text} />
  {/if}

  {#if draft.mode !== 'never'}
    <label class="line">
      <span>{t.form.countsFrom}</span>
      <select bind:value={form.repeatFrom}>
        <option value="Schedule">{t.form.fromSchedule}</option>
        <option value="Completion">{t.form.fromCompletion}</option>
      </select>
    </label>
    {#if !anchor}
      <small class="problem" role="status">{NEEDS_DATE}</small>
    {/if}
  {/if}

  {#if draft.mode === 'text'}
    <button type="button" class="link" onclick={useControls}>{t.form.useControls}</button>
  {:else}
    <button type="button" class="link" onclick={typeIt}>{t.form.typeRule}</button>
  {/if}
</div>

<style>
  .repeat {
    display: grid;
    gap: 0.5rem;
    width: 17.5rem;
    max-width: 100%;
    min-width: 0;
  }

  .picks,
  .line {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.25rem;
    min-width: 0;
  }

  .picks button,
  .days button {
    flex: 1;
    padding: 0.25rem 0.2rem;
  }

  button[aria-pressed='true'] {
    border-color: var(--accent);
    color: var(--accent);
  }

  .line select,
  .line input[type='date'] {
    flex: 1;
    min-width: 0;
    padding-inline: 0.25rem;
  }

  .amount {
    width: 3rem;
    flex: none;
  }

  .link {
    justify-self: start;
  }

  small {
    color: var(--muted);
  }

  small.problem {
    color: var(--error);
  }
</style>
