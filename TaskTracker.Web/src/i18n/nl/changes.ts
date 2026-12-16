import type { changes as source } from '../en/changes'

const taken = (count: number) => (count === 1 ? '1 taak' : `${count} taken`)
const is = (count: number) => (count === 1 ? 'is' : 'zijn')
const those = (title: string | null, count: number) => (title === null ? taken(count) : `“${title}”`)
const next = (date: string | null) => (date === null ? 'verplaatst naar de volgende keer' : `volgende deadline ${date}`)
const named = (failed: string, about: (name: string) => string) => (name?: string) => (name === undefined ? failed : about(name))

export const changes: typeof source = {
  addedButNot: (name) => `De groep is toegevoegd, maar ${name} niet:`,
  couldNotBeDone: 'dat is niet gelukt.',
  saving: (count) => `${count} opslaan…`,
  deleting: (count) => `${count} verwijderen…`,
  undoing: (count) => `${count} terugzetten…`,
  undone: 'Ongedaan gemaakt.',
  notPutBack: (count, reason) => `${count} kon${count === 1 ? '' : 'den'} niet worden teruggezet: ${reason}`,

  repeats: (title, date) => `“${title}” herhaalt: ${next(date)}.`,
  completed: (title) => `“${title}” is afgerond.`,
  completedMany: (count) => `${taken(count)} afgerond.`,
  movedTo: (title, status) => `“${title}” verplaatst naar ${status}.`,
  movedMany: (count, status) => `${taken(count)} verplaatst naar ${status}.`,
  someRepeat: (count) => `${count} daarvan ${count === 1 ? 'herhaalt en ging' : 'herhalen en gingen'} naar de volgende datum.`,
  milestoneReached: (name) => `Mijlpaal “${name}” is behaald.`,
  milestonesReached: (count) => `${count} mijlpalen zijn behaald.`,
  keptOpen: (title) => `“${title}” is open gebleven: de mijlpaal heeft nog open taken.`,
  keptOpenMany: (count) => `${count} afrondtaken zijn open gebleven: hun mijlpalen hebben nog open taken.`,
  cannotMove: (count) => `${count} ${count === 1 ? 'kan' : 'kunnen'} daar niet heen.`,
  notChanged: (count, reason) => `${count} ${is(count)} niet gewijzigd: ${reason}`,
  notSavedReason: 'opslaan is niet gelukt.',
  askedWhileSaving: 'Tijdens het opslaan is een andere wijziging gevraagd: doe die opnieuw.',

  skippedLast: (title) => `“${title}” overgeslagen. Dat was de laatste keer, dus de taak is nu Klaar.`,
  skipped: (title, date) => `“${title}” overgeslagen: ${next(date)}.`,
  couldNotSkip: (title) => `Kon “${title}” niet overslaan.`,
  deleted: (name) => `“${name}” is verwijderd.`,
  deletedMany: (count) => `${taken(count)} verwijderd.`,
  keptNotDeleted: (count, reasons) => `${count} ${is(count)} behouden: ${reasons}`,

  clearedPriority: (title, count) => `Prioriteit van ${those(title, count)} gewist.`,
  setPriority: (title, count, priority) => `${those(title, count)} op ${priority} gezet.`,
  removedDue: (title, count) => `Deadline van ${those(title, count)} verwijderd.`,
  nowDue: (title, count, date) => `De deadline van ${those(title, count)} is nu ${date}.`,
  removedPlanned: (title, count) => `Geplande dag van ${those(title, count)} verwijderd.`,
  plannedFor: (title, count, day) => `${those(title, count)} gepland op ${day}.`,
  keepsDate: (count, allDue) => {
    const what = allDue ? 'een deadline' : 'een deadline of opvolgdatum'
    return `${count} ${count === 1 ? 'heeft' : 'hebben'} ${what} en ${count === 1 ? 'blijft' : 'blijven'} daarop staan.`
  },
  finishedLeft: (count) => `${count === 1 ? '1 afgeronde taak is' : `${count} afgeronde taken zijn`} ongewijzigd gelaten.`,
  reordered: (title) => `“${title}” is van plek veranderd.`,
  couldNotReorder: (title) => `Kon “${title}” niet van plek veranderen.`,
  reopenedNotMoved: (status) => `De taak is heropend als Te doen, maar niet teruggezet naar ${status}.`,

  aGroup: 'een groep',
  addedLabel: (names, count) => `${names} toegevoegd aan ${taken(count)}`,
  removedLabel: (name, title) => `${name} verwijderd van ${title}`,
  removedManyLabel: (name, count) => `${name} verwijderd van ${taken(count)}`,

  saved: (name) => `“${name}” is opgeslagen.`,
  unarchived: (name) => `“${name}” is uit het archief gehaald.`,
  archived: (name) => `“${name}” is gearchiveerd. De groep staat bij de groepen onder “Gearchiveerd”.`,
  reached: (name) => `“${name}” is behaald.`,
  movedOpen: (count, target) => `${count === 1 ? '1 open taak' : `${count} open taken`} verplaatst naar “${target}”.`,
  openAgain: (name) => `“${name}” is weer open.`,
  checkOpenTasks: 'Controleer waar de open taken heen gaan en probeer het dan opnieuw.',

  failed: {
    saveGroup: named('Kon de groep niet opslaan.', (name) => `Kon de groep “${name}” niet opslaan.`),
    archiveGroup: named('Kon de groep niet archiveren.', (name) => `Kon de groep “${name}” niet archiveren.`),
    unarchiveGroup: named('Kon de groep niet uit het archief halen.', (name) => `Kon de groep “${name}” niet uit het archief halen.`),
    deleteGroup: named('Kon de groep niet verwijderen.', (name) => `Kon de groep “${name}” niet verwijderen.`),
    saveMilestone: named('Kon de mijlpaal niet opslaan.', (name) => `Kon de mijlpaal “${name}” niet opslaan.`),
    reachMilestone: named('Kon niet als behaald markeren.', (name) => `Kon “${name}” niet als behaald markeren.`),
    deleteMilestone: named('Kon de mijlpaal niet verwijderen.', (name) => `Kon de mijlpaal “${name}” niet verwijderen.`),
    takeBack: named('Kon niet terugdraaien.', (name) => `Kon “${name}” niet terugdraaien.`),
    addTask: named('Kon de taak niet toevoegen.', (name) => `Kon de taak niet toevoegen aan “${name}”.`),
    takeTaskOff: named('Kon de taak niet loskoppelen.', (name) => `Kon de taak niet loskoppelen van “${name}”.`),
  },
  couldNotOpen: (what) => (what === 'group' ? 'Kon de groep niet openen.' : 'Kon de mijlpaal niet openen.'),
  noLongerExists: (what) => (what === 'group' ? 'Deze groep bestaat niet meer.' : 'Deze mijlpaal bestaat niet meer.'),
  openAgainAfterChange: (what) =>
    `${what === 'group' ? 'Deze groep' : 'Deze mijlpaal'} is ergens anders gewijzigd. Sluit het venster en open het opnieuw.`,
  couldNotSetProgress: (name) => `Kon de voortgang van “${name}” niet instellen.`,

  changedElsewhere: 'Het is ergens anders gewijzigd.',
  requestFailed: (status) => `Verzoek mislukt (${status})`,
}
