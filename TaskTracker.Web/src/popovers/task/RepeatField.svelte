<script lang="ts">
  import { tick } from 'svelte'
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

  const QUICK: [string, Unit][] = [
    ['Daily', 'days'],
    ['Weekly', 'weeks'],
    ['Monthly', 'months'],
    ['Yearly', 'years'],
  ]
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
  <div class="picks" role="group" aria-label="Quick picks">
    <button type="button" aria-pressed={draft.mode === 'never'} onclick={() => (draft.mode = 'never')}>Never</button>
    {#each QUICK as [name, unit] (unit)}
      <button type="button" aria-pressed={picked(unit)} onclick={() => (form.repeat = plainDraft(draft, unit))}>{name}</button>
    {/each}
  </div>

  {#if draft.mode === 'controls'}
    <div class="line">
      <span>Every</span>
      <input type="text" inputmode="numeric" class="amount" aria-label="Every how many" bind:value={draft.interval} />
      <select aria-label="Unit" bind:value={draft.unit}>
        {#each UNITS as unit (unit)}
          <option value={unit}>{unit}</option>
        {/each}
      </select>
    </div>

    {#if draft.unit === 'weeks'}
      <div class="line days" role="group" aria-label="On these days; none means the date's own day">
        {#each WEEKDAYS as day (day)}
          <button type="button" aria-label={WEEKDAY_NAMES[day]} aria-pressed={draft.weekdays.includes(day)} onclick={() => toggle(day)}>
            {WEEKDAY_NAMES[day].slice(0, 2)}
          </button>
        {/each}
      </div>
    {:else if draft.unit === 'months'}
      <div class="line">
        <span>On</span>
        <select aria-label="Which day of the month" value={draft.monthly} onchange={(e) => monthly(e.currentTarget.value as RepeatDraft['monthly'])}>
          <option value="same">the date's day</option>
          <option value="day">a day number</option>
          <option value="weekday">a weekday</option>
        </select>
        {#if draft.monthly === 'day'}
          <select aria-label="Day of the month" bind:value={draft.monthDay}>
            {#each MONTH_DAYS as day (day)}
              <option value={day}>{day === -1 ? 'last day' : day}</option>
            {/each}
          </select>
        {/if}
      </div>
      {#if draft.monthly === 'weekday'}
        <div class="line">
          <span>The</span>
          <select aria-label="Which one in the month" bind:value={draft.nth}>
            {#each [1, 2, 3, 4, -1] as n (n)}
              <option value={n}>{NTH_NAMES[n]}</option>
            {/each}
          </select>
          <select aria-label="Weekday" bind:value={draft.weekday}>
            {#each WEEKDAYS as day (day)}
              <option value={day}>{WEEKDAY_NAMES[day]}</option>
            {/each}
          </select>
        </div>
      {/if}
      {#if skipped}
        <small>Months without day {skipped} are skipped. Pick “last day” for every month.</small>
      {/if}
    {/if}

    <div class="line">
      <span>Ends</span>
      <select aria-label="Ends" bind:value={draft.ends}>
        <option value="never">never</option>
        <option value="date">on a date</option>
        <option value="count">after…</option>
      </select>
      {#if draft.ends === 'date'}
        <input type="date" aria-label="Last day" bind:value={draft.until} />
      {:else if draft.ends === 'count'}
        <input type="text" inputmode="numeric" class="amount" aria-label="How many times, this one included" bind:value={draft.count} />
        <span>times</span>
      {/if}
    </div>
    {#if draft.ends === 'count'}
      <small>This one included.</small>
    {/if}
  {:else if draft.mode === 'text'}
    <input type="text" autocomplete="off" spellcheck="false" placeholder="FREQ=WEEKLY;BYDAY=MO" aria-label="Repeat rule" bind:value={draft.text} />
  {/if}

  {#if draft.mode !== 'never'}
    <label class="line">
      <span>Next date counts from</span>
      <select bind:value={form.repeatFrom}>
        <option value="Schedule">the schedule</option>
        <option value="Completion">completion</option>
      </select>
    </label>
    {#if !anchor}
      <small class="problem" role="status">{NEEDS_DATE}</small>
    {/if}
  {/if}

  {#if draft.mode === 'text'}
    <button type="button" class="link" onclick={useControls}>Use the controls</button>
  {:else}
    <button type="button" class="link" onclick={typeIt}>Type the rule instead…</button>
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
