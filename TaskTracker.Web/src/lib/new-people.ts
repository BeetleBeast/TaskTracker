import type { Group } from '../api/types'

// Who to add to a group that is being created.

export type NewPerson = { username: string; coOwner: boolean }

/** The list with this person on it; a blank name adds nobody, and the same name again takes the newer role. */
export function withPerson(people: NewPerson[], username: string, coOwner: boolean): NewPerson[] {
  const name = username.trim()
  if (name === '') return people
  const others = people.filter((p) => p.username.toLowerCase() !== name.toLowerCase())
  return [...others, { username: name, coOwner }]
}

/** Inside a shared project a group has the project's people, so there is nobody to add here. */
export function offersPeople(accountsOn: boolean, parentId: number | null, groups: Group[]): boolean {
  return accountsOn && !groups.find((g) => g.id === parentId)?.shared
}
