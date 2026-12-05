# Graph Report - TaskTracker  (2026-12-05)

## Corpus Check
- 403 files · ~323,628 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 4984 nodes · 18064 edges · 129 communities (99 shown, 30 thin omitted)
- Extraction: 92% EXTRACTED · 8% INFERRED · 0% AMBIGUOUS · INFERRED: 1360 edges (avg confidence: 0.85)
- Token cost: 109,739 input · 0 output

## Graph Freshness
- Built from commit: `ecb7e6dd`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- health.svelte.ts
- ActionResult
- BoardColumn.svelte
- TaskDbContext
- Milestone API Tests
- Task Workflow & Groups
- vitest
- Task Copy Tests
- TaskNote
- TaskResponse
- Rank & Ordering Tests
- MilestoneWorkflowTests
- WaitingAndReviewApiTests
- ImportNames
- Bulk Complete API Tests
- Task Patch Tests
- ImportTaskRequest
- task-popover.svelte.ts
- DTO Namespace Imports
- GroupMap.svelte
- HttpClient
- README Concepts
- package.json
- Import API Tests
- CancellationToken
- map.svelte.ts
- SearchBox.svelte
- TaskTracker.Api.Model
- Task Service Recurrence Tests
- TestSqlServer.CreateDatabaseAsync
- place-tasks.test.ts
- ProgressAndAssigneeApiTests
- TasksApiTests.Create
- lib/groups.ts
- HashSet
- Func
- colors.ts
- viewport.ts
- pointer.svelte.test.ts
- GroupRequest
- groups-layout.ts
- StatusMovesWorkflowTests
- Test Infrastructure Imports
- TaskWorkflow.CopyAsync
- CreateDoneApiTests
- IClassFixture
- ProgressAndAssigneeRuleTests
- Dashboard.svelte
- drag.ts
- AccountSignInTests
- GroupRepository.cs
- HardenedApiFactory
- CompletionsApiTests
- place-tasks.ts
- LocationApiTests
- GroupWorkflowTests
- status-changes.svelte.ts
- JsonElement
- IReadOnlyList
- IEnumerable
- Import Input Formatter
- FilterBar.svelte
- map.test.ts
- TaskPatchRequest
- NuGet Packages
- manage.svelte.ts
- Web app structure and first screens
- Links.svelte
- Launch Settings
- TaskWorkflow.ImportAsync
- TaskPersistenceTests
- AccountTool.RunAsync
- TaskInput
- RankWorkflowTests
- ImportNoteRequest
- ImportNode
- Group
- StatusType
- IReadOnlyCollection
- compilerOptions
- TaskPatchDtoTests
- CalendarApiTests
- Copilot Instructions
- License
- DateTime
- AddToGroupPopover.svelte
- App.svelte
- card-content.ts
- LinkDto
- ApiKeyAuthentication.cs
- Web: open, edit and move tasks
- compilerOptions
- ReminderRuleTests
- ShortcutTip.svelte
- GroupRect.svelte
- TaskCard.svelte
- DateTime
- BatchOrder.Sort
- group-changes.svelte.ts
- RecurrenceLimitTests
- submit.svelte.ts
- schema.d.ts
- ApiFixture.cs
- ApiKeyAuthentication.cs
- UpdateTaskRequest
- seek.svelte.ts
- CLAUDE.md
- TaskCompletion
- SubtaskCountApiTests
- Options
- Dropdown.svelte
- BlockedByField.svelte
- memory
- tsconfig.json
- README.md
- ConcurrencyApiTests
- ApiKeyAuthenticationHandler
- Web: the task window and quick add
- TimeProvider
- ProblemKind
- TaskSort
- API V0.3.0: subtask counts, locations, calendar
- Web: subtasks
- RepeatFrom
- SearchScope

## God Nodes (most connected - your core abstractions)
1. `TaskItem` - 185 edges
2. `TaskResponse` - 154 edges
3. `TasksApiTests` - 140 edges
4. `TaskTracker.Api.Model` - 105 edges
5. `TaskWorkflow` - 93 edges
6. `TaskTracker.Api.Dtos` - 86 edges
7. `FakeTaskRepository` - 82 edges
8. `vitest` - 77 edges
9. `MilestonesApiTests` - 72 edges
10. `Task` - 70 edges

## Surprising Connections (you probably didn't know these)
- `Task 1: Counting` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-subtasks.md → TaskTracker.Web/src/api/tasks.ts
- `Task 5: Form and patch (pure)` --references--> `rebase()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/task-edit.ts
- `Task 10: Board drag` --references--> `askWait()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/state/status-changes.svelte.ts
- `Task 4: Status moves (pure)` --references--> `buttonsFor()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/status-moves.ts
- `Task 2: Tall cards on the map` --references--> `cardContent()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/card-content.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (129 total, 30 thin omitted)

### Community 0 - "health.svelte.ts"
Cohesion: 0.14
Nodes (13): busy, email, error, { onsignedin }, password, submit(), diagnose(), Problem (+5 more)

### Community 1 - "ActionResult"
Cohesion: 0.08
Nodes (13): ApiControllerBase, CalendarController, GroupsController, MilestonesController, NotesController, ServiceResultExtensions, TagsController, TasksController (+5 more)

### Community 2 - "BoardColumn.svelte"
Cohesion: 0.03
Nodes (98): Global Constraints, Review Focus, Task 12: Board view, Task 13: Final check and graph, Task 6: Dashboard and Board logic (pure), Web app shell, popovers, Dashboard and Board: Implementation Plan, Task 6: Hints and loading rules (pure), Task 9: The popovers (+90 more)

### Community 3 - "TaskDbContext"
Cohesion: 0.07
Nodes (13): TaskDbContext, CalendarFeeds, Completions, Dependencies, Groups, Milestones, Notes, TaskGroups (+5 more)

### Community 5 - "Task Workflow & Groups"
Cohesion: 0.10
Nodes (4): SetTaskGroupsRequest, GroupIds, BulkCompleteWorkflowTests, TaskWorkflowTests

### Community 6 - "vitest"
Cohesion: 0.05
Nodes (33): svelte, vitest, Group, groups, task, BoardSort, readStored(), writeStored() (+25 more)

### Community 8 - "TaskNote"
Cohesion: 0.09
Nodes (14): NoteListResponse, NoteMappings, NoteResponse, NoteKind, Decision, Feedback, Log, TaskNote (+6 more)

### Community 10 - "TaskResponse"
Cohesion: 0.06
Nodes (5): TaskListResponse, TaskResponse, DependenciesApiTests, RankApiTests, RemindersApiTests

### Community 11 - "Rank & Ordering Tests"
Cohesion: 0.09
Nodes (6): CreateTaskRequest, CompletedAt, CreatedAt, Status, ETagTests, TaskDtoTests

### Community 12 - "MilestoneWorkflowTests"
Cohesion: 0.05
Nodes (34): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate (+26 more)

### Community 14 - "ImportNames"
Cohesion: 0.12
Nodes (7): GroupName, MilestoneName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 15 - "Bulk Complete API Tests"
Cohesion: 0.08
Nodes (8): ApiFixture, Clock, Commands, SaveGate, CommandCounter, Count, BulkCompleteApiTests, SaveGate

### Community 17 - "ImportTaskRequest"
Cohesion: 0.07
Nodes (29): ImportTaskRequest, Assignee, BlockedBy, CompletedAt, CreatedAt, Description, DueDate, FollowUpDate (+21 more)

### Community 18 - "task-popover.svelte.ts"
Cohesion: 0.06
Nodes (22): SetTaskMilestoneRequest, MilestoneId, ServiceProblem, Detail, Errors, Kind, Title, ServiceResult (+14 more)

### Community 19 - "DTO Namespace Imports"
Cohesion: 0.08
Nodes (4): TaskTracker.Api.Dtos, TaskTracker.Api.Controllers, ReachMilestoneRequest, MoveOpenTasksTo

### Community 20 - "GroupMap.svelte"
Cohesion: 0.06
Nodes (44): Task 8: Map view (rendering, pan, zoom, key, minimap), expired, {
    message,
    lasting = false,
    onundo,
    shortcut,
  }, toTaskQuery(), overviewTarget(), lodFor(), recount(), ensureLoaded() (+36 more)

### Community 22 - "README Concepts"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.07
Nodes (34): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+26 more)

### Community 25 - "CancellationToken"
Cohesion: 0.05
Nodes (16): ICurrentUser, Id, GroupLink, GroupTree, GroupRepository, GroupTaskCount, GroupMilestones, GroupParentLink (+8 more)

### Community 26 - "map.svelte.ts"
Cohesion: 0.04
Nodes (78): OverlapHint, hintsFromTasks(), browserStorage(), coversExactly(), isRect(), loadLayout(), saveLayout(), structureKey() (+70 more)

### Community 27 - "SearchBox.svelte"
Cohesion: 0.10
Nodes (26): matchGroups(), notFoundText(), offMapReason(), quoted(), resultHint(), Searched, task, buttons() (+18 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.09
Nodes (7): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Service, TaskTracker.Api.Repositories, GroupTaskCounts, BatchOrder

### Community 29 - "Task Service Recurrence Tests"
Cohesion: 0.09
Nodes (3): AuthOffTests, TaskServiceTests, WebAppHostingTests

### Community 31 - "place-tasks.test.ts"
Cohesion: 0.09
Nodes (27): Review Focus, Task 12: Final check and notes, Task 3: Group layout, Task 4: Placing cards, Task 5: Viewport maths, cardBlock(), chainsOf(), join() (+19 more)

### Community 34 - "lib/groups.ts"
Cohesion: 0.10
Nodes (23): archived, groups, chosenGroupNames(), chosenMilestoneName(), groupOptions(), GroupRow, groupsOf(), groupTree() (+15 more)

### Community 35 - "HashSet"
Cohesion: 0.13
Nodes (5): HistoryRequest, CompletedAt, CreatedAt, GroupMembership, TaskTree

### Community 36 - "Func"
Cohesion: 0.10
Nodes (4): DbErrors, ListLoggerProvider, ListLogger, WebRootFilter

### Community 37 - "colors.ts"
Cohesion: 0.08
Nodes (37): Task 4: Colours and marks (pure), Task 9: Shared components, colors, { groups, size = 16 }, names, chromaOf(), closestGroup(), colorDistance() (+29 more)

### Community 38 - "viewport.ts"
Cohesion: 0.06
Nodes (58): CARD_ZOOM, coastStep(), distance(), FIT_PADDING, FLIGHT_MS, flightAt(), focusRect(), gesture() (+50 more)

### Community 39 - "pointer.svelte.test.ts"
Cohesion: 0.07
Nodes (20): groupParents(), map, pointIn(), onsurfacepointerdown(), MapPointer, modified(), PointerHost, at() (+12 more)

### Community 40 - "GroupRequest"
Cohesion: 0.11
Nodes (16): GroupRequest, Archived, Color, Description, Links, Name, ParentId, LinkDto (+8 more)

### Community 41 - "groups-layout.ts"
Cohesion: 0.05
Nodes (69): Task 1: Geometry, Task 2: Regions (where a card may go), aboveLabelWidth(), boxLabelArea(), drawOrder(), depth(), groupCss(), labelArea() (+61 more)

### Community 42 - "StatusMovesWorkflowTests"
Cohesion: 0.14
Nodes (4): WaitRequest, FollowUpDate, WaitingOn, StatusMovesWorkflowTests

### Community 43 - "Test Infrastructure Imports"
Cohesion: 0.11
Nodes (4): TaskTracker.Tests, TaskTracker.Api.Data, SaveGuard, TestWebRoot

### Community 44 - "TaskWorkflow.CopyAsync"
Cohesion: 0.07
Nodes (23): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, TaskDependency (+15 more)

### Community 46 - "IClassFixture"
Cohesion: 0.06
Nodes (10): AuthOnTests, CalendarWithAuthTests, Factory, CorsAllowListTests, CorsDefaultTests, FixedWindowRateLimitTests, RateLimitBeforeAuthTests, RateLimitOffTests (+2 more)

### Community 47 - "ProgressAndAssigneeRuleTests"
Cohesion: 0.16
Nodes (3): SetTaskAssigneeRequest, Assignee, ProgressAndAssigneeRuleTests

### Community 48 - "Dashboard.svelte"
Cohesion: 0.08
Nodes (41): Task 11: Dashboard view, Task 7: Map state (layout, tasks, stats), countTasks(), listTasks(), empty, hasGroups, show, { where = 'page' } (+33 more)

### Community 49 - "drag.ts"
Cohesion: 0.09
Nodes (33): DRAG_THRESHOLD, dragNote(), DropPreview, dropText(), echoNotes(), EDGE_SPEED, EDGE_ZONE, edgeVelocity() (+25 more)

### Community 52 - "HardenedApiFactory"
Cohesion: 0.07
Nodes (18): AccountsTests, AuthEnvironmentVariableStyleTests, Factory, Factory, AllowedHostsTests, Factory, Factory, HardenedApiFactory (+10 more)

### Community 54 - "place-tasks.ts"
Cohesion: 0.11
Nodes (22): Task 9: Selecting and adding to groups (rules and state), Task 2: Tall cards on the map, boxAt(), cardsInRect(), groupsAt(), ARROW_KEYS, mapShortcut(), selectionBounds() (+14 more)

### Community 57 - "status-changes.svelte.ts"
Cohesion: 0.04
Nodes (124): Task 3: Loading and writing, Task 4: The popover, Task 6: Status changes with undo, Task 7: The open task, addNote(), completeTask(), Completion, CopyOptions (+116 more)

### Community 59 - "IReadOnlyList"
Cohesion: 0.08
Nodes (14): CompletionListResponse, ImportResponse, NoteRequest, Body, Kind, INoteRepository, NotePage, NoteRepository (+6 more)

### Community 60 - "IEnumerable"
Cohesion: 0.13
Nodes (8): BulkCompleteRequest, Ids, Note, NoPathSeparatorAttribute, ReminderDto, MinutesBefore, Of, ReminderMappings

### Community 61 - "Import Input Formatter"
Cohesion: 0.13
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "FilterBar.svelte"
Cohesion: 0.05
Nodes (60): Task 3: View and filter logic (pure), band, { priority }, addressOf(), dayIn(), DUE_NAMES, filterFromAddress(), idIn() (+52 more)

### Community 63 - "map.test.ts"
Cohesion: 0.14
Nodes (20): gate(), group(), groupOf(), instantApi(), isCount(), isSample(), json(), laidOut() (+12 more)

### Community 64 - "TaskPatchRequest"
Cohesion: 0.07
Nodes (26): TaskPatchRequest, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, Latitude (+18 more)

### Community 65 - "NuGet Packages"
Cohesion: 0.12
Nodes (15): coverlet.collector (6.0.2), Ical.Net (5.2.4), Microsoft.AspNetCore.Identity.EntityFrameworkCore (9.0.23), Microsoft.AspNetCore.Mvc.Testing (9.0.23), Microsoft.AspNetCore.OpenApi (9.0.22), Microsoft.EntityFrameworkCore.SqlServer (9.0.23), Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore (9.0.23), Microsoft.NET.Test.Sdk (17.12.0) (+7 more)

### Community 66 - "manage.svelte.ts"
Cohesion: 0.04
Nodes (82): updateGroup(), deleteMilestone(), getMilestone(), listMilestones(), reachMilestone(), updateMilestone(), writing(), Milestone (+74 more)

### Community 67 - "Web app structure and first screens"
Cohesion: 0.11
Nodes (17): Anti-goals, API changes that may come later (not in this round, ask the owner first), Approaches, Decided by the owner, Folder structure, Folders, routing and state (my calls, not discussed with the owner), Goals, Group map behaviour (+9 more)

### Community 68 - "Links.svelte"
Cohesion: 0.18
Nodes (12): add(), check(), clean(), draft, editing, label, links, problem (+4 more)

### Community 69 - "Launch Settings"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 70 - "TaskWorkflow.ImportAsync"
Cohesion: 0.28
Nodes (5): ImportRequest, CreateMissing, Tasks, ImportOutcome, ImportWorkflowTests

### Community 71 - "TaskPersistenceTests"
Cohesion: 0.18
Nodes (4): TaskGroup, GroupId, TaskId, TaskPersistenceTests

### Community 73 - "TaskInput"
Cohesion: 0.07
Nodes (25): TaskInput, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, Latitude (+17 more)

### Community 74 - "RankWorkflowTests"
Cohesion: 0.16
Nodes (8): MovePosition, First, Last, MoveTaskRequest, After, Before, Position, RankWorkflowTests

### Community 75 - "ImportNoteRequest"
Cohesion: 0.40
Nodes (4): ImportNoteRequest, Body, CreatedAt, Kind

### Community 76 - "ImportNode"
Cohesion: 0.13
Nodes (14): ImportNode, Blockers, Children, GroupIds, Index, Key, MilestoneId, Parent (+6 more)

### Community 77 - "Group"
Cohesion: 0.11
Nodes (11): GroupMappings, Group, Archived, Color, Description, Id, Links, Name (+3 more)

### Community 78 - "StatusType"
Cohesion: 0.13
Nodes (10): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+2 more)

### Community 79 - "IReadOnlyCollection"
Cohesion: 0.02
Nodes (62): SetTaskBlockedByRequest, BlockedBy, TaskItem, Assignee, CompletionCount, Dependencies, Description, DueDate (+54 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 81 - "TaskPatchDtoTests"
Cohesion: 0.12
Nodes (3): TaskMappings, TaskPatchMappings, TaskPatchDtoTests

### Community 82 - "CalendarApiTests"
Cohesion: 0.19
Nodes (3): CalendarFeedResponse, CalendarTokenResponse, CalendarApiTests

### Community 85 - "DateTime"
Cohesion: 0.12
Nodes (6): RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs, LastOccurrenceException, TaskService, Step

### Community 86 - "AddToGroupPopover.svelte"
Cohesion: 0.14
Nodes (18): onkeydown(), add(), blocked, groupsById, matches, notShown, onBoard, onsubmit() (+10 more)

### Community 87 - "App.svelte"
Cohesion: 0.11
Nodes (28): Task 8: App shell, load(), onsignedin(), { retry = true }, retrying, tryAgain(), loadReference(), stubApi() (+20 more)

### Community 88 - "card-content.ts"
Cohesion: 0.16
Nodes (10): CardContent, cardContent(), cardRows(), EXTRA_LINES, showsContent(), Source, link, groupWeights() (+2 more)

### Community 89 - "LinkDto"
Cohesion: 0.22
Nodes (8): Global Constraints, Review Focus, ✓ Task 2: Centred popovers and the wide window, ✓ Task 3: Quick add, ✓ Task 4: Notes, links, history, ✓ Task 5: The remaining fields, ✓ Task 6: Delete and duplicate, then check, Web task window Implementation Plan

### Community 90 - "ApiKeyAuthentication.cs"
Cohesion: 0.07
Nodes (8): TaskTracker.Api.Hardening, AccountsExtensions, ApiKeyDefaults, HttpCurrentUser, Id, NoCurrentUser, Id, Program

### Community 91 - "Web: open, edit and move tasks"
Cohesion: 0.15
Nodes (12): Anti-goals, Approaches, Behaviour, Cards that show their content, Decided by the owner (2026-12-03), Goals, Intent and why, My calls (not discussed with the owner) (+4 more)

### Community 92 - "compilerOptions"
Cohesion: 0.14
Nodes (13): @tsconfig/svelte/tsconfig.json, compilerOptions, allowArbitraryExtensions, allowJs, checkJs, module, moduleDetection, noEmit (+5 more)

### Community 93 - "ReminderRuleTests"
Cohesion: 0.15
Nodes (6): ETags, Reminder, ReminderAnchor, Due, Scheduled, ReminderRuleTests

### Community 94 - "ShortcutTip.svelte"
Cohesion: 0.22
Nodes (13): { combo }, Combo, comboOf(), KEY_NAMES, ShortcutGroup, SHORTCUTS, tipName(), hide() (+5 more)

### Community 95 - "GroupRect.svelte"
Cohesion: 0.13
Nodes (14): FADE_MS, Lod, GroupStats, colors, {
    group,
    rect,
    stats,
    lod,
    labelArea = rect,
    aboveWidth = labelArea.w,
    hidden = 0,
    target = false,
    boxArea = rect,
    onzoom,
  }, highlighted, milestone, name (+6 more)

### Community 96 - "TaskCard.svelte"
Cohesion: 0.05
Nodes (42): Global Constraints, Web Group map: Implementation Plan, Global Constraints, Review Focus, Task 1: Counting, Task 2: "2 of 5" on cards, Task 5: Records, Web subtasks Implementation Plan (+34 more)

### Community 97 - "DateTime"
Cohesion: 0.12
Nodes (7): CalendarRepository, ICalendarRepository, CalendarDates, Both, Due, Scheduled, CalendarFile

### Community 99 - "group-changes.svelte.ts"
Cohesion: 0.05
Nodes (73): Task 2: API layer, Task 7: Shared state, Task 10: Selecting and dragging in the view, Task 11: Removing, keyboard, search, cached layout, Constraints, api, ChangedElsewhereError, createApi() (+65 more)

### Community 101 - "submit.svelte.ts"
Cohesion: 0.05
Nodes (75): Task 10: Add popovers and Filter popover, Task 5: Form drafts and validation (pure), createGroup(), createMilestone(), NewGroup, NewMilestone, { size = 14 }, dayLabel() (+67 more)

### Community 102 - "schema.d.ts"
Cohesion: 0.07
Nodes (51): RFC-7396, Task 1: Branch, folder skeleton, move Login, ✓ Task 1: Form rules, components, $defs, operations, paths, webhooks (+43 more)

### Community 103 - "ApiFixture.cs"
Cohesion: 0.40
Nodes (4): Decided, Intent, My calls, Web: top bar, filters, dashboard and add forms

### Community 104 - "ApiKeyAuthentication.cs"
Cohesion: 0.07
Nodes (3): TaskTracker.Api.Formatters, RateLimitHardening, ErrorHandlingExtensions

### Community 105 - "UpdateTaskRequest"
Cohesion: 0.14
Nodes (6): UpdateTaskRequest, Status, HistoryModel, CompletedAt, CreatedAt, UpdatedAt

### Community 107 - "seek.svelte.ts"
Cohesion: 0.21
Nodes (5): cancelFind(), filtering(), Seek, SeekHost, setup()

### Community 109 - "TaskCompletion"
Cohesion: 0.15
Nodes (10): CompletionMappings, CompletionResponse, TaskCompletion, CompletedAt, DueDate, Id, Note, ScheduledDate (+2 more)

### Community 112 - "Dropdown.svelte"
Cohesion: 0.24
Nodes (8): close(), {
    label,
    children,
    class: className = '',
    title,
    disabled = false,
    filled = false,
  }, onkeydown(), open, panel, panelId, place, toggle()

### Community 113 - "BlockedByField.svelte"
Cohesion: 0.25
Nodes (8): add(), choices, {
    ids = $bindable(),
    selfId = null,
    disabled = false,
  }, onkeydown(), query, results, searched, titles

### Community 118 - "README.md"
Cohesion: 0.40
Nodes (4): Folder guide, Opening, editing and moving tasks, TaskTracker.Web, The Group map

### Community 119 - "ConcurrencyApiTests"
Cohesion: 0.14
Nodes (3): GroupResponse, ConcurrencyApiTests, LinksApiTests

### Community 120 - "ApiKeyAuthenticationHandler"
Cohesion: 0.04
Nodes (21): TaskTracker.Api.Hosting, AccountEndpoints, AccountDefaults, ApiKeyAuthenticationHandler, ApiKeyAuthorizationHandler, ApiKeyExtensions, ApiKeyRequirement, ApiKeyStore (+13 more)

### Community 121 - "Web: the task window and quick add"
Cohesion: 0.25
Nodes (7): Anti-goals, Approaches, Goals, Intent and why, Non-goals, Rules the builder must keep, Web: the task window and quick add

### Community 122 - "TimeProvider"
Cohesion: 0.09
Nodes (15): TimeZoneHardening, ZonedTimeProvider, LocalTimeZone, TimestampFrequency, TestClock, LocalTimeZone, Now, FixedClock (+7 more)

### Community 123 - "ProblemKind"
Cohesion: 0.40
Nodes (5): ProblemKind, Conflict, NotFound, PreconditionFailed, Validation

### Community 124 - "TaskSort"
Cohesion: 0.17
Nodes (11): SortOrder, Asc, Desc, TaskSort, CreatedAt, DueDate, Priority, Rank (+3 more)

### Community 125 - "API V0.3.0: subtask counts, locations, calendar"
Cohesion: 0.18
Nodes (10): Anti-goals, API V0.3.0: subtask counts, locations, calendar, Approaches, Behaviour, Data, Goals, Intent and why, My calls (not discussed with the owner) (+2 more)

### Community 128 - "Web: subtasks"
Cohesion: 0.22
Nodes (8): Anti-goals, Approaches, Behaviour, Goals, Intent and why, Non-goals, Web: subtasks, What is left to the builder

### Community 134 - "RepeatFrom"
Cohesion: 0.50
Nodes (3): RepeatFrom, Completion, Schedule

### Community 135 - "SearchScope"
Cohesion: 0.50
Nodes (3): SearchScope, Title, TitleAndDescription

## Knowledge Gaps
- **350 isolated node(s):** `Now`, `Note`, `LocalTimeZone`, `RFC-7396`, `Index` (+345 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1265 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **30 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StatusType` connect `StatusType` to `ActionResult`, `group-changes.svelte.ts`, `Task Workflow & Groups`, `UpdateTaskRequest`, `RankWorkflowTests`, `Rank & Ordering Tests`, `TaskWorkflow.CopyAsync`, `CreateDoneApiTests`, `MilestoneWorkflowTests`, `IReadOnlyCollection`, `Bulk Complete API Tests`, `StatusMovesWorkflowTests`, `task-popover.svelte.ts`, `DTO Namespace Imports`, `WaitingAndReviewApiTests`, `Task Service Recurrence Tests`?**
  _High betweenness centrality (0.221) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Now`, `Note`, `LocalTimeZone` to the rest of the system?**
  _350 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `health.svelte.ts` be split into smaller, more focused modules?**
  _Cohesion score 0.1383399209486166 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `group-changes.svelte.ts` to `status-changes.svelte.ts`, `BoardColumn.svelte`, `StatusType`?**
  _High betweenness centrality (0.219) - this node is a cross-community bridge._
- **Should `ActionResult` be split into smaller, more focused modules?**
  _Cohesion score 0.0817317025820229 - nodes in this community are weakly interconnected._
- **Why does `Task 5: Form drafts and validation (pure)` connect `submit.svelte.ts` to `GroupRequest`, `BoardColumn.svelte`, `MilestoneWorkflowTests`?**
  _High betweenness centrality (0.217) - this node is a cross-community bridge._