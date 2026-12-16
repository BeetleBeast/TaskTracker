using System.Globalization;
using TaskTracker.Api.Hardening;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Localization;

/// <summary>
/// Every message a request can be answered with, in English, Dutch and French. Each member ends in <see cref="T"/>,
/// which picks by the request's language (see <see cref="RequestLanguage"/>), so a missing language does not compile.
/// Problem titles are not here: they stay English, and the web app recognises some of them.
/// </summary>
public static partial class Messages
{
    private static string T(string en, string nl, string fr) => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch
    {
        "nl" => nl,
        "fr" => fr,
        _ => en,
    };

    /// <summary>A status as the app shows it; in English the name the API itself uses.</summary>
    public static string Status(StatusType status) => T(
        status.ToString(),
        status switch
        {
            StatusType.ToDo => "Te doen",
            StatusType.InProgress => "Bezig",
            StatusType.Waiting => "Wacht",
            StatusType.InReview => "In review",
            StatusType.Done => "Klaar",
            StatusType.Cancelled => "Geannuleerd",
            _ => status.ToString(),
        },
        status switch
        {
            StatusType.ToDo => "À faire",
            StatusType.InProgress => "En cours",
            StatusType.Waiting => "En attente",
            StatusType.InReview => "En revue",
            StatusType.Done => "Terminée",
            StatusType.Cancelled => "Annulée",
            _ => status.ToString(),
        });

    // "the task" / "de taak" / "la tâche", for the What of a workflow ("Task", "Group" or "Milestone").
    private static (string En, string Nl, string Fr) The(string what) => what switch
    {
        "Task" => ("task", "de taak", "la tâche"),
        "Group" => ("group", "de groep", "le groupe"),
        "Milestone" => ("milestone", "de mijlpaal", "le jalon"),
        _ => (what.ToLowerInvariant(), what.ToLowerInvariant(), what.ToLowerInvariant()),
    };

    public static string VersionMismatch(string what) => T(
        $"The If-Match header does not match the {The(what).En}'s current version, so nothing was saved. Fetch it again, reapply your change and send the new ETag.",
        $"De If-Match-header komt niet overeen met de huidige versie van {The(what).Nl}, dus er is niets opgeslagen. Haal de gegevens opnieuw op, voer je wijziging opnieuw uit en stuur de nieuwe ETag mee.",
        $"L'en-tête If-Match ne correspond pas à la version actuelle de {The(what).Fr}, rien n'a donc été enregistré. Rechargez, refaites votre changement et envoyez le nouvel ETag.");

    public static string ChangedMeanwhile(string what) => T(
        $"Another request changed or deleted the {The(what).En} while this one was being handled, so nothing was saved. Fetch it again and retry.",
        $"Een ander verzoek heeft {The(what).Nl} gewijzigd of verwijderd terwijl dit werd verwerkt, dus er is niets opgeslagen. Haal de gegevens opnieuw op en probeer het nog eens.",
        $"Une autre requête a modifié ou supprimé {The(what).Fr} pendant le traitement de celle-ci, rien n'a donc été enregistré. Rechargez et réessayez.");

    public static string ConflictingChange => T(
        "Another request changed related data at the same time, so nothing was saved. Retry the request.",
        "Een ander verzoek heeft op hetzelfde moment gerelateerde gegevens gewijzigd, dus er is niets opgeslagen. Probeer het opnieuw.",
        "Une autre requête a modifié des données liées au même moment, rien n'a donc été enregistré. Réessayez.");

    // ---- The rules written on the request types (see LocalizedValidation). English is what the framework says. ----

    public static string RequiredField => T("The {0} field is required.", "Het veld {0} is verplicht.", "Le champ {0} est obligatoire.");

    public static string StringLengthField => T(
        "The field {0} must be a string with a maximum length of {1}.",
        "Het veld {0} mag maximaal {1} tekens lang zijn.",
        "Le champ {0} ne doit pas dépasser {1} caractères.");

    public static string MaxLengthField => T(
        "The field {0} must be a string or array type with a maximum length of '{1}'.",
        "Het veld {0} mag maximaal {1} tekens of items bevatten.",
        "Le champ {0} ne doit pas contenir plus de {1} caractères ou éléments.");

    public static string MinLengthField => T(
        "The field {0} must be a string or array type with a minimum length of '{1}'.",
        "Het veld {0} moet minstens {1} tekens of items bevatten.",
        "Le champ {0} doit contenir au moins {1} caractères ou éléments.");

    public static string RangeField => T(
        "The field {0} must be between {1} and {2}.",
        "Het veld {0} moet tussen {1} en {2} liggen.",
        "Le champ {0} doit être compris entre {1} et {2}.");

    public static string InvalidField => T("The field {0} is invalid.", "Het veld {0} is ongeldig.", "Le champ {0} n'est pas valide.");

    public static string InvalidValue => T("Invalid value.", "Ongeldige waarde.", "Valeur non valide.");

    // ---- Accounts and sign-in ----

    public static string UsernameRule => T(
        "A username is 3 to 30 letters, digits, dots, dashes or underscores.",
        "Een gebruikersnaam is 3 tot 30 letters, cijfers, punten, streepjes of liggende streepjes.",
        "Un nom d'utilisateur compte de 3 à 30 lettres, chiffres, points, tirets ou tirets bas.");

    public static string UsernameTaken(string username) => T(
        $"The username {username} is taken.", $"De gebruikersnaam {username} is al in gebruik.", $"Le nom d'utilisateur {username} est déjà pris.");

    public static string EnterEmail => T("Enter an email address.", "Vul een e-mailadres in.", "Saisissez une adresse e-mail.");

    public static string PasswordNeeds(int characters) => T(
        $"The password needs at least {characters} characters.",
        $"Een wachtwoord heeft minstens {characters} tekens nodig.",
        $"Le mot de passe doit compter au moins {characters} caractères.");

    public static string NoMoreSignUps => T(
        "No more requests can be taken for now. Try again later.",
        "Er kunnen nu geen aanvragen meer bij. Probeer het later opnieuw.",
        "Aucune nouvelle demande ne peut être prise pour le moment. Réessayez plus tard.");

    public static string WrongEmailOrPassword => T("Wrong email or password.", "Verkeerd e-mailadres of wachtwoord.", "Adresse e-mail ou mot de passe incorrect.");

    public static string WaitingForApproval => T("Waiting for approval.", "Wacht op goedkeuring.", "En attente d'approbation.");

    public static string SignInWithCookies => T("Sign in with useCookies=true.", "Log in met useCookies=true.", "Connectez-vous avec useCookies=true.");

    public static string SignInOrSendKey => T(
        $"Sign in, or send a valid API key in the {ApiKeyDefaults.HeaderName} header.",
        $"Log in, of stuur een geldige API-sleutel mee in de header {ApiKeyDefaults.HeaderName}.",
        $"Connectez-vous ou envoyez une clé API valide dans l'en-tête {ApiKeyDefaults.HeaderName}.");

    public static string ApiKeyRequired => T(
        $"A valid API key is required in the {ApiKeyDefaults.HeaderName} header.",
        $"Een geldige API-sleutel is verplicht in de header {ApiKeyDefaults.HeaderName}.",
        $"Une clé API valide est requise dans l'en-tête {ApiKeyDefaults.HeaderName}.");

    public static string RateLimited => T(
        "The rate limit was reached. Retry after the time in the Retry-After header.",
        "De limiet op het aantal verzoeken is bereikt. Probeer het opnieuw na de tijd in de Retry-After-header.",
        "La limite de requêtes est atteinte. Réessayez après le délai indiqué dans l'en-tête Retry-After.");

    // ---- Identity's refusals (see LocalizedIdentityErrors). English is what Identity says. ----

    public static string IdentityUnknownFailure => T("An unknown failure has occurred.", "Er is een onbekende fout opgetreden.", "Une erreur inconnue s'est produite.");

    public static string IdentityConcurrencyFailure => T(
        "Optimistic concurrency failure, object has been modified.",
        "De gegevens zijn intussen gewijzigd. Probeer het opnieuw.",
        "Les données ont été modifiées entre-temps. Réessayez.");

    public static string IdentityPasswordMismatch => T("Incorrect password.", "Onjuist wachtwoord.", "Mot de passe incorrect.");

    public static string IdentityInvalidToken => T("Invalid token.", "Ongeldig token.", "Jeton non valide.");

    public static string IdentityInvalidUserName(string name) => T(
        $"Username '{name}' is invalid, can only contain letters or digits.",
        $"Gebruikersnaam '{name}' is ongeldig: alleen letters en cijfers zijn toegestaan.",
        $"Le nom d'utilisateur '{name}' n'est pas valide : seuls les lettres et les chiffres sont admis.");

    public static string IdentityInvalidEmail(string email) => T(
        $"Email '{email}' is invalid.", $"E-mailadres '{email}' is ongeldig.", $"L'adresse e-mail '{email}' n'est pas valide.");

    public static string IdentityDuplicateUserName(string name) => T(
        $"Username '{name}' is already taken.", $"Gebruikersnaam '{name}' is al in gebruik.", $"Le nom d'utilisateur '{name}' est déjà pris.");

    public static string IdentityDuplicateEmail(string email) => T(
        $"Email '{email}' is already taken.", $"E-mailadres '{email}' is al in gebruik.", $"L'adresse e-mail '{email}' est déjà utilisée.");

    public static string IdentityPasswordTooShort(int length) => T(
        $"Passwords must be at least {length} characters.",
        $"Een wachtwoord moet minstens {length} tekens lang zijn.",
        $"Le mot de passe doit compter au moins {length} caractères.");

    public static string IdentityPasswordUniqueChars(int count) => T(
        $"Passwords must use at least {count} different characters.",
        $"Een wachtwoord moet minstens {count} verschillende tekens bevatten.",
        $"Le mot de passe doit utiliser au moins {count} caractères différents.");

    public static string IdentityPasswordNeedsSymbol => T(
        "Passwords must have at least one non alphanumeric character.",
        "Een wachtwoord moet minstens één teken bevatten dat geen letter of cijfer is.",
        "Le mot de passe doit contenir au moins un caractère qui n'est ni une lettre ni un chiffre.");

    public static string IdentityPasswordNeedsDigit => T(
        "Passwords must have at least one digit ('0'-'9').",
        "Een wachtwoord moet minstens één cijfer bevatten ('0'-'9').",
        "Le mot de passe doit contenir au moins un chiffre ('0'-'9').");

    public static string IdentityPasswordNeedsLower => T(
        "Passwords must have at least one lowercase ('a'-'z').",
        "Een wachtwoord moet minstens één kleine letter bevatten ('a'-'z').",
        "Le mot de passe doit contenir au moins une minuscule ('a'-'z').");

    public static string IdentityPasswordNeedsUpper => T(
        "Passwords must have at least one uppercase ('A'-'Z').",
        "Een wachtwoord moet minstens één hoofdletter bevatten ('A'-'Z').",
        "Le mot de passe doit contenir au moins une majuscule ('A'-'Z').");

    // ---- Query parameters and headers ----

    public static string NotADateChoice(string value, string choices) => T(
        $"'{value}' is not a choice of dates. Use one of: {choices}.",
        $"'{value}' is geen keuze van datums. Gebruik een van: {choices}.",
        $"'{value}' n'est pas un choix de dates. Utilisez l'une des valeurs : {choices}.");

    public static string NotASort(string value, string choices) => T(
        $"'{value}' is not a valid sort. Use one of: {choices}.",
        $"'{value}' is geen geldige sortering. Gebruik een van: {choices}.",
        $"'{value}' n'est pas un tri valide. Utilisez l'une des valeurs : {choices}.");

    public static string NotAnOrder(string value, string choices) => T(
        $"'{value}' is not a valid order. Use one of: {choices}.",
        $"'{value}' is geen geldige volgorde. Gebruik een van: {choices}.",
        $"'{value}' n'est pas un ordre valide. Utilisez l'une des valeurs : {choices}.");

    public static string WallClockTime(string name) => T(
        $"Send {name} as a wall-clock time without an offset or Z, e.g. 2026-11-30T08:00:00, like the task's own dates.",
        $"Stuur {name} als kloktijd zonder offset of Z, bijv. 2026-11-30T08:00:00, net als de datums van de taak zelf.",
        $"Envoyez {name} en heure locale, sans décalage ni Z, p. ex. 2026-11-30T08:00:00, comme les dates de la tâche.");

    public static string IdempotencyKeyIsUuid => T(
        "Send Idempotency-Key as a UUID, e.g. 3f2b8c1e-4d5a-4b7c-9e0f-1a2b3c4d5e6f.",
        "Stuur Idempotency-Key als UUID, bijv. 3f2b8c1e-4d5a-4b7c-9e0f-1a2b3c4d5e6f.",
        "Envoyez Idempotency-Key sous forme d'UUID, p. ex. 3f2b8c1e-4d5a-4b7c-9e0f-1a2b3c4d5e6f.");

    public static string NoDueOrScheduled => T(
        "This task has no due or scheduled date.",
        "Deze taak heeft geen deadline of geplande datum.",
        "Cette tâche n'a ni échéance ni date planifiée.");
}
