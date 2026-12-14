/** What can be picked for what is typed: nothing for one letter, which the server does not search either. */
export function matching(names: string[], typed: string): string[] {
  const text = typed.trim().toLowerCase()
  return text.length < 2 ? [] : names.filter((name) => name.toLowerCase().includes(text))
}

/** What a key does in a field with suggestions under it; null leaves it to the field and its form. */
export function suggestKey(
  key: string,
  active: number,
  names: string[],
  typed: string,
): { move: number } | { pick: string } | { dismiss: true } | null {
  if (key === 'Escape') return { dismiss: true }
  if (names.length === 0) return null
  if (key === 'ArrowDown') return { move: (active + 1) % names.length }
  if (key === 'ArrowUp') return { move: (active - 1 + names.length) % names.length }
  // A name already written out is sent by the form, not picked a second time.
  if (key === 'Enter' && names[active] && names[active].toLowerCase() !== typed.trim().toLowerCase())
    return { pick: names[active] }
  return null
}
