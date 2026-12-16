namespace TaskTracker.Api.Localization;

/// <summary>Copying a task and importing tasks, for those who call the API themselves.</summary>
public static partial class Messages
{
    // ---- Copying ----

    public static string CopyTooLarge(int most) => T(
        $"A copy can create at most {most} tasks, counting the task itself and its subtasks at every level (Cancelled subtasks are not copied); this tree has more. Copy a smaller part of it, or send includeSubtasks: false.",
        $"Een kopie kan maximaal {most} taken aanmaken, de taak zelf en haar subtaken op elk niveau meegeteld (geannuleerde subtaken worden niet gekopieerd); deze boom heeft er meer. Kopieer een kleiner deel, of stuur includeSubtasks: false.",
        $"Une copie peut créer au maximum {most} tâches, la tâche elle-même et ses sous-tâches de tous niveaux comprises (les sous-tâches annulées ne sont pas copiées) ; cet arbre en a davantage. Copiez-en une partie plus petite, ou envoyez includeSubtasks: false.");

    public static string ShiftOutOfRange(double days) => T(
        FormattableString.Invariant($"Moving the dates by {days} days would take some of them, or the UNTIL of a recurrence, out of range."),
        FormattableString.Invariant($"De datums {days} dagen verschuiven zou sommige ervan, of de UNTIL van een herhaling, buiten het bereik brengen."),
        FormattableString.Invariant($"Déplacer les dates de {days} jours en ferait sortir certaines, ou le UNTIL d'une répétition, des limites."));

    public static string MilestoneNeedsTargetDate(int id) => T(
        $"Milestone {id} has no targetDate, so the dates of the copy have nothing to move to. Send anchorDate, or give the milestone a targetDate first.",
        $"Mijlpaal {id} heeft geen targetDate, dus de datums van de kopie hebben niets om naartoe te schuiven. Stuur anchorDate mee, of geef de mijlpaal eerst een targetDate.",
        $"Le jalon {id} n'a pas de targetDate, les dates de la copie n'ont donc pas de repère. Envoyez anchorDate, ou donnez d'abord une targetDate au jalon.");

    public static string NoAnchor(int id) => T(
        $"Task {id} has no anchor to move the dates from: it has no milestone with a targetDate, no dueDate and no scheduledDate. Give it one (its subtasks' dates move by the same amount), or copy without anchorDate and milestoneId to keep the dates as they are.",
        $"Taak {id} heeft geen ankerpunt om de datums vanaf te verschuiven: geen mijlpaal met targetDate, geen dueDate en geen scheduledDate. Geef haar er een (de datums van de subtaken schuiven evenveel mee), of kopieer zonder anchorDate en milestoneId om de datums te houden.",
        $"La tâche {id} n'a pas de point d'ancrage pour déplacer les dates : ni jalon avec targetDate, ni dueDate, ni scheduledDate. Donnez-lui-en un (les dates de ses sous-tâches bougent d'autant), ou copiez sans anchorDate ni milestoneId pour garder les dates.");

    // ---- Importing ----

    public static string SendOneTask => T("Send at least one task.", "Stuur minstens één taak mee.", "Envoyez au moins une tâche.");

    public static string ImportTooLarge(int most, int count) => T(
        $"An import can create at most {most} tasks, counting subtasks at every level; this one has {count}.",
        $"Een import kan maximaal {most} taken aanmaken, subtaken op elk niveau meegeteld; deze heeft er {count}.",
        $"Un import peut créer au maximum {most} tâches, sous-tâches de tous niveaux comprises ; celui-ci en a {count}.");

    public static string TaskIsNull => T("A task can't be null.", "Een taak mag niet null zijn.", "Une tâche ne peut pas être null.");

    public static string NestingAtMost(int levels) => T(
        $"Subtasks can nest at most {levels} levels below a top-level task.",
        $"Subtaken kunnen maximaal {levels} niveaus onder een hoofdtaak genest worden.",
        $"Les sous-tâches peuvent s'imbriquer sur {levels} niveaux au maximum sous une tâche de premier niveau.");

    public static string UnderDoneTask(string path, string status) => T(
        $"{path}, above this task, is Done, so this task can't be {status}: a Done task can't have open work. Make it Done or Cancelled, or the task above it open.",
        $"{path}, boven deze taak, is Done, dus deze taak kan niet {status} zijn: een taak die Done is kan geen open werk hebben. Maak haar Done of Cancelled, of de taak erboven open.",
        $"{path}, au-dessus de cette tâche, est Done, celle-ci ne peut donc pas être {status} : une tâche Done ne peut pas avoir de travail ouvert. Mettez-la en Done ou Cancelled, ou ouvrez la tâche du dessus.");

    public static string TooManyNotes(int most) => T(
        $"A task of an import can have at most {most} notes.",
        $"Een taak in een import kan maximaal {most} notities hebben.",
        $"Une tâche d'un import peut avoir au maximum {most} notes.");

    public static string NoteIsNull => T("A note can't be null.", "Een notitie mag niet null zijn.", "Une note ne peut pas être null.");

    public static string NoteInFuture => T(
        "A note's createdAt can't be in the future.",
        "De createdAt van een notitie mag niet in de toekomst liggen.",
        "Le createdAt d'une note ne peut pas être dans le futur.");

    public static string EmptyKey => T(
        "A key can't be empty: leave it out instead.", "Een key mag niet leeg zijn: laat hem dan weg.", "Une clé ne peut pas être vide : omettez-la.");

    public static string KeyTooLong(int most) => T(
        $"A key can be at most {most} characters.", $"Een key mag maximaal {most} tekens lang zijn.", $"Une clé ne doit pas dépasser {most} caractères.");

    public static string KeyUsedTwice(string key, string path) => T(
        $"The key '{key}' is already the key of {path}: each key can be used once in an import.",
        $"De key '{key}' is al de key van {path}: elke key kan één keer in een import voorkomen.",
        $"La clé '{key}' est déjà celle de {path} : chaque clé ne peut servir qu'une fois dans un import.");

    public static string EmptyBlockerKey => T(
        "A key in blockedBy can't be empty.", "Een key in blockedBy mag niet leeg zijn.", "Une clé dans blockedBy ne peut pas être vide.");

    public static string NoSuchKey(string key) => T(
        $"No task of this import has the key '{key}'.",
        $"Geen enkele taak in deze import heeft de key '{key}'.",
        $"Aucune tâche de cet import n'a la clé '{key}'.");

    public static string ImportBlockLoop => T(
        "It is in a loop of tasks of this import that block each other (or is blocked by a task in one): none of them could ever be started.",
        "De taak zit in een kring van taken uit deze import die elkaar blokkeren (of wordt door zo'n taak geblokkeerd): geen ervan zou ooit kunnen starten.",
        "Elle fait partie d'une boucle de tâches de cet import qui se bloquent mutuellement (ou est bloquée par l'une d'elles) : aucune ne pourrait jamais commencer.");

    // ---- Names of groups and milestones in an import ----

    public static string EmptyGroupName => T("A group name can't be empty.", "Een groepsnaam mag niet leeg zijn.", "Un nom de groupe ne peut pas être vide.");

    public static string EmptyMilestoneName => T(
        "A milestone name can't be empty.", "Een mijlpaalnaam mag niet leeg zijn.", "Un nom de jalon ne peut pas être vide.");

    public static string SlashGroupName(string name) => T(
        $"Group '{name}' can't be named in an import: a group with exactly that name exists, but an import reads '/' as the separator of a path. " +
        "Rename the group (a group name can't contain '/'), or put the tasks in it afterwards with PUT /api/tasks/{id}/groups.",
        $"Groep '{name}' kan niet in een import worden genoemd: er bestaat een groep met precies die naam, maar een import leest '/' als scheiding in een pad. " +
        "Hernoem de groep (een groepsnaam mag geen '/' bevatten), of zet de taken er achteraf in met PUT /api/tasks/{id}/groups.",
        $"Le groupe '{name}' ne peut pas être nommé dans un import : un groupe porte exactement ce nom, mais un import lit '/' comme séparateur de chemin. " +
        "Renommez le groupe (un nom de groupe ne peut pas contenir '/'), ou ajoutez-y les tâches ensuite avec PUT /api/tasks/{id}/groups.");

    public static string SlashMilestoneName(string name) => T(
        $"Milestone '{name}' can't be named in an import: a milestone with exactly that name exists, but an import reads '/' as the separator of Group/name. " +
        "Rename the milestone (a milestone name can't contain '/'), or aim the tasks at it afterwards with PUT /api/tasks/{id}/milestone.",
        $"Mijlpaal '{name}' kan niet in een import worden genoemd: er bestaat een mijlpaal met precies die naam, maar een import leest '/' als scheiding in Groep/naam. " +
        "Hernoem de mijlpaal (een mijlpaalnaam mag geen '/' bevatten), of koppel de taken er achteraf aan met PUT /api/tasks/{id}/milestone.",
        $"Le jalon '{name}' ne peut pas être nommé dans un import : un jalon porte exactement ce nom, mais un import lit '/' comme séparateur de Groupe/nom. " +
        "Renommez le jalon (un nom de jalon ne peut pas contenir '/'), ou rattachez-y les tâches ensuite avec PUT /api/tasks/{id}/milestone.");

    public static string BadMilestoneName(string name) => T(
        $"'{name}' is not a valid milestone name: write it as name, or Group/name.",
        $"'{name}' is geen geldige mijlpaalnaam: schrijf hem als naam, of Groep/naam.",
        $"'{name}' n'est pas un nom de jalon valide : écrivez-le sous la forme nom, ou Groupe/nom.");

    public static string InMilestoneName(string name, string problem) => T(
        $"Milestone '{name}': {problem}", $"Mijlpaal '{name}': {problem}", $"Jalon '{name}' : {problem}");

    public static string GroupHasNoMilestone(string group, string milestone) => T(
        $"Group '{group}' has no milestone '{milestone}'.",
        $"Groep '{group}' heeft geen mijlpaal '{milestone}'.",
        $"Le groupe '{group}' n'a pas de jalon '{milestone}'.");

    public static string AmbiguousGroup(string name, string matches) => T(
        $"Group '{name}' is ambiguous: it matches {matches}. Name it by its path.",
        $"Groep '{name}' is niet eenduidig: ze komt overeen met {matches}. Noem haar met haar pad.",
        $"Le groupe '{name}' est ambigu : il correspond à {matches}. Désignez-le par son chemin.");

    public static string NoSuchGroup(string name) => T(
        $"Group '{name}' does not exist.", $"Groep '{name}' bestaat niet.", $"Le groupe '{name}' n'existe pas.");

    public static string BadGroupPath(string path) => T(
        $"'{path}' is not a valid group path: every part between the slashes needs a name.",
        $"'{path}' is geen geldig groepspad: elk deel tussen de schuine strepen heeft een naam nodig.",
        $"'{path}' n'est pas un chemin de groupes valide : chaque partie entre les barres obliques doit avoir un nom.");

    public static string NoTopGroup(string path, string top) => T(
        $"Group path '{path}' does not exist: there is no top-level group '{top}'.",
        $"Groepspad '{path}' bestaat niet: er is geen hoofdgroep '{top}'.",
        $"Le chemin de groupes '{path}' n'existe pas : il n'y a pas de groupe principal '{top}'.");

    public static string NoSubgroup(string path, string parent, string child) => T(
        $"Group path '{path}' does not exist: '{parent}' has no subgroup '{child}'.",
        $"Groepspad '{path}' bestaat niet: '{parent}' heeft geen subgroep '{child}'.",
        $"Le chemin de groupes '{path}' n'existe pas : '{parent}' n'a pas de sous-groupe '{child}'.");

    public static string AmbiguousMilestone(string name, string matches) => T(
        $"Milestone '{name}' is ambiguous: it matches {matches}. Put its group in front, e.g. Group/{name}.",
        $"Mijlpaal '{name}' is niet eenduidig: ze komt overeen met {matches}. Zet de groep ervoor, bijv. Groep/{name}.",
        $"Le jalon '{name}' est ambigu : il correspond à {matches}. Mettez son groupe devant, p. ex. Groupe/{name}.");

    public static string NoSuchMilestone(string name) => T(
        $"Milestone '{name}' does not exist.", $"Mijlpaal '{name}' bestaat niet.", $"Le jalon '{name}' n'existe pas.");

    /// <summary><paramref name="problem"/> says what is missing; this says how to have it made.</summary>
    public static string SendCreateMissing(string problem) => T(
        $"{problem} Send createMissing: true to create it.",
        $"{problem} Stuur createMissing: true mee om het aan te maken.",
        $"{problem} Envoyez createMissing: true pour le créer.");

    public static string MilestoneNameTooLong(int most, string name) => T(
        $"Milestone names can be at most {most} characters, so '{name}' can't be created.",
        $"Mijlpaalnamen mogen maximaal {most} tekens lang zijn, dus '{name}' kan niet worden aangemaakt.",
        $"Les noms de jalon ne doivent pas dépasser {most} caractères, '{name}' ne peut donc pas être créé.");

    public static string GroupNameTooLong(int most, string name) => T(
        $"Group names can be at most {most} characters, so '{name}' can't be created.",
        $"Groepsnamen mogen maximaal {most} tekens lang zijn, dus '{name}' kan niet worden aangemaakt.",
        $"Les noms de groupe ne doivent pas dépasser {most} caractères, '{name}' ne peut donc pas être créé.");

    public static string WithoutGroup(string milestone) => T($"{milestone} (no group)", $"{milestone} (geen groep)", $"{milestone} (sans groupe)");
}
