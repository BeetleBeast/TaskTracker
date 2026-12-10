<script lang="ts">
  import { ChangedElsewhereError } from '../api/client'
  import { getTask, patchTask } from '../api/tasks'
  import type { Task } from '../api/types'
  import { bump } from '../state/data.svelte'
  import { phone, say } from './app-state.svelte'
  import BottomSheet from './BottomSheet.svelte'
  import { holdStep, step } from './progress'

  // Changes one task's progress: − and + by one (held, faster), or a typed number. Saving needs the server; while
  // offline the sheet only shows where the task stands.
  let { task, online, onsaved, onclose }: { task: Task; online: boolean; onsaved: (task: Task) => void; onclose: () => void } =
    $props()

  // What the server last said about the task: the version a save is checked against.
  // svelte-ignore state_referenced_locally
  let base = $state.raw(task)
  // svelte-ignore state_referenced_locally
  let value = $state(task.progress ?? 0)
  let typing = $state(false)
  let draft = $state('')
  let field = $state<HTMLInputElement>()
  // The button that opened the input is gone: move focus into it (autofocus is ignored once something has focus).
  $effect(() => {
    if (typing && field) {
      field.focus()
      field.select()
    }
  })
  let saving = $state(false)
  let problem = $state('')
  let conflict = $state<{ server: number; mine: number } | null>(null)

  const target = $derived(base.progressTarget ?? null)
  const unit = $derived(base.progressUnit ?? '')
  const typed = $derived(typing ? Number(draft.trim().replace(',', '.')) : value)
  const valid = $derived(draft.trim() === '' && typing ? false : Number.isFinite(typed) && typed >= 0)
  const shown = $derived(valid ? typed : value)
  const percent = $derived(target ? Math.round((shown / target) * 100) : null)

  // Holding − or + repeats, faster the longer it is held.
  let timer: ReturnType<typeof setTimeout> | undefined
  let heldSince = 0

  function press(by: 1 | -1) {
    if (typing) stopTyping()
    heldSince = performance.now()
    value = step(value, by)
    clearTimeout(timer)
    const repeat = () => {
      value = step(value, by * holdStep(performance.now() - heldSince))
      timer = setTimeout(repeat, 100)
    }
    timer = setTimeout(repeat, 400)
  }

  function release() {
    clearTimeout(timer)
  }

  $effect(() => release)

  /** A click without a pointer (Enter or Space on the button) steps once; pointers step on press. */
  function keyStep(event: MouseEvent, by: 1 | -1) {
    if (event.detail === 0) {
      if (typing) stopTyping()
      value = step(value, by)
    }
  }

  function startTyping() {
    draft = String(value)
    typing = true
  }

  function stopTyping() {
    if (valid) value = typed
    typing = false
  }

  async function save(progress: number) {
    if (!online || saving) return
    saving = true
    problem = ''
    const before = base.progress ?? 0
    try {
      const saved = await patchTask(base, { progress })
      onsaved(saved)
      bump()
      say('Saved', () => void undo(saved, before))
      onclose()
    } catch (error) {
      if (error instanceof ChangedElsewhereError) {
        try {
          base = await getTask(base.id)
          conflict = { server: base.progress ?? 0, mine: progress }
          value = progress
        } catch {
          problem = 'Changed on another device, and reading it again failed. Try again.'
        }
      } else if (error instanceof TypeError) {
        phone.offline = true
        problem = 'Needs the server. Try again when you’re connected.'
      } else {
        problem = `Not saved: ${error instanceof Error ? error.message : String(error)}`
      }
    } finally {
      saving = false
    }
  }

  async function undo(saved: Task, before: number) {
    try {
      await patchTask(saved, { progress: before })
      bump()
      say(`Back to ${before}`)
    } catch {
      say('Couldn’t undo: the task changed again, or the server can’t be reached.')
    }
  }

  function onsubmit(event: SubmitEvent) {
    event.preventDefault()
    if (typing) stopTyping()
    if (valid) void save(value)
  }
</script>

<BottomSheet open {onclose} label="Progress of {base.title}">
  <form class="progress-sheet" {onsubmit}>
    <h3 class="sheet-title">{base.title}</h3>
    <p class="sheet-hint">{target != null ? `Target ${target}${unit ? ` ${unit}` : ''}` : 'No target'}</p>

    <div class="stepper">
      <button
        type="button"
        class="step"
        aria-label="One less"
        disabled={!online || shown <= 0}
        onpointerdown={() => press(-1)}
        onpointerup={release}
        onpointerleave={release}
        onpointercancel={release}
        onclick={(e) => keyStep(e, -1)}>−</button
      >
      {#if typing}
        <label class="big">
          <span class="sr-only">New progress</span>
          <input type="text" inputmode="decimal" autocomplete="off" bind:this={field} bind:value={draft} aria-invalid={!valid} />
          <small>{unit}{percent != null && valid ? ` · ${percent}%` : ''}</small>
        </label>
      {:else}
        <div class="big" aria-live="polite">
          {value}<small>{unit}{percent != null ? `${unit ? ' · ' : ''}${percent}%` : ''}</small>
        </div>
      {/if}
      <button
        type="button"
        class="step"
        aria-label="One more"
        disabled={!online}
        onpointerdown={() => press(1)}
        onpointerup={release}
        onpointerleave={release}
        onpointercancel={release}
        onclick={(e) => keyStep(e, 1)}>+</button
      >
    </div>

    {#if percent != null}
      <div class="bar" aria-hidden="true"><i style:width="{Math.min(100, percent)}%"></i></div>
    {/if}

    {#if !online}
      <p class="note">Needs the server. Try again when you’re connected.</p>
    {:else}
      {#if !typing}
        <button type="button" class="link" onclick={startTyping}>Type a number</button>
      {:else if !valid}
        <p class="note" role="alert">A number of 0 or more.</p>
      {/if}

      {#if conflict}
        <div class="conflict" role="alert">
          <p>Changed on another device: now {conflict.server}. Your {conflict.mine} was not saved.</p>
          <button type="button" class="ghost" disabled={saving} onclick={() => conflict && void save(conflict.mine)}>Use {conflict.mine}</button>
        </div>
      {/if}
      {#if problem}
        <p class="note" role="alert">{problem}</p>
      {/if}

      <button type="submit" class="primary" disabled={saving || !valid}>{saving ? 'Saving…' : 'Save'}</button>
    {/if}
  </form>
</BottomSheet>
