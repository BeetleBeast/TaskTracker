<script lang="ts">
  // A plain outline calendar, drawn like the status glyphs, in the text colour.
  let { size = 14 }: { size?: number } = $props()
</script>

<svg width={size} height={size} viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
  <rect x="2" y="3" width="12" height="11" rx="2" />
  <path d="M2 6.5h12M5.5 1.75v2.5M10.5 1.75v2.5" />
</svg>
