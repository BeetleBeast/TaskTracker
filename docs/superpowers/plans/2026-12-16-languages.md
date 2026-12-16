# Languages (English, Dutch, French) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A user can choose English, Nederlands or Français, and everything TaskTracker says is then in that language.

**Architecture:** The web app gets its own typed catalogue in `TaskTracker.Web/src/i18n/`: English is the source, Dutch and French are typed against it, and the language is fixed when the app loads (changing it reloads). The app sends `Accept-Language` with its requests; the server sets only the UI culture from it and words its `detail` and field messages from a typed C# catalogue.

**Tech Stack:** Svelte 5, TypeScript, Vite, Vitest; ASP.NET Core 9, xUnit. No new dependency.

**Spec:** `docs/superpowers/specs/2026-12-16-languages-design.md`

## Global Constraints

- Languages: `en`, `nl`, `fr`, shown as `English`, `Nederlands`, `Français`. Locales: `en-GB`, `nl-NL`, `fr-FR`.
- The choice is stored per device as `tasktracker.language` (through `lib/stored.ts`). No database change.
- First use follows the device: `nl*` → Dutch, `fr*` → French, anything else → English.
- English wording does not change. Existing English tests keep passing unchanged, except dates that relied on the machine's locale.
- Never translated: what people typed, problem **titles**, API field names, status values, repeat rules, addresses, keyboard shortcut keys, server logs, console commands, OpenAPI.
- Code must never compare or key on a shown label. Where it does today, switch to an id.
- Dutch uses "je", French uses "vous". One term per thing, from the glossary below.
- No new npm or NuGet dependency.
- Query the graph (`graphify query`) before searching code; run `GRAPHIFY_NO_BACKUP=1 graphify update .` after changing code.
- **No commit steps.** Changes stay uncommitted for the owner to review.

### Glossary

| English | Nederlands | Français |
|---|---|---|
| task / subtask | taak / subtaak | tâche / sous-tâche |
| group / milestone / project | groep / mijlpaal / project | groupe / jalon / projet |
| Dashboard / Board / Group map | Overzicht / Bord / Groepenkaart | Tableau de bord / Tableau / Carte des groupes |
| Backlog / To do / In progress | Backlog / Te doen / Bezig | Backlog / À faire / En cours |
| Waiting / In review | Wacht / In review | En attente / En revue |
| Done / Cancelled | Klaar / Geannuleerd | Terminée / Annulée |
| priority / due / scheduled | prioriteit / deadline / gepland | priorité / échéance / planifiée |
| reminder / note / tag | herinnering / notitie / label | rappel / note / étiquette |
| owner / co-owner / blocked | eigenaar / mede-eigenaar / geblokkeerd | propriétaire / copropriétaire / bloquée |
| Save / Delete / Close / Undo | Opslaan / Verwijderen / Sluiten / Ongedaan maken | Enregistrer / Supprimer / Fermer / Annuler |
| Sign in / Sign out / Sign up | Inloggen / Uitloggen / Account aanvragen | Se connecter / Se déconnecter / Demander un compte |

## Review Focus

- A junk stored value, or storage that throws: the device's language is used and the app still starts (Task 1).
- Headers such as `nl-BE,nl;q=0.9,en;q=0.8`, `de`, `*` or garbage: the server answers `nl`, `en`, `en`, `en`, never a 500 (Task 10).
- Counts of 0 and 1: French says `0 tâche` and `1 tâche`; Dutch says `0 taken` and `1 taak` (Task 4).
- Logic that depends on English still works in Dutch: the finish gate still opens, because titles stay English (Task 10).
- Longer Dutch and French words on a phone-width screen: the top bar, tab bar and buttons wrap instead of overflowing (Task 11).

## File Structure

```
TaskTracker.Web/src/i18n/
  language.ts          which language, and choosing it
  index.ts             t, the catalogue in use
  format.ts            dates, numbers, lists
  en/index.ts          en: { common, shell, account, tasks, form, manage, views, changes, phone }
  en/<area>.ts         one file per area; nl/ and fr/ mirror it
  test-setup.ts        tests run in en-GB
  load-in.ts           load a module as another language would
  no-english.test.ts   scans .svelte markup for leftover English
TaskTracker.Api/Localization/
  RequestLanguage.cs   Accept-Language → UI culture
  Messages*.cs         every server text in three languages
  LocalizedIdentityErrors.cs, LocalizedValidation.cs
```

## How every screen task works (Tasks 3 to 9)

1. Remove the task's `.svelte` files from `PENDING` in `no-english.test.ts`; write the task's extra test.
2. `npm test` fails for exactly those files and that test.
3. Move each text in the listed files to the area's `en/<area>.ts`, then write `nl/` and `fr/`. Plain texts are strings; texts with a name or count are functions. Whole sentences go in one entry: never join translated fragments in a component. Exported label constants (such as `STATUS_LABELS`) keep their names and take their values from `t`.
4. `npm test && npm run check` pass, with the existing English assertions untouched.

---

### Task 1: Language core and choice, proven on the top bar

**Files:**
- Create: `TaskTracker.Web/src/i18n/{language,index,test-setup,load-in}.ts`, `en/{index,common,shell}.ts`, `nl/…`, `fr/…`, `language.test.ts`, `no-english.test.ts`
- Modify: `vite.config.ts` (`test.setupFiles`), `src/main.ts`, `src/api/client.ts`, `src/api/client.test.ts`, `src/shell/TopBar.svelte`, `src/shell/ViewSwitcher.svelte`, `src/state/theme.svelte.ts`

**Interfaces (produces):**
- `LANGUAGES = ['en','nl','fr'] as const`; `type Language`; `LANGUAGE_NAMES: Record<Language,string>`; `LOCALES: Record<Language,string>`
- `deviceLanguage(tag: string | undefined): Language`
- `language: Language`, `locale: string` (read once at load)
- `chooseLanguage(choice: Language, reload?: () => void): void` — stores, then reloads; does nothing if unchanged
- `t: typeof en` from `i18n/index.ts`
- `loadIn<T>(language: Language, load: () => Promise<T>): Promise<T>` — sets `navigator.language`, `vi.resetModules()`, runs `load`, restores

- [ ] **Step 1: Write the failing tests**

```ts
// language.test.ts
it.each([['nl-BE','nl'], ['NL','nl'], ['fr-CA','fr'], ['en-US','en'], ['de-DE','en'], ['', 'en'], [undefined, 'en']])(
  '%s gives %s', (tag, lang) => expect(deviceLanguage(tag)).toBe(lang))
it('uses the device language when the stored value is junk', …)   // stored 'xx', navigator 'fr-FR' → 'fr'
it('starts when storage throws', …)                                // getItem throws, navigator 'nl-NL' → 'nl'
it('stores the choice and reloads', …)                             // chooseLanguage('nl', reload): value 'nl', reload called once
it('does not reload for the language already shown', …)

// client.test.ts
it('asks for answers in the chosen language', …)                   // loadIn('nl'): request header 'Accept-Language' === 'nl'
```

`no-english.test.ts` reads every `../**/*.svelte` with `import.meta.glob(…, { query: '?raw', import: 'default', eager: true })`, parses with `parse(source, { modern: true })` from `svelte/compiler`, and collects from the markup only: `Text` nodes, the values of `title`, `placeholder`, `aria-label`, `alt` and `label` attributes, and string or template literals inside `{…}` text expressions and those attributes. A finding has two or more letters and, for literals, starts with a capital or contains a space. Allowed: `TaskTracker`, `Ctrl`, `Esc`, `Enter`, `Shift`, `Android`. It runs `it.each` over every file not in `PENDING`, expecting `[]`. `PENDING` starts as every `.svelte` file with findings except `TopBar` and `ViewSwitcher`.

- [ ] **Step 2: Run `npm test`** in `TaskTracker.Web`. Expected: FAIL (modules missing).
- [ ] **Step 3: Implement.** `test-setup.ts` defines `navigator.language` as `en-GB` with `Object.defineProperty(…, { configurable: true })`. `main.ts` sets `document.documentElement.lang = language`. `nameClient` sets `Accept-Language`. The top bar menu that holds the theme gets a `Language` / `Taal` / `Langue` group of `menuitemradio` buttons labelled with `LANGUAGE_NAMES`, calling `chooseLanguage`. The phone app's All tab shows this same menu. Move the top bar, view switcher and theme labels into `shell`.
- [ ] **Step 4: Run `npm test && npm run check`.** Expected: PASS.

### Task 2: Dates, numbers and lists

**Files:**
- Create: `src/i18n/format.ts`, `format.test.ts`
- Modify: every caller of `toLocaleDateString`, `toLocaleTimeString`, `toLocaleString` (`components/TaskCard`, `lib/{alerts,day-picks,task-facts,group-map/drag}`, `phone/StatusLines`, `popovers/{CalendarPopover,RequestsPopover,TaskView,task/History,task/Notes}`, `shell/ConnectionProblem`, `state/status-changes`, `views/dashboard/MilestoneTimeline`), and the tests that expect the machine's locale (`state/status-changes.test.ts`, `lib/group-map/drag.test.ts`)

**Interfaces (produces):** `formatDate(d: Date, o: Intl.DateTimeFormatOptions)`, `formatTime(d, o)`, `formatDateTime(d, o)`, `formatNumber(n)`, `list(items: readonly string[])`; all return `string` in `locale`. `list` is `Intl.ListFormat` with `type: 'conjunction'`.

- [ ] **Step 1: Failing test** — `loadIn('nl')`: `formatDate(new Date(2026, 0, 5), { weekday: 'long' }) === 'maandag'`; `formatNumber(1204) === '1.204'`; `list(['a','b','c']) === 'a, b en c'`. In English: `'Monday'`, `'1,204'`, `'a, b and c'`.
- [ ] **Step 2: Run** `npx vitest run src/i18n/format.test.ts`. Expected: FAIL.
- [ ] **Step 3: Implement and switch every caller.**
- [ ] **Step 4: Run `npm test && npm run check`.** Expected: PASS, and `grep -rn "toLocale\(Date\|Time\)\?String" src --include=*.ts --include=*.svelte` finds only `i18n/format.ts` and tests.

### Task 3: Shell, sign-in and account (`shell`, `account`)

**Files:** `App.svelte`, `account/*`, `shell/{ConnectionProblem,FilterBar,SearchBox,PopoverHost,ShortcutTip}.svelte`, `popovers/{Popover,AppPopover,PasswordPopover,UsernamePopover,RequestsPopover,ShortcutsPopover,FormProblems}.svelte`, `components/{Toast,FirstSteps}.svelte`, `lib/{shortcuts,filter,forms}.ts`, `state/{session,requests,search,health,live,view}*.ts`

**Interfaces:** `Login.svelte` and `SignUp.svelte` show the three `LANGUAGE_NAMES` as buttons calling `chooseLanguage`, the current one `aria-pressed`. `signIn` and `signUp` send `Accept-Language: language`.

- [ ] Follow the screen-task steps. Extra test in `account/signup.test.ts`: in `nl`, `signUp` sends the header, and an unreachable server gives the Dutch text for `Could not reach the server.`

### Task 4: The words for a task (`tasks`)

**Files:** `lib/{status,status-moves,priority,repeat,task-facts,card-content,card,day-picks,task-menu,task-edit,reminders,alerts}.ts`, `components/{TaskCard,TaskMenu,PriorityFlag,StatusGlyph,ProgressBar}.svelte`, `state/alerts.svelte.ts`

**Interfaces:** `repeat.ts` and `alerts.ts` keep their exports; their sentence building moves into per-language functions in `<lang>/tasks.ts`, including weekday, month and short-month names (short months are arrays, not `Intl`, so English stays `Sep`). `tasks.count(n: number): string`.

- [ ] Follow the screen-task steps, with these extra tests (`repeat.test.ts`, `alerts.test.ts`, via `loadIn`):

| Input | nl | fr |
|---|---|---|
| `FREQ=WEEKLY;INTERVAL=2;BYDAY=TH,MO`, `MON` | `Elke 2 weken op maandag en donderdag` | `Toutes les 2 semaines le lundi et le jeudi` |
| `FREQ=DAILY;UNTIL=20261231`, `2026-12-29T09:00:00` | `Dagelijks om 09:00, tot en met 30 dec 2026` | `Tous les jours à 09:00, jusqu’au 30 déc. 2026` |
| `FREQ=DAILY;INTERVAL=4;COUNT=3`, same | `Elke 4 dagen om 09:00, nog 3 keer` | `Tous les 4 jours à 09:00, encore 3 fois` |
| `FREQ=DAILY`, `MON`, from `Completion` | `1 dag na afronden` | `1 jour après la fin` |
| reminder body, due tomorrow 16:00 | `Deadline morgen 16:00` | `Échéance demain 16:00` |
| `gather` of 4 alerts titled A, B, C, D | `4 herinneringen` / `A, B, C en 1 andere` | `4 rappels` / `A, B, C et 1 autre` |
| `count(0)`, `count(1)` | `0 taken`, `1 taak` | `0 tâche`, `1 tâche` |

### Task 5: Adding, viewing and editing a task (`form`)

**Files:** `popovers/{AddTaskPopover,TaskPopover,TaskView,Subtasks,WaitingPopover}.svelte`, `popovers/task/*.svelte`, `state/{task-popover,task-extras,subtasks,submit}.svelte.ts`

- [ ] Follow the screen-task steps. Extra test in `popovers/TaskView.test.ts`: in `nl`, a Done task shows `Klaar` and no `Done`.

### Task 6: Groups, milestones, sharing and calendar feed (`manage`)

**Files:** `popovers/{AddGroupPopover,AddMilestonePopover,AddToGroupPopover,CalendarPopover,ColorPicker,EditGroupPopover,EditMilestonePopover,FinishGatePopover,GroupChecks,HoldingTasks,PeopleField,RoleChoices,Sharing}.svelte`, `components/{GroupMark,CalendarIcon,Keys}.svelte`, `lib/{groups,milestones,manage,sharing,colors}.ts`, `state/{sharing,calendar,data,finish-gate}.svelte.ts`

- [ ] Follow the screen-task steps. Extra test in `popovers/RoleChoices.test.ts`: in `fr`, the roles read with `propriétaire` / `copropriétaire`. Do not translate the title compared in `finish-gate.svelte.ts`.

### Task 7: Dashboard, board and group map (`views`)

**Files:** `views/**/*.{svelte,ts}`, `lib/{board,board-selection,dashboard,week,manual-order,address}.ts`, `lib/group-map/*.ts`, `state/map.svelte.ts`

Canvas text (`draw.ts`, `drag.ts`, `drop.ts`) is invisible to the scan: move it by reading the files.

- [ ] Follow the screen-task steps. Extra test in `lib/group-map/drag.test.ts`: in `nl`, `loadedText('home', 143, 1204)` is `home: 143 van 1.204 geladen`.

### Task 8: What-happened messages (`changes`)

**Files:** `state/{status-changes,group-changes,manage,undo}.svelte.ts`, `api/{client,unwrap,tasks,groups,milestones}.ts`

These join fragments today (`Could not ${doing} “${name}”.`). Replace each with one catalogue function per outcome, such as `couldNotArchive(name)`, so each language orders its own words.

- [ ] Write the extra tests in `state/status-changes.test.ts`: in `nl`, a refused skip of task `Huur` shows a message starting `Kon “Huur” niet overslaan.` followed by the server's `detail`; `reasonOf` of a 412 is `Het is ergens anders gewijzigd.` Run, fail, implement, `npm test && npm run check` pass.

### Task 9: Phone screens (`phone`)

**Files:** `phone/*.{svelte,ts}`, `TaskTracker.Phone/android/app/src/main/res/values-nl/strings.xml`, `values-fr/strings.xml`

**Interfaces:** the two new Android files hold only `shortcut_add`: `Taak toevoegen`, `Ajouter une tâche`.

- [ ] Follow the screen-task steps. Extra test in `phone/outbox.test.ts`: in `nl`, an unsent entry's problem text is Dutch. Then `npm run build` and `VITE_API_BASE=https://tasks.example.com npm run build:phone` both succeed.

### Task 10: Server messages

**Files:**
- Create: `TaskTracker.Api/Localization/{RequestLanguage,Messages,LocalizedIdentityErrors,LocalizedValidation}.cs`, `TaskTracker.Tests/LanguageApiTests.cs`, `MessagesTests.cs`
- Modify: `Program.cs`, `Hardening/{AccountEndpoints,Accounts,ApiKeyAuthentication,HardeningExtensions,RateLimitHardening,SignUp}.cs`, `Service/*.cs`, `Infrastructure/SharedAccess.cs`, `Controllers/{CalendarController,ServiceResultExtensions}.cs`, `Dtos/{LinkDto,Sharing,GroupRequest}.cs` and `NoPathSeparatorAttribute.cs`

**Interfaces:**
- `static string RequestLanguage.Of(string? acceptLanguage)` → `"en"|"nl"|"fr"`, highest quality first
- `app.UseRequestLanguage()`, directly after `UseApiErrorHandling()`; sets `CultureInfo.CurrentUICulture` only
- `static partial class Messages`; each member ends in `T(en, nl, fr)`, which picks by `CurrentUICulture`, so a missing language does not compile. Examples: `Messages.DoNotExist(RefKind kind, IReadOnlyList<int> ids)`, `Messages.Status(StatusType status)`, `Messages.VersionMismatch(string what)`, `Messages.ChangedMeanwhile(string what)`
- `StatusMove.Allowed` becomes `Func<string>`; `TaskWorkflow`'s `DoNotExist(string noun, …)` is replaced by `Messages.DoNotExist`
- `LocalizedIdentityErrors : IdentityErrorDescriber`, registered with `.AddErrorDescriber<>()`
- `LocalizedValidation : IValidationMetadataProvider` words `Required`, `StringLength`, `MaxLength`, `MinLength` and `Range` when they have no message of their own; attributes that do use `ErrorMessageResourceType = typeof(Messages)`

- [ ] **Step 1: Write the failing tests** (`LanguageApiTests : IClassFixture<ApiFixture>`)

```csharp
[Theory] // RequestLanguage.Of
("nl-BE,nl;q=0.9,en;q=0.8", "nl"), ("en;q=0.5,fr;q=0.9", "fr"), ("de", "en"), ("*", "en"), ("%%%", "en"), (null, "en")

// POST /api/tasks {"title":"x","blockedBy":[999999]} → 400, errors.BlockedBy[0]:
//   no header "Task 999999 does not exist." | nl "Taak 999999 bestaat niet." | fr "La tâche 999999 n'existe pas."
// POST /api/tasks with a 201-character title, nl → errors.Title[0] contains "maximaal 200"
// start a Cancelled task, nl → 409, title == "Task cannot be started", detail starts "Taak {id} " and contains "Geannuleerd"
```

In `SignUpTests`: a too-short password with `Accept-Language: nl` gives a `detail` starting `Een wachtwoord`.

`MessagesTests`: by reflection, call every public static member of `Messages` with sample arguments under `en`, `nl` and `fr`; each result is non-empty, and `nl` and `fr` differ from `en` (name any word that is rightly the same in an allow list).

- [ ] **Step 2: Run** `dotnet test TaskTracker.sln --filter "FullyQualifiedName~Language|FullyQualifiedName~Messages|FullyQualifiedName~SignUp"`. Expected: FAIL.
- [ ] **Step 3: Implement.** Move every `detail` and field message; leave every `title` literal. Find them with `graphify query`, then `grep -rnE "errors\.Add|ServiceProblem\.|detail:|ErrorMessage|add\(nameof" TaskTracker.Api`. Under `en` the wording is byte for byte today's.
- [ ] **Step 4: Run `dotnet test TaskTracker.sln`.** Expected: PASS, existing tests unchanged.

### Task 11: Finish

**Files:** `src/i18n/no-english.test.ts`, `README.md`

- [ ] **Step 1:** `PENDING` is empty; delete it. `npm test` passes.
- [ ] **Step 2:** Search for leftovers in scripts: `grep -rnE "'[A-Z][a-z]+ [^']*'|\`[A-Z][a-z]+ [^\`]*\`" TaskTracker.Web/src --include=*.ts --include=*.svelte --exclude=*.test.ts --exclude-dir=i18n`. Each hit is moved, or is a log line or a value that is never shown.
- [ ] **Step 3:** Add a short "Language" section to `README.md`: the three languages, per device, `Accept-Language` for API clients, and the limits from the spec.
- [ ] **Step 4:** Run `npm run check && npm test && npm run build`, the phone build, and `dotnet test TaskTracker.sln`. All pass.
- [ ] **Step 5:** Run the app against a development database, never the Docker one with real tasks. In `nl` and `fr`, at desktop and 390 px width, open the sign-in screen, dashboard, board, group map, task window, group and milestone windows and the phone build: no English, nothing overflows. Report what was and was not looked at.
- [ ] **Step 6:** `GRAPHIFY_NO_BACKUP=1 graphify update .`
