<script lang="ts">
  import { onMount, type Snippet } from 'svelte'
  import { t } from '../i18n'

  let {
    title,
    onclose,
    children,
    size = 'narrow',
  }: { title: string; onclose: () => void; children: Snippet; size?: 'narrow' | 'medium' | 'wide' } = $props()

  const titleId = $props.id()
  let frame: HTMLDivElement
  let pressedInside = false

  onMount(() => {
    const all = frame.querySelectorAll<HTMLElement>(
      'a[href], button:enabled:not(.popover-close), input:enabled:not([type="hidden"]), select:enabled, textarea:enabled, summary, [tabindex]:not([tabindex="-1"])',
    )
    // Past the add switch, or picking Group would leave the keyboard down.
    const first = [...all].find((el) => !el.closest('.add-switch'))
    // With nothing to focus yet, focus the dialog itself so screen readers announce it.
    ;(first ?? frame).focus()
  })

  function onkeydown(event: KeyboardEvent) {
    // While composing (IME), Escape cancels the composition, not the popover.
    if (event.key !== 'Escape' || event.defaultPrevented || event.isComposing) return
    // Also stops Escape from clearing the search box.
    event.preventDefault()
    onclose()
  }

  function onpointerdown(event: PointerEvent) {
    pressedInside = frame.contains(event.target as Node)
  }

  // Runs in the capture phase, before the clicked element's own handler, so a button that opens
  // another popover still wins. A drag that started inside (selecting text) does not close.
  function onclick(event: MouseEvent) {
    const startedInside = pressedInside
    pressedInside = false
    if (startedInside || frame.contains(event.target as Node)) return
    // What is said about a change made in the popover, and its Undo, belong with it.
    if ((event.target as Element).closest?.('[data-keeps-popover]')) return
    // onclose returns focus to the opener, but a click on another control should keep focus there.
    const clicked = document.activeElement
    const keep = clicked instanceof HTMLElement && clicked !== document.body && !frame.contains(clicked)
    onclose()
    if (keep) clicked.focus()
  }
</script>

<svelte:window {onkeydown} onpointerdowncapture={onpointerdown} onclickcapture={onclick} />

<div class={['popover', size]} role="dialog" aria-labelledby={titleId} tabindex="-1" bind:this={frame}>
  <div class="popover-head">
    <h2 id={titleId}>{title}</h2>
    <button type="button" class="popover-close" aria-label={t.shell.closeWindow(title)} onclick={onclose}>×</button>
  </div>
  {@render children()}
</div>
