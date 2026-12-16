using TaskTracker.Api.Infrastructure;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Localization;

/// <summary>What is wrong with a task, or with what was asked of it.</summary>
public static partial class Messages
{
    // ---- Ids that name nothing, and tasks named in a message ----

    public static string DoNotExist(RefKind kind, IReadOnlyList<int> ids)
    {
        var list = string.Join(", ", ids);
        var one = ids.Count == 1;
        return kind switch
        {
            RefKind.Task => T(
                one ? $"Task {list} does not exist." : $"Tasks {list} do not exist.",
                one ? $"Taak {list} bestaat niet." : $"Taken {list} bestaan niet.",
                one ? $"La tâche {list} n'existe pas." : $"Les tâches {list} n'existent pas."),
            RefKind.Group => T(
                one ? $"Group {list} does not exist." : $"Groups {list} do not exist.",
                one ? $"Groep {list} bestaat niet." : $"Groepen {list} bestaan niet.",
                one ? $"Le groupe {list} n'existe pas." : $"Les groupes {list} n'existent pas."),
            _ => T(
                one ? $"Milestone {list} does not exist." : $"Milestones {list} do not exist.",
                one ? $"Mijlpaal {list} bestaat niet." : $"Mijlpalen {list} bestaan niet.",
                one ? $"Le jalon {list} n'existe pas." : $"Les jalons {list} n'existent pas."),
        };
    }

    public static string ATask(int id) => T($"Task {id}", $"Taak {id}", $"La tâche {id}");

    public static string APrivateTask => T("A private task", "Een privétaak", "Une tâche privée");

    /// <summary>One hidden task in a list of ids.</summary>
    public static string OnePrivateTaskInList => T("a private task", "een privétaak", "une tâche privée");

    public static string PrivateTasksInList(int count) => T($"{count} private tasks", $"{count} privétaken", $"{count} tâches privées");

    // ---- Status moves ----

    public static string TaskIs(int id, StatusType status, string allowed) => T(
        $"Task {id} is {Status(status)}. {allowed}",
        $"Taak {id} heeft de status {Status(status)}. {allowed}",
        $"La tâche {id} a le statut {Status(status)}. {allowed}");

    public static string OnlyStartable => T(
        "Only a Backlog, ToDo, Waiting or InReview task can be started. Reopen a Cancelled task first.",
        "Alleen een taak met status Backlog, Te doen, Wacht of In review kan worden gestart. Heropen een geannuleerde taak eerst.",
        "Seule une tâche Backlog, À faire, En attente ou En revue peut être démarrée. Rouvrez d'abord une tâche annulée.");

    public static string OnlyWaitable => T(
        "Only a Backlog, ToDo, InProgress or InReview task can be set to Waiting. Reopen a Cancelled task first.",
        "Alleen een taak met status Backlog, Te doen, Bezig of In review kan op Wacht worden gezet. Heropen een geannuleerde taak eerst.",
        "Seule une tâche Backlog, À faire, En cours ou En revue peut être mise En attente. Rouvrez d'abord une tâche annulée.");

    public static string OnlyReviewable => T(
        "Only a ToDo, InProgress or Waiting task can be sent for review. Start a Backlog task first, and reopen a Cancelled one.",
        "Alleen een taak met status Te doen, Bezig of Wacht kan ter review worden aangeboden. Start een Backlog-taak eerst en heropen een geannuleerde.",
        "Seule une tâche À faire, En cours ou En attente peut être envoyée en revue. Démarrez d'abord une tâche du Backlog, et rouvrez une tâche annulée.");

    public static string OnlyCancellable => T(
        "Only an open task (Backlog, ToDo, InProgress, Waiting or InReview) can be cancelled.",
        "Alleen een open taak (Backlog, Te doen, Bezig, Wacht of In review) kan worden geannuleerd.",
        "Seule une tâche ouverte (Backlog, À faire, En cours, En attente ou En revue) peut être annulée.");

    public static string OnlyOpenToBacklog => T(
        "Only an open task can be moved to Backlog. Reopen a Cancelled task first.",
        "Alleen een open taak kan naar de Backlog. Heropen een geannuleerde taak eerst.",
        "Seule une tâche ouverte peut aller au Backlog. Rouvrez d'abord une tâche annulée.");

    public static string OnlyReopenable => T(
        "Only a Cancelled, Backlog or Done task can be reopened.",
        "Alleen een taak met status Geannuleerd, Backlog of Klaar kan worden heropend.",
        "Seule une tâche Annulée, Backlog ou Terminée peut être rouverte.");

    public static string DoneIsLocked => T(
        "A Done task is locked: it can't be edited, started, set to Waiting, sent for review or cancelled. Reopen it first (POST /api/tasks/{id}/reopen), " +
        "or follow up on it with a new task whose linkedTaskId is this task's id.",
        "Een taak die Klaar is, is vergrendeld: je kunt haar niet bewerken, starten, op Wacht zetten, ter review aanbieden of annuleren. Heropen haar eerst (POST /api/tasks/{id}/reopen), " +
        "of volg haar op met een nieuwe taak waarvan linkedTaskId het id van deze taak is.",
        "Une tâche Terminée est verrouillée : impossible de la modifier, de la démarrer, de la mettre En attente, de l'envoyer en revue ou de l'annuler. Rouvrez-la d'abord (POST /api/tasks/{id}/reopen), " +
        "ou donnez-lui une suite avec une nouvelle tâche dont linkedTaskId est l'id de celle-ci.");

    // ---- Completing and skipping ----

    public static string NothingToSkip(int id) => T(
        $"Task {id} does not repeat, so there is no occurrence to skip. Complete or cancel it instead.",
        $"Taak {id} herhaalt niet, dus er is geen keer om over te slaan. Rond haar af of annuleer haar.",
        $"La tâche {id} ne se répète pas, il n'y a donc pas d'occurrence à passer. Terminez-la ou annulez-la.");

    public static string NotRepeating(int id) => T(
        $"Task {id} does not repeat, so there is no occurrence to skip.",
        $"Taak {id} herhaalt niet, dus er is geen keer om over te slaan.",
        $"La tâche {id} ne se répète pas, il n'y a donc pas d'occurrence à passer.");

    public static string AlreadyIs(int id, StatusType status) => T(
        $"Task {id} is already {Status(status)}.", $"Taak {id} is al {Status(status)}.", $"La tâche {id} est déjà {Status(status)}.");

    public static string BlockedByOpen(int id, string blockers) => T(
        $"Task {id} is blocked by open tasks: {blockers}.",
        $"Taak {id} is geblokkeerd door open taken: {blockers}.",
        $"La tâche {id} est bloquée par des tâches ouvertes : {blockers}.");

    public static string FinishSubtasksFirst(string subtasks) => T(
        $"Complete or cancel its subtasks first: {subtasks}.",
        $"Rond eerst de subtaken af of annuleer ze: {subtasks}.",
        $"Terminez ou annulez d'abord ses sous-tâches : {subtasks}.");

    public static string HasOpenSubtasks(int id, string subtasks) => T(
        $"Task {id} has open subtasks: {subtasks}.",
        $"Taak {id} heeft open subtaken: {subtasks}.",
        $"La tâche {id} a des sous-tâches ouvertes : {subtasks}.");

    public static string LastOccurrenceHasSubtasks(string subtasks) => T(
        $"This is the last occurrence, so skipping it makes the task Done. Complete or cancel its subtasks first: {subtasks}.",
        $"Dit is de laatste keer, dus door haar over te slaan is de taak Klaar. Rond eerst de subtaken af of annuleer ze: {subtasks}.",
        $"C'est la dernière occurrence : la passer rend la tâche Terminée. Terminez ou annulez d'abord ses sous-tâches : {subtasks}.");

    /// <summary>A milestone by name, for the sentences about a finish task.</summary>
    public static string MilestoneNamed(string name) => T($"milestone '{name}'", $"mijlpaal '{name}'", $"le jalon '{name}'");

    public static string APrivateMilestone => T("a private milestone", "een privémijlpaal", "un jalon privé");

    public static string FinishesOpenMilestone(int id, string milestone, string tasks) => T(
        $"Task {id} finishes {milestone}, which still has open tasks: {tasks}.",
        $"Taak {id} rondt {milestone} af, die nog open taken heeft: {tasks}.",
        $"La tâche {id} achève {milestone}, qui a encore des tâches ouvertes : {tasks}.");

    public static string MoveOpenTasksFirst(string refusal) => T(
        $"{refusal} Send moveOpenTasksTo (the id of the milestone they move to), finish or cancel them, or take them off the milestone first.",
        $"{refusal} Stuur moveOpenTasksTo mee (het id van de mijlpaal waar ze heen gaan), rond ze af of annuleer ze, of haal ze eerst van de mijlpaal.",
        $"{refusal} Envoyez moveOpenTasksTo (l'id du jalon qui les reçoit), terminez-les ou annulez-les, ou retirez-les d'abord du jalon.");

    public static string NothingCompleted(string reasons) => T(
        $"Nothing was completed. {reasons}", $"Er is niets afgerond. {reasons}", $"Rien n'a été terminé. {reasons}");

    public static string WaitsInLoop(int id) => T(
        $"Task {id} is in a loop of tasks in this request that wait for each other (a subtask for its parent, a task for its blocker), or waits for one, so it can't go first.",
        $"Taak {id} zit in een kring van taken in dit verzoek die op elkaar wachten (een subtaak op haar hoofdtaak, een taak op wat haar blokkeert), of wacht op zo'n kring, en kan dus niet eerst.",
        $"La tâche {id} fait partie d'une boucle de tâches de cette requête qui s'attendent mutuellement (une sous-tâche sa tâche parente, une tâche celle qui la bloque), ou en attend une, et ne peut donc pas passer en premier.");

    // ---- Recurrence ----

    public static string NotARecurrence(string rule) => T(
        $"'{rule}' is not a valid recurrence rule.", $"'{rule}' is geen geldige herhaalregel.", $"'{rule}' n'est pas une règle de répétition valide.");

    public static string NoSecondly(string rule) => T(
        $"'{rule}': the shortest repeat is every minute (FREQ=MINUTELY), so SECONDLY is not supported.",
        $"'{rule}': de kortste herhaling is elke minuut (FREQ=MINUTELY), dus SECONDLY wordt niet ondersteund.",
        $"'{rule}' : la répétition la plus courte est chaque minute (FREQ=MINUTELY), SECONDLY n'est donc pas pris en charge.");

    public static string CountAtLeastOne(string rule) => T(
        $"'{rule}': COUNT must be a whole number of at least 1.",
        $"'{rule}': COUNT moet een geheel getal van minstens 1 zijn.",
        $"'{rule}' : COUNT doit être un nombre entier au moins égal à 1.");

    public static string NoDateToRepeat(int id) => T(
        $"Task {id} is recurring but has neither a DueDate nor a ScheduledDate.",
        $"Taak {id} herhaalt, maar heeft geen DueDate en geen ScheduledDate.",
        $"La tâche {id} se répète mais n'a ni DueDate ni ScheduledDate.");

    public static string TooManyOccurrences(string rule, int most) => T(
        $"Task recurrence '{rule}' scanned more than {most} occurrences without finding the next date.",
        $"Bij herhaalregel '{rule}' zijn meer dan {most} keren doorlopen zonder de volgende datum te vinden.",
        $"La règle de répétition '{rule}' a parcouru plus de {most} occurrences sans trouver la prochaine date.");

    public static string RecurrenceTookTooLong(string rule, int milliseconds) => T(
        $"Task recurrence '{rule}' took longer than {milliseconds} ms to find the next date.",
        $"Het zoeken van de volgende datum voor herhaalregel '{rule}' duurde langer dan {milliseconds} ms.",
        $"La recherche de la prochaine date pour la règle '{rule}' a pris plus de {milliseconds} ms.");

    public static string RecurringNeedsDate => T(
        "A recurring task needs a DueDate or a ScheduledDate.",
        "Een herhalende taak heeft een DueDate of een ScheduledDate nodig.",
        "Une tâche répétée a besoin d'une DueDate ou d'une ScheduledDate.");

    // ---- Creating and editing ----

    public static string CreatedInFuture => T("CreatedAt can't be in the future.", "CreatedAt mag niet in de toekomst liggen.", "CreatedAt ne peut pas être dans le futur.");

    public static string CompletedInFuture => T("CompletedAt can't be in the future.", "CompletedAt mag niet in de toekomst liggen.", "CompletedAt ne peut pas être dans le futur.");

    public static string CreatedBeforeCompleted => T(
        "CreatedAt must be on or before CompletedAt: a task can't be completed before it was created.",
        "CreatedAt moet op of vóór CompletedAt liggen: een taak kan niet afgerond zijn voor ze bestond.",
        "CreatedAt doit être antérieur ou égal à CompletedAt : une tâche ne peut pas être terminée avant d'avoir été créée.");

    public static string StartsBlocked(string blockers) => T(
        $"It is blocked by open tasks: {blockers}, so it can't start as InProgress. Create it as ToDo, or finish or cancel its blockers first.",
        $"De taak is geblokkeerd door open taken: {blockers}, dus ze kan niet als InProgress beginnen. Maak haar aan als ToDo, of rond eerst af wat haar blokkeert, of annuleer het.",
        $"Elle est bloquée par des tâches ouvertes : {blockers}, elle ne peut donc pas commencer en InProgress. Créez-la en ToDo, ou terminez ou annulez d'abord ce qui la bloque.");

    public static string CreatedAtStays => T(
        "CreatedAt can't be cleared: every task was created at some point. Leave it out to keep it.",
        "CreatedAt kan niet worden gewist: elke taak is ooit aangemaakt. Laat het weg om het te behouden.",
        "CreatedAt ne peut pas être effacé : toute tâche a été créée un jour. Omettez-le pour le conserver.");

    public static string NeverCompleted(int id) => T(
        $"Task {id} has never been completed, so it can't have a completedAt. Complete it instead.",
        $"Taak {id} is nog nooit afgerond en kan dus geen completedAt hebben. Rond haar af.",
        $"La tâche {id} n'a jamais été terminée, elle ne peut donc pas avoir de completedAt. Terminez-la plutôt.");

    public static string CreatedAfterFirstCompletion(DateTime firstEntry) => T(
        $"CreatedAt must be on or before the first entry of the task's completion log ({firstEntry:yyyy-MM-ddTHH:mm:ss}): a task can't be completed before it was created.",
        $"CreatedAt moet op of vóór de eerste regel in het afrondlogboek van de taak liggen ({firstEntry:yyyy-MM-ddTHH:mm:ss}): een taak kan niet afgerond zijn voor ze bestond.",
        $"CreatedAt doit être antérieur ou égal à la première entrée du journal d'achèvement de la tâche ({firstEntry:yyyy-MM-ddTHH:mm:ss}) : une tâche ne peut pas être terminée avant d'avoir été créée.");

    public static string HasSubtasks => T(
        "Delete or move its subtasks first.", "Verwijder of verplaats eerst de subtaken.", "Supprimez ou déplacez d'abord ses sous-tâches.");

    public static string LinkedFromOthers => T(
        "Other tasks link back to it. Delete those tasks, or remove their link, first.",
        "Andere taken verwijzen ernaar. Verwijder die taken eerst, of haal hun koppeling weg.",
        "D'autres tâches y renvoient. Supprimez d'abord ces tâches ou leur lien.");

    public static string RelativeToItself => T(
        "A task cannot be moved relative to itself.",
        "Een taak kan niet ten opzichte van zichzelf worden verplaatst.",
        "Une tâche ne peut pas être déplacée par rapport à elle-même.");

    public static string NotASibling(int other, int id) => T(
        $"Task {other} is not a sibling of task {id}: it has another parent. Only tasks with the same parent can be ordered against each other.",
        $"Taak {other} staat niet naast taak {id}: ze heeft een andere hoofdtaak. Alleen taken met dezelfde hoofdtaak kunnen onderling worden geordend.",
        $"La tâche {other} n'est pas au même niveau que la tâche {id} : elle a une autre tâche parente. Seules les tâches de même parente peuvent être ordonnées entre elles.");

    public static string LinkedToItself => T(
        "A task cannot be linked to itself.", "Een taak kan niet aan zichzelf worden gekoppeld.", "Une tâche ne peut pas être liée à elle-même.");

    public static string BlockedByItself => T(
        "A task cannot be blocked by itself.", "Een taak kan niet door zichzelf worden geblokkeerd.", "Une tâche ne peut pas se bloquer elle-même.");

    public static string BlockLoop(int other) => T(
        $"Task {other} is blocked by this task (directly or through other tasks), so it can't also block it: that would be a loop.",
        $"Taak {other} wordt (direct of via andere taken) door deze taak geblokkeerd en kan haar dus niet ook blokkeren: dat zou een kring zijn.",
        $"La tâche {other} est bloquée par cette tâche (directement ou via d'autres), elle ne peut donc pas aussi la bloquer : ce serait une boucle.");

    public static string IsBlocked(string blockers) => T(
        $"It is blocked by open tasks: {blockers}. Finish or cancel them first, or take them off its blockedBy list.",
        $"De taak is geblokkeerd door open taken: {blockers}. Rond die eerst af of annuleer ze, of haal ze uit de blockedBy-lijst.",
        $"Elle est bloquée par des tâches ouvertes : {blockers}. Terminez-les ou annulez-les d'abord, ou retirez-les de sa liste blockedBy.");

    public static string OwnParent => T(
        "A task cannot be its own parent.", "Een taak kan niet haar eigen hoofdtaak zijn.", "Une tâche ne peut pas être sa propre tâche parente.");

    public static string ParentLoop => T(
        "That task is one of this task's own subtasks, which would create a loop.",
        "Die taak is een van de subtaken van deze taak; dat zou een kring geven.",
        "Cette tâche est l'une des sous-tâches de celle-ci, ce qui créerait une boucle.");

    public static string SubtasksTooDeep => T("Subtasks are nested too deeply.", "Subtaken zijn te diep genest.", "Les sous-tâches sont imbriquées trop profondément.");

    public static string ParentIsDone(string task) => T(
        $"{task} is Done, so it can't take new open subtasks.",
        $"{task} is Klaar en kan dus geen nieuwe open subtaken krijgen.",
        $"{task} est Terminée et ne peut donc pas recevoir de nouvelles sous-tâches ouvertes.");

    public static string AncestorIsDone(string task) => T(
        $"{task}, above this task, is Done, so it can't take on open work. Reopen it first.",
        $"{task}, boven deze taak, is Klaar en kan dus geen open werk krijgen. Heropen die eerst.",
        $"{task}, au-dessus de celle-ci, est Terminée et ne peut donc pas recevoir de travail ouvert. Rouvrez-la d'abord.");

    // ---- The rules of a request's fields ----

    public static string TooLongTrimmed(string field, int most) => T(
        $"The {field} field can be at most {most} characters (after trimming spaces).",
        $"Het veld {field} mag maximaal {most} tekens lang zijn (zonder spaties aan begin en eind).",
        $"Le champ {field} ne doit pas dépasser {most} caractères (sans les espaces au début et à la fin).");

    public static string NoteBodyRequired => T(
        "The Body field is required and cannot be empty.",
        "Het veld Body is verplicht en mag niet leeg zijn.",
        "Le champ Body est obligatoire et ne peut pas être vide.");

    public static string SendOneId => T("Send at least one task id.", "Stuur minstens één taak-id mee.", "Envoyez au moins un id de tâche.");

    public static string TooManyToComplete(int most) => T(
        $"At most {most} tasks can be completed at once.",
        $"Er kunnen maximaal {most} taken tegelijk worden afgerond.",
        $"Au maximum {most} tâches peuvent être terminées à la fois.");

    public static string BlankCopyTitle => T(
        "Title can't be blank: leave it out to keep the template's title.",
        "Title mag niet leeg zijn: laat het weg om de titel van het sjabloon te houden.",
        "Title ne peut pas être vide : omettez-le pour garder le titre du modèle.");

    public static string RepeatingNotDone => T(
        "A repeating task can't be created as Done: its series hasn't run. Create it without recurrence, or create it open and complete it.",
        "Een herhalende taak kan niet als Done worden aangemaakt: de reeks is niet gelopen. Maak haar zonder herhaling aan, of maak haar open aan en rond haar af.",
        "Une tâche répétée ne peut pas être créée en Done : sa série n'a pas eu lieu. Créez-la sans répétition, ou créez-la ouverte puis terminez-la.");

    public static string CompletedAtOnlyDone(StatusType status) => T(
        $"CompletedAt can only be set on a task created as Done, and this one would be {status}.",
        $"CompletedAt kan alleen bij een taak die als Done wordt aangemaakt, en deze zou {status} zijn.",
        $"CompletedAt n'est possible que pour une tâche créée en Done, or celle-ci serait {status}.");

    public static string CreateAsWaiting => T(
        "Create it with status Waiting to give it a wait.",
        "Maak haar aan met status Waiting om haar te laten wachten.",
        "Créez-la avec le statut Waiting pour la mettre en attente.");

    public static string SetStatusWaiting => T(
        "Set status to Waiting in the same request, or use POST /api/tasks/{id}/wait.",
        "Zet status in hetzelfde verzoek op Waiting, of gebruik POST /api/tasks/{id}/wait.",
        "Mettez status à Waiting dans la même requête, ou utilisez POST /api/tasks/{id}/wait.");

    public static string OnlyOnWaiting(string field, StatusType status, string howToWait) => T(
        $"{field} can only be set on a Waiting task, and this one would be {status}. {howToWait}",
        $"{field} kan alleen bij een taak met status Waiting, en deze zou {status} zijn. {howToWait}",
        $"{field} n'est possible que pour une tâche Waiting, or celle-ci serait {status}. {howToWait}");

    public static string TooManyTags(int most) => T(
        $"A task can have at most {most} tags.", $"Een taak kan maximaal {most} labels hebben.", $"Une tâche peut avoir au maximum {most} étiquettes.");

    public static string TagRule(int most) => T(
        $"Tags must be non-empty and at most {most} characters.",
        $"Labels mogen niet leeg zijn en maximaal {most} tekens lang.",
        $"Les étiquettes ne doivent pas être vides ni dépasser {most} caractères.");

    public static string ProgressNegative => T("Progress can't be negative.", "Progress mag niet negatief zijn.", "Progress ne peut pas être négatif.");

    public static string ProgressAtMost(decimal most) => T(
        $"Progress can be at most {most}.", $"Progress mag maximaal {most} zijn.", $"Progress ne peut pas dépasser {most}.");

    public static string TargetAboveZero => T(
        "ProgressTarget must be greater than 0 (it is kept to 4 decimal places). Leave it out for a plain counter.",
        "ProgressTarget moet groter zijn dan 0 (er worden 4 decimalen bewaard). Laat het weg voor een gewone teller.",
        "ProgressTarget doit être supérieur à 0 (4 décimales sont conservées). Omettez-le pour un simple compteur.");

    public static string TargetAtMost(decimal most) => T(
        $"ProgressTarget can be at most {most}.", $"ProgressTarget mag maximaal {most} zijn.", $"ProgressTarget ne peut pas dépasser {most}.");

    public static string UnitNeedsProgress => T(
        "ProgressUnit needs a progress or a progressTarget to measure. Send one of them with it, or leave the unit out.",
        "ProgressUnit heeft een progress of een progressTarget nodig om te meten. Stuur een van beide mee, of laat de eenheid weg.",
        "ProgressUnit a besoin d'un progress ou d'un progressTarget à mesurer. Envoyez l'un des deux avec, ou omettez l'unité.");

    public static string LatitudeRange => T("Latitude must be between -90 and 90.", "Latitude moet tussen -90 en 90 liggen.", "Latitude doit être compris entre -90 et 90.");

    public static string LongitudeRange => T("Longitude must be between -180 and 180.", "Longitude moet tussen -180 en 180 liggen.", "Longitude doit être compris entre -180 et 180.");

    public static string CoordinatesTogether => T(
        "Latitude and Longitude come together: send both or neither.",
        "Latitude en Longitude horen bij elkaar: stuur beide mee of geen van beide.",
        "Latitude et Longitude vont ensemble : envoyez les deux ou aucun.");

    public static string TooManyGroups(int most) => T(
        $"A task can be in at most {most} groups.", $"Een taak kan in maximaal {most} groepen zitten.", $"Une tâche peut être dans {most} groupes au maximum.");

    public static string TooManyBlockers(int most) => T(
        $"A task can be blocked by at most {most} tasks.",
        $"Een taak kan door maximaal {most} taken worden geblokkeerd.",
        $"Une tâche peut être bloquée par {most} tâches au maximum.");

    public static string TitleStays => T(
        "Title can't be cleared. Leave it out to keep the current title.",
        "Title kan niet worden gewist. Laat het weg om de huidige titel te houden.",
        "Title ne peut pas être effacé. Omettez-le pour garder le titre actuel.");

    public static string StatusStays => T(
        "Status can't be cleared. Leave it out to keep the current status.",
        "Status kan niet worden gewist. Laat het weg om de huidige status te houden.",
        "Status ne peut pas être effacé. Omettez-le pour garder le statut actuel.");

    public static string CompleteWithPost => T(
        "Use POST /api/tasks/{id}/complete to complete a task.",
        "Gebruik POST /api/tasks/{id}/complete om een taak af te ronden.",
        "Utilisez POST /api/tasks/{id}/complete pour terminer une tâche.");

    public static string OnlyOneMoveTarget => T(
        "Send only one of before, after or position.",
        "Stuur maar één van before, after of position mee.",
        "N'envoyez qu'un seul des champs before, after ou position.");

    public static string TooManyLinks(int most) => T(
        $"At most {most} links are allowed.", $"Er zijn maximaal {most} links toegestaan.", $"Au maximum {most} liens sont autorisés.");

    public static string LinkIsNull(int index) => T($"Link {index} is null.", $"Link {index} is leeg (null).", $"Le lien {index} est null.");

    public static string LinkUrl(int index, string problem) => T($"Link {index}: url {problem}", $"Link {index}: url {problem}", $"Lien {index} : url {problem}");

    public static string LinkThumbnail(int index, string problem) => T(
        $"Link {index}: thumbnailUrl {problem}", $"Link {index}: thumbnailUrl {problem}", $"Lien {index} : thumbnailUrl {problem}");

    public static string LinkLabelTooLong(int index, int most) => T(
        $"Link {index}: label must be at most {most} characters.",
        $"Link {index}: label mag maximaal {most} tekens lang zijn.",
        $"Lien {index} : label ne doit pas dépasser {most} caractères.");

    public static string UrlRequired => T("is required.", "is verplicht.", "est obligatoire.");

    public static string UrlTooLong(int most) => T(
        $"must be at most {most} characters.", $"mag maximaal {most} tekens lang zijn.", $"ne doit pas dépasser {most} caractères.");

    public static string UrlNotHttp => T(
        "must be an absolute http or https URL.", "moet een volledige http- of https-URL zijn.", "doit être une URL http ou https absolue.");

    public static string ReminderIsNull(int index) => T($"Reminder {index} is null.", $"Herinnering {index} is leeg (null).", $"Le rappel {index} est null.");

    public static string ReminderNeedsMinutes(int index) => T(
        $"Reminder {index}: minutesBefore is required.", $"Herinnering {index}: minutesBefore is verplicht.", $"Rappel {index} : minutesBefore est obligatoire.");

    public static string ReminderMinutesRange(int index, int most) => T(
        $"Reminder {index}: minutesBefore must be from 0 to {most} (one year).",
        $"Herinnering {index}: minutesBefore moet van 0 tot {most} zijn (een jaar).",
        $"Rappel {index} : minutesBefore doit aller de 0 à {most} (un an).");

    public static string ReminderOf(int index) => T(
        $"Reminder {index}: of must be Due or Scheduled.",
        $"Herinnering {index}: of moet Due of Scheduled zijn.",
        $"Rappel {index} : of doit être Due ou Scheduled.");

    public static string TooManyReminders(int most) => T(
        $"A task can have at most {most} reminders.",
        $"Een taak kan maximaal {most} herinneringen hebben.",
        $"Une tâche peut avoir au maximum {most} rappels.");
}
