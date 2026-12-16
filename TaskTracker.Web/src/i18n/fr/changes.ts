import type { changes as source } from '../en/changes'

const taches = (count: number) => `${count} ${count < 2 ? 'tâche' : 'tâches'}`
const those = (title: string | null, count: number) => (title === null ? taches(count) : `« ${title} »`)
const next = (date: string | null) => (date === null ? 'passée à la prochaine fois' : `prochaine échéance ${date}`)
const named = (failed: string, about: (name: string) => string) => (name?: string) => (name === undefined ? failed : about(name))

export const changes: typeof source = {
  addedButNot: (name) => `Le groupe a été ajouté, mais pas ${name} :`,
  couldNotBeDone: 'cela n’a pas pu se faire.',
  saving: (count) => `Enregistrement de ${count}…`,
  deleting: (count) => `Suppression de ${count}…`,
  undoing: (count) => `Annulation de ${count}…`,
  undone: 'Annulé.',
  notPutBack: (count, reason) => `${count} ${count < 2 ? 'n’a pas pu être rétablie' : 'n’ont pas pu être rétablies'} : ${reason}`,

  repeats: (title, date) => `« ${title} » se répète : ${next(date)}.`,
  completed: (title) => `« ${title} » est terminée.`,
  completedMany: (count) => `${taches(count)} ${count < 2 ? 'terminée' : 'terminées'}.`,
  movedTo: (title, status) => `« ${title} » déplacée vers ${status}.`,
  movedMany: (count, status) => `${taches(count)} ${count < 2 ? 'déplacée' : 'déplacées'} vers ${status}.`,
  someRepeat: (count) =>
    `${count} d’entre elles ${count < 2 ? 'se répète et est passée à sa prochaine date' : 'se répètent et sont passées à leur prochaine date'}.`,
  milestoneReached: (name) => `Le jalon « ${name} » est atteint.`,
  milestonesReached: (count) => `${count} jalons sont atteints.`,
  keptOpen: (title) => `« ${title} » est restée ouverte : son jalon a encore des tâches ouvertes.`,
  keptOpenMany: (count) => `${count} tâches finales sont restées ouvertes : leurs jalons ont encore des tâches ouvertes.`,
  cannotMove: (count) => `${count} ${count < 2 ? 'ne peut pas aller' : 'ne peuvent pas aller'} là.`,
  notChanged: (count, reason) => `${count} ${count < 2 ? 'n’a pas été modifiée' : 'n’ont pas été modifiées'} : ${reason}`,
  notSavedReason: 'l’enregistrement a échoué.',
  askedWhileSaving: 'Un autre changement a été demandé pendant l’enregistrement : refaites-le.',

  skippedLast: (title) => `« ${title} » passée. C’était sa dernière fois, elle est donc Terminée.`,
  skipped: (title, date) => `« ${title} » passée : ${next(date)}.`,
  couldNotSkip: (title) => `Impossible de passer « ${title} ».`,
  deleted: (name) => `« ${name} » supprimé.`,
  deletedMany: (count) => `${taches(count)} ${count < 2 ? 'supprimée' : 'supprimées'}.`,
  keptNotDeleted: (count, reasons) => `${count} ${count < 2 ? 'a été conservée' : 'ont été conservées'} : ${reasons}`,

  clearedPriority: (title, count) => `Priorité effacée pour ${those(title, count)}.`,
  setPriority: (title, count, priority) => `${those(title, count)} : priorité réglée sur ${priority}.`,
  removedDue: (title, count) => `Échéance supprimée pour ${those(title, count)}.`,
  nowDue: (title, count, date) => `L’échéance de ${those(title, count)} est maintenant le ${date}.`,
  removedPlanned: (title, count) => `Jour planifié supprimé pour ${those(title, count)}.`,
  plannedFor: (title, count, day) => `${those(title, count)} : planifié pour ${day}.`,
  keepsDate: (count, allDue) => {
    const what = allDue ? 'une échéance' : 'une échéance ou une date de relance'
    return `${count} ${count < 2 ? 'a' : 'ont'} ${what} et ${count < 2 ? 'y reste' : 'y restent'}.`
  },
  finishedLeft: (count) => `${count < 2 ? `${count} tâche terminée n’a pas été modifiée` : `${count} tâches terminées n’ont pas été modifiées`}.`,
  reordered: (title) => `« ${title} » a été déplacée.`,
  couldNotReorder: (title) => `Impossible de déplacer « ${title} ».`,
  reopenedNotMoved: (status) => `La tâche a été rouverte en « À faire », mais pas remise dans « ${status} ».`,

  aGroup: 'un groupe',
  addedLabel: (names, count) => `${names} ajouté à ${taches(count)}`,
  removedLabel: (name, title) => `${name} retiré de ${title}`,
  removedManyLabel: (name, count) => `${name} retiré de ${taches(count)}`,

  saved: (name) => `« ${name} » enregistré.`,
  unarchived: (name) => `« ${name} » est sorti des archives.`,
  archived: (name) => `« ${name} » archivé. Il est sous « Archivés » dans les groupes.`,
  reached: (name) => `« ${name} » atteint.`,
  movedOpen: (count, target) =>
    `${count < 2 ? `${count} tâche ouverte déplacée` : `${count} tâches ouvertes déplacées`} vers « ${target} ».`,
  openAgain: (name) => `« ${name} » est de nouveau ouvert.`,
  checkOpenTasks: 'Vérifiez où vont ses tâches ouvertes, puis réessayez.',

  failed: {
    saveGroup: named('Impossible d’enregistrer le groupe.', (name) => `Impossible d’enregistrer le groupe « ${name} ».`),
    archiveGroup: named('Impossible d’archiver le groupe.', (name) => `Impossible d’archiver le groupe « ${name} ».`),
    unarchiveGroup: named('Impossible de désarchiver le groupe.', (name) => `Impossible de désarchiver le groupe « ${name} ».`),
    deleteGroup: named('Impossible de supprimer le groupe.', (name) => `Impossible de supprimer le groupe « ${name} ».`),
    saveMilestone: named('Impossible d’enregistrer le jalon.', (name) => `Impossible d’enregistrer le jalon « ${name} ».`),
    reachMilestone: named('Impossible de le marquer comme atteint.', (name) => `Impossible de marquer « ${name} » comme atteint.`),
    deleteMilestone: named('Impossible de supprimer le jalon.', (name) => `Impossible de supprimer le jalon « ${name} ».`),
    takeBack: named('Impossible de revenir en arrière.', (name) => `Impossible de revenir en arrière pour « ${name} ».`),
    addTask: named('Impossible d’ajouter la tâche.', (name) => `Impossible d’ajouter la tâche à « ${name} ».`),
    takeTaskOff: named('Impossible de détacher la tâche.', (name) => `Impossible de détacher la tâche de « ${name} ».`),
  },
  couldNotOpen: (what) => (what === 'group' ? 'Impossible d’ouvrir le groupe.' : 'Impossible d’ouvrir le jalon.'),
  noLongerExists: (what) => (what === 'group' ? 'Ce groupe n’existe plus.' : 'Ce jalon n’existe plus.'),
  openAgainAfterChange: (what) =>
    `${what === 'group' ? 'Ce groupe' : 'Ce jalon'} a été modifié ailleurs. Fermez la fenêtre et rouvrez-la.`,
  couldNotSetProgress: (name) => `Impossible de régler l’avancement de « ${name} ».`,

  changedElsewhere: 'Cela a été modifié ailleurs.',
  requestFailed: (status) => `La requête a échoué (${status})`,
}
