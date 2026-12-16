namespace TaskTracker.Api.Localization;

/// <summary>Groups, milestones and shared projects.</summary>
public static partial class Messages
{
    // ---- Groups ----

    public static string ColorFormat => T(
        "Color must look like #rrggbb, e.g. #3366cc.",
        "Color moet eruitzien als #rrggbb, bijv. #3366cc.",
        "Color doit avoir la forme #rrggbb, p. ex. #3366cc.");

    /// <summary><paramref name="what"/> is "group" or "milestone".</summary>
    public static string NoSlashInName(string what, char separator) => T(
        $"A {what} name can't contain '{separator}', because an import reads it as the separator in a group path (coding/TaskTracker) or in Group/name for a milestone.",
        $"De naam van een {(what == "group" ? "groep" : "mijlpaal")} mag geen '{separator}' bevatten, want een import leest dat als scheiding in een groepspad (coding/TaskTracker) of in Groep/naam voor een mijlpaal.",
        $"Le nom d'un {(what == "group" ? "groupe" : "jalon")} ne peut pas contenir '{separator}', car un import le lit comme séparateur dans un chemin de groupes (coding/TaskTracker) ou dans Groupe/nom pour un jalon.");

    public static string HasSubgroups => T(
        "Delete or move its subgroups first, or archive the group instead.",
        "Verwijder of verplaats eerst de subgroepen, of archiveer de groep.",
        "Supprimez ou déplacez d'abord ses sous-groupes, ou archivez le groupe.");

    public static string GroupHasTasks => T(
        "Take its tasks out of the group first, or archive the group instead.",
        "Haal eerst de taken uit de groep, of archiveer de groep.",
        "Retirez d'abord ses tâches du groupe, ou archivez le groupe.");

    public static string GroupHasMilestones => T(
        "Delete its milestones, or move them to another group, first, or archive the group instead.",
        "Verwijder eerst de mijlpalen of verplaats ze naar een andere groep, of archiveer de groep.",
        "Supprimez d'abord ses jalons ou déplacez-les dans un autre groupe, ou archivez le groupe.");

    public static string GroupNameUsed(string name) => T(
        $"A group called \"{name}\" already exists under the same parent.",
        $"Er bestaat al een groep \"{name}\" onder dezelfde bovenliggende groep.",
        $"Un groupe nommé \"{name}\" existe déjà sous le même parent.");

    public static string GroupOwnParent => T(
        "A group cannot be its own parent.", "Een groep kan niet haar eigen bovenliggende groep zijn.", "Un groupe ne peut pas être son propre parent.");

    public static string GroupParentLoop => T(
        "That group is one of this group's own subgroups, which would create a loop.",
        "Die groep is een van de subgroepen van deze groep; dat zou een kring geven.",
        "Ce groupe est l'un des sous-groupes de celui-ci, ce qui créerait une boucle.");

    public static string GroupsTooDeep => T("Groups are nested too deeply.", "Groepen zijn te diep genest.", "Les groupes sont imbriqués trop profondément.");

    // ---- Milestones ----

    public static string ReachByFinishTask(int id, int task) => T(
        $"Milestone {id} is reached by completing its finish task, task {task}: POST /api/tasks/{task}/complete (with moveOpenTasksTo when other tasks of the milestone are still open).",
        $"Mijlpaal {id} wordt behaald door haar afrondtaak af te ronden, taak {task}: POST /api/tasks/{task}/complete (met moveOpenTasksTo als andere taken van de mijlpaal nog open zijn).",
        $"Le jalon {id} est atteint en terminant sa tâche finale, la tâche {task} : POST /api/tasks/{task}/complete (avec moveOpenTasksTo si d'autres tâches du jalon sont encore ouvertes).");

    public static string ReachByPrivateFinishTask(int id) => T(
        $"Milestone {id} is reached by completing its finish task, which is private: ask the project's owner.",
        $"Mijlpaal {id} wordt behaald door haar afrondtaak af te ronden, en die is privé: vraag het de eigenaar van het project.",
        $"Le jalon {id} est atteint en terminant sa tâche finale, qui est privée : demandez au propriétaire du projet.");

    public static string PrivateTasksStillOpen(int id) => T(
        $"Milestone {id} has open private tasks, so only the project's owner can reach it.",
        $"Mijlpaal {id} heeft open privétaken, dus alleen de eigenaar van het project kan haar als behaald markeren.",
        $"Le jalon {id} a des tâches privées ouvertes, seul le propriétaire du projet peut donc le marquer comme atteint.");

    public static string NoNextMilestone(int id, int open) => T(
        $"Milestone {id} still has {open} open task(s) and there is no next milestone to move them to. Pass moveOpenTasksTo (the id of the milestone to move them to) in the body, or create another milestone first.",
        $"Mijlpaal {id} heeft nog {open} open {(open == 1 ? "taak" : "taken")} en er is geen volgende mijlpaal om ze naartoe te verplaatsen. Geef moveOpenTasksTo (het id van die mijlpaal) mee in de body, of maak eerst een andere mijlpaal aan.",
        $"Le jalon {id} a encore {open} {(open < 2 ? "tâche ouverte" : "tâches ouvertes")} et il n'y a pas de jalon suivant pour les recevoir. Indiquez moveOpenTasksTo (l'id de ce jalon) dans le corps, ou créez d'abord un autre jalon.");

    public static string ChangedWhileReaching(int target, int id) => T(
        $"Milestone {target} changed while milestone {id} was being reached. Try again.",
        $"Mijlpaal {target} is gewijzigd terwijl mijlpaal {id} als behaald werd gemarkeerd. Probeer het opnieuw.",
        $"Le jalon {target} a changé pendant que le jalon {id} était marqué comme atteint. Réessayez.");

    public static string MilestoneHasTasks => T(
        "Move its tasks to another milestone, or take them off it, first.",
        "Verplaats eerst de taken naar een andere mijlpaal, of haal ze eraf.",
        "Déplacez d'abord ses tâches vers un autre jalon, ou retirez-les.");

    public static string ReachWithPost => T(
        "A milestone is reached with POST /api/milestones/{id}/reach. Use Planned or Active here.",
        "Een mijlpaal wordt als behaald gemarkeerd met POST /api/milestones/{id}/reach. Gebruik hier Planned of Active.",
        "Un jalon est marqué comme atteint avec POST /api/milestones/{id}/reach. Utilisez ici Planned ou Active.");

    public static string FinishTaskElsewhere(int task) => T(
        $"Task {task} does not point at this milestone. Give it this milestone first.",
        $"Taak {task} hoort niet bij deze mijlpaal. Geef haar eerst deze mijlpaal.",
        $"La tâche {task} n'est pas rattachée à ce jalon. Donnez-lui d'abord ce jalon.");

    public static string FinishTaskCancelled(int task) => T(
        $"Task {task} is Cancelled, so it can't finish the milestone.",
        $"Taak {task} is geannuleerd en kan de mijlpaal dus niet afronden.",
        $"La tâche {task} est annulée et ne peut donc pas achever le jalon.");

    public static string FinishTaskRepeats(int task) => T(
        $"Task {task} repeats, so completing it never makes it Done. Pick a task that doesn't repeat.",
        $"Taak {task} herhaalt, dus afronden maakt haar nooit Klaar. Kies een taak die niet herhaalt.",
        $"La tâche {task} se répète, la terminer ne la rend donc jamais Terminée. Choisissez une tâche qui ne se répète pas.");

    public static string MilestoneNameUsed(string name) => T(
        $"A milestone called \"{name}\" already exists in the same group.",
        $"Er bestaat al een mijlpaal \"{name}\" in dezelfde groep.",
        $"Un jalon nommé \"{name}\" existe déjà dans le même groupe.");

    public static string MoveToSameMilestone => T(
        "A milestone's open tasks cannot be moved to the milestone itself.",
        "De open taken van een mijlpaal kunnen niet naar die mijlpaal zelf worden verplaatst.",
        "Les tâches ouvertes d'un jalon ne peuvent pas être déplacées vers ce même jalon.");

    public static string AlreadyReached(int id) => T(
        $"Milestone {id} is already Reached, so it can't take open tasks.",
        $"Mijlpaal {id} is al behaald en kan dus geen open taken krijgen.",
        $"Le jalon {id} est déjà atteint et ne peut donc pas recevoir de tâches ouvertes.");

    public static string MoveOffOwnMilestone => T(
        "The open tasks can't be moved to the milestone they are on.",
        "De open taken kunnen niet naar de mijlpaal waar ze al op staan.",
        "Les tâches ouvertes ne peuvent pas être déplacées vers le jalon où elles sont déjà.");

    // ---- Sharing ----

    public static string OnlyOwnerOrCoOwnerAdd => T(
        "Only the project's owner or a co-owner may add people.",
        "Alleen de eigenaar of een mede-eigenaar van het project mag mensen toevoegen.",
        "Seul le propriétaire ou un copropriétaire du projet peut ajouter des personnes.");

    public static string ChooseUsernameFirst => T(
        "Choose a username first. The people you share with see it instead of your email.",
        "Kies eerst een gebruikersnaam. De mensen met wie je deelt zien die in plaats van je e-mailadres.",
        "Choisissez d'abord un nom d'utilisateur. Les personnes avec qui vous partagez le voient à la place de votre adresse e-mail.");

    public static string NobodyHasUsername(string name) => T(
        $"Nobody has the username {name}.", $"Niemand heeft de gebruikersnaam {name}.", $"Personne n'a le nom d'utilisateur {name}.");

    public static string ThatIsYou => T("That is you.", "Dat ben je zelf.", "C'est vous.");

    public static string OwnsThisProject(string name) => T(
        $"{name} owns this project.", $"{name} is de eigenaar van dit project.", $"{name} est propriétaire de ce projet.");

    public static string OnlyOwnerSetsCoOwner => T(
        "Only the project's owner may make or change a co-owner.",
        "Alleen de eigenaar van het project mag een mede-eigenaar maken of wijzigen.",
        "Seul le propriétaire du projet peut désigner ou modifier un copropriétaire.");

    public static string HandOverFirst => T("Hand the project over first.", "Draag het project eerst over.", "Transférez d'abord le projet.");

    public static string OnlyOwnerOrCoOwnerRemove => T(
        "Only the project's owner or a co-owner may remove people.",
        "Alleen de eigenaar of een mede-eigenaar van het project mag mensen verwijderen.",
        "Seul le propriétaire ou un copropriétaire du projet peut retirer des personnes.");

    public static string OnlyOwnerRemovesCoOwner => T(
        "Only the project's owner may remove a co-owner.",
        "Alleen de eigenaar van het project mag een mede-eigenaar verwijderen.",
        "Seul le propriétaire du projet peut retirer un copropriétaire.");

    public static string OnlyOwnerHandsOver => T(
        "Only the project's owner may hand it over.",
        "Alleen de eigenaar van het project mag het overdragen.",
        "Seul le propriétaire du projet peut le transférer.");

    public static string InsideSharedProject => T(
        "This group is inside a shared project. Its people are added there.",
        "Deze groep zit in een gedeeld project. Mensen voeg je daar toe.",
        "Ce groupe fait partie d'un projet partagé. Les personnes s'ajoutent là-bas.");

    public static string HoldsSharedGroup => T(
        "A group inside this one is shared already, and a shared project can't hold another.",
        "Een groep binnen deze is al gedeeld, en een gedeeld project kan geen ander gedeeld project bevatten.",
        "Un groupe à l'intérieur de celui-ci est déjà partagé, et un projet partagé ne peut pas en contenir un autre.");

    public static string SomebodyHasUsername(string username) => T(
        $"Somebody already has the username {username}.",
        $"Iemand anders heeft de gebruikersnaam {username} al.",
        $"Quelqu'un a déjà le nom d'utilisateur {username}.");

    public static string HandOverToMember => T(
        "A project is handed to one of its members.",
        "Een project draag je over aan een van de leden.",
        "Un projet se transfère à l'un de ses membres.");

    public static string NewOwnerHasGroup(string name) => T(
        $"The new owner already has a group called \"{name}\". Rename one of the two first.",
        $"De nieuwe eigenaar heeft al een groep \"{name}\". Geef een van de twee eerst een andere naam.",
        $"Le nouveau propriétaire a déjà un groupe nommé \"{name}\". Renommez d'abord l'un des deux.");

    public static string TaskInTwoSharedProjects => T(
        "A task of this project is in another shared project too. Take it out of one of them first.",
        "Een taak van dit project zit ook in een ander gedeeld project. Haal haar eerst uit een van de twee.",
        "Une tâche de ce projet est aussi dans un autre projet partagé. Retirez-la d'abord de l'un des deux.");

    public static string OnlyOwnerMovesThere => T(
        "Only the project's owner may move it there.",
        "Alleen de eigenaar van het project mag het daarheen verplaatsen.",
        "Seul le propriétaire du projet peut le déplacer là.");

    public static string SharedInsideShared => T(
        "A shared group can't go inside another shared project: a subtree has one set of members.",
        "Een gedeelde groep kan niet in een ander gedeeld project: een tak heeft één set leden.",
        "Un groupe partagé ne peut pas aller dans un autre projet partagé : une branche a un seul ensemble de membres.");

    public static string OnlyOwnerMovesMilestoneOut => T(
        "Only the project's owner may move a milestone out of it.",
        "Alleen de eigenaar van het project mag een mijlpaal eruit verplaatsen.",
        "Seul le propriétaire du projet peut en sortir un jalon.");

    public static string SharedGroupHoldsTask(int group) => T(
        $"Group {group} is shared. Only a group of your own that you share with nobody can hold a shared task.",
        $"Groep {group} is gedeeld. Alleen een eigen groep die je met niemand deelt kan een gedeelde taak bevatten.",
        $"Le groupe {group} est partagé. Seul un groupe à vous, partagé avec personne, peut contenir une tâche partagée.");

    public static string CopyStaysInProject => T(
        "A copy of a shared task stays in its project.",
        "Een kopie van een gedeelde taak blijft in haar project.",
        "La copie d'une tâche partagée reste dans son projet.");

    public static string SharedTaskStays => T(
        "A shared task stays in its project.", "Een gedeelde taak blijft in haar project.", "Une tâche partagée reste dans son projet.");

    public static string OnlyOwnerMay => T(
        "Only the project's owner may do this.", "Alleen de eigenaar van het project mag dit.", "Seul le propriétaire du projet peut le faire.");

    public static string OnlyOwnerOrCoOwnerMay => T(
        "Only the project's owner or a co-owner may do this.",
        "Alleen de eigenaar of een mede-eigenaar van het project mag dit.",
        "Seul le propriétaire ou un copropriétaire du projet peut le faire.");
}
