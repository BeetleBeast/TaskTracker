<script lang="ts">
  import { tick } from 'svelte'
  import type { Group } from '../api/types'
  import GroupMark from '../components/GroupMark.svelte'
  import { t } from '../i18n'
  import { dayLabel, dayPicks } from '../lib/day-picks'
  import { groupsForNew } from '../lib/sharing'
  import AddGroupPopover from '../popovers/AddGroupPopover.svelte'
  import AddMilestonePopover from '../popovers/AddMilestonePopover.svelte'
  import AddSwitch from '../popovers/AddSwitch.svelte'
  import { data } from '../state/data.svelte'
  import { health } from '../state/health.svelte'
  import { freshForm, type AddKind } from '../state/popover.svelte'
  import { formFrom, newTaskFrom, type AddForm } from './add'
  import { outbox, phone, say } from './app-state.svelte'
  import BottomSheet from './BottomSheet.svelte'
  import type { OutboxEntry } from './outbox'

  // Adds a task with the keyboard up: a title, a day to do it, groups and High. It goes through the outbox, so it
  // works with the PC off. Given a parked outbox entry, it fixes that one instead. The switch at the top turns it
  // into the web app's Add group or Add milestone form, which need the server.
  let { open, editing, onclose }: { open: boolean; editing?: OutboxEntry; onclose: () => void } = $props()

  const LAST_GROUPS = 'tasktracker.phone.lastGroups'
  const KEPT = t.phone.keptOnPhone

  function lastGroups(): number[] {
    try {
      const ids: unknown = JSON.parse(localStorage.getItem(LAST_GROUPS) ?? '[]')
      return Array.isArray(ids) ? ids.filter((id): id is number => typeof id === 'number') : []
    } catch {
      return []
    }
  }

  function keepGroups(ids: number[]) {
    try {
      localStorage.setItem(LAST_GROUPS, JSON.stringify(ids))
    } catch {
      // Private mode or full storage: the next sheet starts without groups, which is fine.
    }
  }

  const picks = dayPicks(new Date()).slice(0, 2)
  // svelte-ignore state_referenced_locally
  if (!phone.addDraft) phone.addDraft = editing ? formFrom(editing.task) : { title: '', day: picks[0].date, groupIds: lastGroups(), priority: 'none' }
  const form: AddForm = phone.addDraft
  let choosingGroups = $state(false)
  let busy = $state(false)
  let problem = $state('')
  let title = $state<HTMLInputElement>()
  let datePicker = $state<HTMLInputElement>()

  // Groups that no longer exist are dropped from the remembered ones.
  const known = $derived(new Map(data.groups.map((g) => [g.id, g])))
  const chosen = $derived(form.groupIds.map((id) => known.get(id)).filter((g): g is Group => !!g))
  // Once a shared group is chosen, only what can go with it.
  const others = $derived(
    groupsForNew(form.groupIds, data.groups)
      .filter((g) => !form.groupIds.includes(g.id))
      .sort((a, b) => a.name.localeCompare(b.name)),
  )
  const otherDay = $derived(form.day && !picks.some((p) => p.date === form.day) ? form.day : null)

  $effect(() => {
    if (open && title) title.focus()
  })

  function toggleGroup(id: number) {
    form.groupIds = form.groupIds.includes(id) ? form.groupIds.filter((g) => g !== id) : [...form.groupIds, id]
  }

  function pickDate() {
    try {
      datePicker?.showPicker()
    } catch {
      datePicker?.click()
    }
  }

  async function add(another: boolean) {
    const task = newTaskFrom({ ...form, groupIds: chosen.map((g) => g.id) })
    if (!task) {
      problem = t.phone.giveTitle
      title?.focus()
      return
    }
    if (busy) return
    busy = true
    problem = ''
    try {
      keepGroups(task.groupIds ?? [])
      const sent = (editing ? await outbox.resend(editing.key, task) : await outbox.add(task)).sent !== null
      if (sent) phone.revision++
      say(sent ? t.phone.added : KEPT)
      if (another && !editing) {
        form.title = ''
        title?.focus()
      } else {
        onclose()
      }
    } catch (error) {
      problem = t.phone.notAdded(error instanceof Error ? error.message : String(error))
    } finally {
      busy = false
    }
  }

  function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    void add(false)
  }

  const kind = $derived(editing ? 'task' : phone.addKind)
  let body = $state<HTMLElement>()

  async function pick(wanted: AddKind) {
    freshForm(wanted)
    phone.addKind = wanted
    await tick()
    // The keyboard comes up for the name. The task's title takes the focus itself.
    if (wanted !== 'task') body?.querySelector<HTMLElement>('input[type="text"]')?.focus()
  }

  function added(what: string) {
    say(what)
    onclose()
  }
</script>

<BottomSheet {open} {onclose} label={editing ? t.phone.fixTask : t.phone.addKind[kind]}>
  {#if !editing}
    <AddSwitch {kind} away={phone.offline || health.problem !== null} onpick={(wanted) => void pick(wanted)} />
  {/if}
  <div bind:this={body}>
    {#if kind === 'group'}
      <AddGroupPopover onadded={() => added(t.phone.groupAdded)} onleave={onclose} />
    {:else if kind === 'milestone'}
      <AddMilestonePopover onadded={() => added(t.phone.milestoneAdded)} />
    {:else}
      <form class="add-sheet" {onsubmit}>
        {#if editing?.state === 'needs-look'}
          <p class="problem" role="alert">{t.phone.refusedBecause(editing.problem)}</p>
        {/if}
        <label class="sr-only" for="add-title">{t.phone.title}</label>
        <input
          id="add-title"
          class="title"
          type="text"
          enterkeyhint="done"
          autocomplete="off"
          placeholder={t.phone.whatNeeds}
          bind:this={title}
          bind:value={form.title}
        />

        <div class="chips" role="group" aria-label={t.phone.when}>
          <button type="button" class="chip" aria-pressed={form.day === null} onclick={() => (form.day = null)}>{t.phone.noDay}</button>
          {#each picks as pick (pick.date)}
            <button type="button" class="chip" aria-pressed={form.day === pick.date} onclick={() => (form.day = pick.date)}>{pick.label}</button>
          {/each}
          <button type="button" class="chip" aria-pressed={otherDay !== null} aria-label={otherDay ? t.phone.onDay(dayLabel(otherDay)) : t.phone.pickDay} onclick={pickDate}>
            {otherDay ? dayLabel(otherDay) : '📅'}
          </button>
          <input
            class="date-picker"
            type="date"
            tabindex="-1"
            aria-hidden="true"
            bind:this={datePicker}
            value={form.day ?? ''}
            onchange={(e) => (form.day = e.currentTarget.value || null)}
          />
        </div>

        <div class="chips" role="group" aria-label={t.phone.groupsAndPriority}>
          {#each chosen as group (group.id)}
            <button type="button" class="chip" aria-pressed="true" onclick={() => toggleGroup(group.id)}>
              <GroupMark groups={[group]} size={12} />{group.name}
            </button>
          {/each}
          <button type="button" class="chip" aria-expanded={choosingGroups} onclick={() => (choosingGroups = !choosingGroups)}>{t.phone.addGroupChip}</button>
          <button
            type="button"
            class="chip"
            aria-pressed={form.priority === 'high'}
            onclick={() => (form.priority = form.priority === 'high' ? 'none' : 'high')}>{t.phone.highChip}</button
          >
        </div>

        {#if choosingGroups}
          <div class="chips more" role="group" aria-label={t.phone.moreGroups}>
            {#each others as group (group.id)}
              <button type="button" class="chip" aria-pressed="false" onclick={() => toggleGroup(group.id)}>
                <GroupMark groups={[group]} size={12} />{group.name}
              </button>
            {:else}
              <p class="quiet">{data.groups.length === 0 ? t.phone.noGroupsHere : t.phone.noMoreGroups}</p>
            {/each}
          </div>
        {/if}

        {#if problem}
          <p class="problem" role="alert">{problem}</p>
        {/if}

        <div class="two">
          {#if !editing}
            <button type="button" class="ghost" disabled={busy} onclick={() => void add(true)}>{t.phone.addAnother}</button>
          {/if}
          <button type="submit" class="primary" disabled={busy}>{editing ? t.phone.sendAgain : t.phone.add}</button>
        </div>
      </form>
    {/if}
  </div>
</BottomSheet>
