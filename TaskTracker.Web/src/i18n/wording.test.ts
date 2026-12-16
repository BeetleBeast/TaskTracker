// Dutch and French grammar that a type check can't catch: agreement, the right word for the right day, and
// numbers written the way the language writes them.

import { describe, expect, it } from 'vitest'
import type { Language } from './language'
import { loadIn } from './load-in'

const words = async (language: Language) => (await loadIn(language, () => import('./index'))).t

describe('English', () => {
  it('writes numbers as they were written before there were other languages', async () => {
    const t = await words('en')
    expect(t.tasks.of(2.5, 1204)).toBe('2.5 of 1204')
    expect(t.tasks.facts.number(1204)).toBe('1204')
    expect(t.phone.amount(2.5, 1204, 'km')).toBe('2.5 of 1204 km')
  })

  it('shows the title of a refusal, as before', async () => {
    const { shownError, ApiError } = await loadIn('en', () => import('../api/unwrap'))
    expect(shownError(new ApiError(409, 'Task is done', 'Task 3 is done.'))).toBe('Task is done')
  })
})

describe('Dutch', () => {
  it('does not call a due day "today" in another day\'s column', async () => {
    const t = await words('nl')
    expect(t.views.dueThisDay).toBe('deadline deze dag')
    expect(t.views.dueAt('16:00')).toBe('deadline 16:00')
  })

  it('agrees one open task with its verb', async () => {
    const t = await words('nl')
    expect(t.manage.reachMoving('v1', 1)).toContain('De open taak gaat naar')
    expect(t.manage.reachMoving('v1', 3)).toContain('De 3 open taken gaan naar')
  })

  it('words the reach button and the reminder choice as actions and moments', async () => {
    const t = await words('nl')
    expect(t.manage.reach).toBe('Behalen ✓')
    expect(t.form.beforeScheduled).toBe('voor het geplande moment')
  })

  it('writes progress with a decimal comma', async () => {
    const t = await words('nl')
    expect(t.tasks.of(2.5, 1204)).toBe('2,5 van 1.204')
    expect(t.tasks.facts.number(2.5)).toBe('2,5')
    expect(t.phone.amount(2.5, 10, 'km')).toBe('2,5 van 10 km')
    expect(t.phone.target(2.5, '')).toContain('2,5')
  })

  it('shows why a change was refused rather than the English title', async () => {
    const { shownError, ApiError } = await loadIn('nl', () => import('../api/unwrap'))
    expect(shownError(new ApiError(409, 'Task is done', 'Taak 3 is klaar.'))).toBe('Taak 3 is klaar.')
    expect(shownError(new ApiError(500, 'Server error', ''))).toBe('Server error')
  })
})

describe('French', () => {
  it('agrees "open" with one task and with more', async () => {
    const t = await words('fr')
    expect(t.views.openCount('1')).toBe('1 ouverte')
    expect(t.views.openCount('2')).toBe('2 ouvertes')
    expect(t.views.openCount('1+')).toBe('1+ ouvertes')
    expect(t.views.zoomSummary('Maison', '1', '')).toContain('1 ouverte.')
  })

  it('moves one open task without counting it', async () => {
    const t = await words('fr')
    expect(t.manage.reachMoving('v1', 1)).toContain('Sa tâche ouverte passe')
    expect(t.manage.reachMoving('v1', 3)).toContain('Ses 3 tâches ouvertes passent')
  })

  it('matches "every" to the unit after it', async () => {
    const t = await words('fr')
    expect((['minutes', 'hours', 'weeks'] as const).map(t.form.every)).toEqual(['Toutes les', 'Toutes les', 'Toutes les'])
    expect((['days', 'months', 'years'] as const).map(t.form.every)).toEqual(['Tous les', 'Tous les', 'Tous les'])
  })

  it('says what a milestone waits on, that a button marks, and when something is due', async () => {
    const t = await words('fr')
    expect(t.tasks.card.finishWaits('v1', 1)).toBe('⚑ v1 · attend 1 tâche')
    expect(t.tasks.card.finishWaits('v1', 3)).toBe('⚑ v1 · attend 3 tâches')
    expect(t.manage.reach).toBe('Marquer atteint ✓')
    expect(t.views.dueAt('16:00')).toBe('échéance à 16:00')
  })
})

describe('the add switch and group people', () => {
  const texts = async (language: Language) => {
    const t = await words(language)
    return [t.form.addKinds.group, t.form.addKinds.milestone, t.form.whatToAdd, t.form.needsConnection.group, t.phone.addKind.milestone,
      t.phone.addAny, t.phone.groupAdded, t.phone.milestoneAdded, t.changes.addedButNot('anna'), t.changes.couldNotBeDone]
  }

  it('keeps the English words', async () => {
    expect(await texts('en')).toEqual(['Group', 'Milestone', 'What to add', 'Adding a group needs a connection to the server.',
      'Add a milestone', 'Add a task, group or milestone', 'Group added', 'Milestone added', 'The group was added, but not anna:',
      'it could not be done.'])
  })

  it('says them in Dutch and French', async () => {
    expect(await texts('nl')).toEqual(['Groep', 'Mijlpaal', 'Wat toevoegen', 'Voor een nieuwe groep is verbinding met de server nodig.',
      'Mijlpaal toevoegen', 'Taak, groep of mijlpaal toevoegen', 'Groep toegevoegd', 'Mijlpaal toegevoegd',
      'De groep is toegevoegd, maar anna niet:', 'dat is niet gelukt.'])
    expect(await texts('fr')).toEqual(['Groupe', 'Jalon', 'Que faut-il ajouter', 'Ajouter un groupe nécessite une connexion au serveur.',
      'Ajouter un jalon', 'Ajouter une tâche, un groupe ou un jalon', 'Groupe ajouté', 'Jalon ajouté',
      'Le groupe a été ajouté, mais pas anna :', 'cela n’a pas pu se faire.'])
  })
})
