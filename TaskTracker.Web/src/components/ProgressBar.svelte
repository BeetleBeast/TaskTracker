<script lang="ts">
  import { t } from '../i18n'
  /*
   * A milestone's progress. With `onset` it is a slider: drag the knob (or use the arrow keys) to set progress by hand.
   * Progress set by hand is striped. `pace` marks where it should be by today.
   */
  let {
    percent,
    manual,
    pace = null,
    label,
    onset,
  }: {
    percent: number
    manual: boolean
    pace?: number | null
    label: string
    /** Called once a drag ends, or for each key press, with the new value. */
    onset?: (value: number) => void
  } = $props()

  const STEP = 5
  const words = t.tasks.progressBar

  let track = $state<HTMLDivElement>()
  /** The value under the pointer while dragging. */
  let dragging = $state<number | null>(null)
  const shown = $derived(dragging ?? percent)

  const clamp = (n: number) => Math.min(100, Math.max(0, Math.round(n)))

  function valueAt(x: number): number {
    const box = track!.getBoundingClientRect()
    return clamp(((x - box.left) / box.width) * 100)
  }

  function onpointerdown(event: PointerEvent) {
    if (!onset || event.button !== 0) return
    track!.setPointerCapture(event.pointerId)
    dragging = valueAt(event.clientX)
  }

  function onpointermove(event: PointerEvent) {
    if (dragging !== null) dragging = valueAt(event.clientX)
  }

  function onpointerup() {
    if (dragging === null) return
    const value = dragging
    dragging = null
    if (value !== percent || !manual) onset?.(value)
  }

  function onkeydown(event: KeyboardEvent) {
    if (!onset) return
    const keys: Record<string, number> = {
      ArrowRight: percent + STEP,
      ArrowUp: percent + STEP,
      ArrowLeft: percent - STEP,
      ArrowDown: percent - STEP,
      PageUp: percent + 2 * STEP,
      PageDown: percent - 2 * STEP,
      Home: 0,
      End: 100,
    }
    if (!(event.key in keys)) return
    event.preventDefault()
    // Steps land on multiples of 5, so a value typed by dragging snaps to the grid.
    const raw = keys[event.key]
    const value = event.key.startsWith('Arrow') || event.key.startsWith('Page')
      ? clamp(raw > percent ? Math.floor(raw / STEP) * STEP : Math.ceil(raw / STEP) * STEP)
      : raw
    if (value !== percent || !manual) onset(value)
  }
</script>

{#if onset}
  <div
    class="bar editable"
    class:manual
    class:dragging={dragging !== null}
    bind:this={track}
    role="slider"
    tabindex="0"
    aria-label={label}
    aria-valuemin={0}
    aria-valuemax={100}
    aria-valuenow={shown}
    aria-valuetext={manual ? words.setByYou(shown) : words.value(shown)}
    title={words.drag}
    {onpointerdown}
    {onpointermove}
    {onpointerup}
    onpointercancel={() => (dragging = null)}
    {onkeydown}
  >
    <span class="track"><i style:width="{shown}%"></i></span>
    {#if pace !== null}<span class="pace" style:left="{pace}%" title={words.pace}></span>{/if}
    <span class="knob" style:left="{shown}%"></span>
  </div>
{:else}
  <div class="bar" class:manual role="progressbar" aria-label={label} aria-valuemin={0} aria-valuemax={100} aria-valuenow={shown}>
    <span class="track"><i style:width="{shown}%"></i></span>
    {#if pace !== null}<span class="pace" style:left="{pace}%" title={words.pace}></span>{/if}
  </div>
{/if}

<style>
  .bar {
    --fill: var(--status-Done);
    position: relative;
    height: 1.25rem;
    display: flex;
    align-items: center;
  }

  .editable {
    cursor: pointer;
    /* Dragging the knob, not the page. */
    touch-action: none;
  }

  .editable:focus-visible {
    outline: none;
  }

  .editable:focus-visible .track {
    box-shadow: 0 0 0 2px var(--bg), 0 0 0 4px var(--accent);
  }

  .track {
    position: relative;
    flex: 1;
    height: 0.5rem;
    overflow: hidden;
    background: color-mix(in oklch, var(--fg) 12%, transparent);
    border-radius: 999px;
  }

  .track i {
    position: absolute;
    inset: 0 auto 0 0;
    background: var(--fill);
    border-radius: 999px;
  }

  .dragging .track i,
  .dragging .knob {
    transition: none;
  }

  .track i,
  .knob {
    transition: width 0.15s ease-out, left 0.15s ease-out;
  }

  .manual .track i {
    background: repeating-linear-gradient(135deg, var(--fill) 0 6px, color-mix(in oklch, var(--fill) 65%, var(--bg)) 6px 12px);
  }

  .pace {
    position: absolute;
    top: 0.25rem;
    bottom: 0.25rem;
    width: 2px;
    margin-left: -1px;
    background: var(--fg);
    border-radius: 1px;
    opacity: 0.5;
    pointer-events: none;
  }

  .knob {
    position: absolute;
    top: 50%;
    width: 1rem;
    height: 1rem;
    margin: -0.5rem 0 0 -0.5rem;
    background: var(--bg);
    border: 2px solid var(--fill);
    border-radius: 50%;
    box-shadow: 0 1px 3px rgb(0 0 0 / 0.25);
    box-sizing: border-box;
    pointer-events: none;
    opacity: 0;
  }

  /* Progress set by hand shows its knob; counted progress shows it when it can be taken over. */
  .manual .knob,
  .editable:hover .knob,
  .editable:focus-visible .knob,
  .dragging .knob {
    opacity: 1;
  }

  @media (hover: none) {
    .knob {
      opacity: 1;
    }
  }
</style>
