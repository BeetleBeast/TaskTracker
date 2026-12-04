# Graph Report - TaskTracker  (2026-12-04)

## Corpus Check
- 395 files · ~313,106 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 4883 nodes · 17711 edges · 131 communities (99 shown, 32 thin omitted)
- Extraction: 92% EXTRACTED · 8% INFERRED · 0% AMBIGUOUS · INFERRED: 1347 edges (avg confidence: 0.85)
- Token cost: 109,739 input · 0 output

## Graph Freshness
- Built from commit: `de385e17`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Dashboard.svelte
- ActionResult
- types.ts
- TaskWorkflow
- Milestone API Tests
- Task Workflow & Groups
- health.svelte.ts
- Task Copy Tests
- NotesApiTests
- TaskDbContext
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
- Task
- map.svelte.ts
- TasksApiTests
- TaskTracker.Api.Model
- Task Service Recurrence Tests
- TestSqlServer.CreateDatabaseAsync
- CompletionsApiTests
- TaskItem
- TasksApiTests.Create
- Move Position DTOs
- TasksController.GetAll
- Milestone
- colors.ts
- viewport.ts
- pointer.svelte.ts
- LinksRuleTests
- groups-layout.ts
- StatusMovesWorkflowTests
- Test Infrastructure Imports
- TaskWorkflow.CopyAsync
- GroupRequest
- IClassFixture
- Progress & Assignee Rules
- SearchBox.svelte
- AccountSignInTests
- ApiKeyExtensions.AddApiKeyAuth
- HardenedApiFactory
- ApiKeyAuthenticationHandler
- geometry.ts
- vitest
- OperabilityApiTests
- status-changes.svelte.ts
- TaskMappings.ToResponse
- AddToGroupPopover.svelte
- ApiFixture
- Import Input Formatter
- FilterBar.svelte
- map.test.ts
- TaskPatchRequest
- NuGet Packages
- manage.svelte.ts
- Web app structure and first screens
- WebAppHostingTests
- Launch Settings
- TaskWorkflow.ImportAsync
- BlockedByField.svelte
- TaskInput
- ImportNoteRequest
- ImportNode
- Group
- createEditor
- IReadOnlyCollection
- compilerOptions
- microsoft_aspnetcore_mvc
- RecurrenceLimitApiTests
- Copilot Instructions
- License
- DateTime
- ProblemKind
- Ranks
- LinkDto
- Web: open, edit and move tasks
- compilerOptions
- ShortcutTip.svelte
- card-content.ts
- CalendarRepository
- group-changes.svelte.ts
- RecurrenceLimitTests
- submit.svelte.ts
- schema.d.ts
- ApiFixture.cs
- ApiKeyAuthentication.cs
- ErrorHandlingExtensions.AddApiErrorHandling
- CopyNode
- GroupTaskCounts.cs
- CLAUDE.md
- TaskPatchDtoTests
- TaskService.cs
- StatusType
- CompletionsApiTests
- Review Focus
- tsconfig.json
- README.md
- ConcurrencyApiTests
- ApiKeyAuthorizationHandler
- Web: the task window and quick add
- TimeProvider
- TaskSort
- API V0.3.0: subtask counts, locations, calendar
- RateLimitOptions
- TaskCompletion
- Web: subtasks
- HardeningExtensions.UseApiHardening
- RepeatFrom
- SearchScope
- TaskCard.svelte
- Dropdown.svelte
- CalendarDates
- HealthExtensions
- memory
- Options

## God Nodes (most connected - your core abstractions)
1. `TaskItem` - 185 edges
2. `TaskResponse` - 154 edges
3. `TasksApiTests` - 140 edges
4. `TaskTracker.Api.Model` - 105 edges
5. `TaskWorkflow` - 93 edges
6. `TaskTracker.Api.Dtos` - 86 edges
7. `FakeTaskRepository` - 82 edges
8. `vitest` - 74 edges
9. `MilestonesApiTests` - 72 edges
10. `CopyApiTests` - 67 edges

## Surprising Connections (you probably didn't know these)
- `Task 1: Counting` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-subtasks.md → TaskTracker.Web/src/api/tasks.ts
- `Task 5: Form and patch (pure)` --references--> `rebase()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/task-edit.ts
- `Task 2: "2 of 5" on cards` --references--> `progressLabel()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-subtasks.md → TaskTracker.Web/src/lib/subtasks.ts
- `Task 7: Shared state` --references--> `UnauthorizedError`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/api/client.ts
- `Task 9: Selecting and adding to groups (rules and state)` --references--> `UnauthorizedError`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-group-map.md → TaskTracker.Web/src/api/client.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (131 total, 32 thin omitted)

### Community 0 - "Dashboard.svelte"
Cohesion: 0.07
Nodes (47): Task 11: Dashboard view, Task 7: Map state (layout, tasks, stats), countTasks(), listTasks(), empty, hasGroups, show, { where = 'page' } (+39 more)

### Community 1 - "ActionResult"
Cohesion: 0.08
Nodes (13): ApiControllerBase, CalendarController, GroupsController, MilestonesController, NotesController, ServiceResultExtensions, TagsController, TasksController (+5 more)

### Community 2 - "types.ts"
Cohesion: 0.04
Nodes (69): Task 12: Board view, Task 6: Dashboard and Board logic (pure), Task 6: Hints and loading rules (pure), Global Constraints, Review Focus, Task 10: Board drag, Task 11: End to end, notes, review, Task 1: Card content (+61 more)

### Community 3 - "TaskWorkflow"
Cohesion: 0.04
Nodes (40): CreateTaskRequest, CompletedAt, CreatedAt, Status, HistoryModel, CompletedAt, CreatedAt, UpdatedAt (+32 more)

### Community 6 - "health.svelte.ts"
Cohesion: 0.12
Nodes (16): busy, email, error, { onsignedin }, password, submit(), diagnose(), Problem (+8 more)

### Community 7 - "Task Copy Tests"
Cohesion: 0.11
Nodes (3): CopyTaskResponse, ImportResponse, CopyApiTests

### Community 8 - "NotesApiTests"
Cohesion: 0.21
Nodes (3): NoteListResponse, NoteResponse, NotesApiTests

### Community 9 - "TaskDbContext"
Cohesion: 0.11
Nodes (25): DRAG_THRESHOLD, dragNote(), DropPreview, dropText(), echoNotes(), EDGE_SPEED, EDGE_ZONE, edgeVelocity() (+17 more)

### Community 10 - "TaskResponse"
Cohesion: 0.06
Nodes (5): TaskListResponse, TaskResponse, DependenciesApiTests, RankApiTests, RemindersApiTests

### Community 11 - "Rank & Ordering Tests"
Cohesion: 0.10
Nodes (4): UpdateTaskRequest, Status, ETagTests, TaskDtoTests

### Community 12 - "MilestoneWorkflowTests"
Cohesion: 0.08
Nodes (15): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate (+7 more)

### Community 14 - "ImportNames"
Cohesion: 0.12
Nodes (7): GroupName, MilestoneName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 15 - "Bulk Complete API Tests"
Cohesion: 0.09
Nodes (4): CommandCounter, Count, BulkCompleteApiTests, SaveGate

### Community 17 - "ImportTaskRequest"
Cohesion: 0.07
Nodes (29): ImportTaskRequest, Assignee, BlockedBy, CompletedAt, CreatedAt, Description, DueDate, FollowUpDate (+21 more)

### Community 18 - "task-popover.svelte.ts"
Cohesion: 0.05
Nodes (25): SetTaskBlockedByRequest, BlockedBy, SetTaskMilestoneRequest, MilestoneId, ServiceProblem, Detail, Errors, Kind (+17 more)

### Community 19 - "DTO Namespace Imports"
Cohesion: 0.09
Nodes (3): TaskTracker.Api.Dtos, ReachMilestoneRequest, MoveOpenTasksTo

### Community 20 - "GroupMap.svelte"
Cohesion: 0.04
Nodes (63): expired, {
    message,
    lasting = false,
    onundo,
    shortcut,
  }, isTextEntry(), aboveLabelWidth(), drawOrder(), labelArea(), milestoneText(), overlapAreas() (+55 more)

### Community 21 - "HttpClient"
Cohesion: 0.21
Nodes (3): AccountTool, AppUser, OwnerSeamTests

### Community 22 - "README Concepts"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.07
Nodes (34): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+26 more)

### Community 25 - "Task"
Cohesion: 0.07
Nodes (15): GroupLink, GroupRepository, GroupTaskCount, GroupMilestones, GroupParentLink, GroupWithCount, Milestones, IGroupRepository (+7 more)

### Community 26 - "map.svelte.ts"
Cohesion: 0.04
Nodes (77): browserStorage(), coversExactly(), isRect(), loadLayout(), saveLayout(), structureKey(), broken, rects (+69 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.10
Nodes (7): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Service, TaskTracker.Api.Repositories, GroupTaskCounts, BatchOrder

### Community 31 - "CompletionsApiTests"
Cohesion: 0.07
Nodes (13): TaskDbContext, CalendarFeeds, Completions, Dependencies, Groups, Milestones, Notes, TaskGroups (+5 more)

### Community 32 - "TaskItem"
Cohesion: 0.07
Nodes (3): AuthOffTests, BatchOrderTests, ProgressAndAssigneeApiTests

### Community 34 - "Move Position DTOs"
Cohesion: 0.16
Nodes (8): MovePosition, First, Last, MoveTaskRequest, After, Before, Position, RankWorkflowTests

### Community 35 - "TasksController.GetAll"
Cohesion: 0.07
Nodes (7): HistoryRequest, CompletedAt, CreatedAt, GroupMembership, GroupTree, TaskFilter, TaskPage

### Community 36 - "Milestone"
Cohesion: 0.06
Nodes (21): ICurrentUser, Id, Milestone, Description, GroupId, Id, Kind, Name (+13 more)

### Community 37 - "colors.ts"
Cohesion: 0.06
Nodes (45): Task 4: Colours and marks (pure), Task 9: Shared components, Global Constraints, Web Group map: Implementation Plan, colors, { groups, size = 16 }, names, chromaOf() (+37 more)

### Community 38 - "viewport.ts"
Cohesion: 0.07
Nodes (45): Task 8: Map view (rendering, pan, zoom, key, minimap), distance(), FIT_PADDING, FLIGHT_MS, flightAt(), focusRect(), gesture(), keyViewport() (+37 more)

### Community 39 - "pointer.svelte.ts"
Cohesion: 0.07
Nodes (28): groupParents(), clearOnEscape(), clearSelection(), select(), selected, selectMany(), selectOnClick(), toggle() (+20 more)

### Community 40 - "LinksRuleTests"
Cohesion: 0.10
Nodes (16): GroupMappings, GroupRequest, Archived, Color, Description, Links, Name, ParentId (+8 more)

### Community 41 - "groups-layout.ts"
Cohesion: 0.14
Nodes (20): Block, cardBlock(), chainsOf(), join(), order(), root(), cleanWeight(), drawnParents() (+12 more)

### Community 42 - "StatusMovesWorkflowTests"
Cohesion: 0.14
Nodes (4): WaitRequest, FollowUpDate, WaitingOn, StatusMovesWorkflowTests

### Community 43 - "Test Infrastructure Imports"
Cohesion: 0.11
Nodes (4): TaskTracker.Tests, TaskTracker.Api.Data, SaveGuard, TestWebRoot

### Community 44 - "TaskWorkflow.CopyAsync"
Cohesion: 0.17
Nodes (11): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, TaskDependency (+3 more)

### Community 45 - "GroupRequest"
Cohesion: 0.09
Nodes (25): archived, groups, chosenGroupNames(), chosenMilestoneName(), groupOptions(), GroupRow, groupsOf(), groupTree() (+17 more)

### Community 46 - "IClassFixture"
Cohesion: 0.07
Nodes (9): AuthOnTests, CalendarWithAuthTests, Factory, CorsAllowListTests, CorsDefaultTests, FixedWindowRateLimitTests, RateLimitBeforeAuthTests, RateLimitOffTests (+1 more)

### Community 47 - "Progress & Assignee Rules"
Cohesion: 0.14
Nodes (3): SetTaskAssigneeRequest, Assignee, ProgressAndAssigneeRuleTests

### Community 48 - "SearchBox.svelte"
Cohesion: 0.06
Nodes (33): matchGroups(), notFoundText(), offMapReason(), quoted(), resultHint(), Searched, task, buttons() (+25 more)

### Community 52 - "HardenedApiFactory"
Cohesion: 0.10
Nodes (14): AccountsTests, AuthEnvironmentVariableStyleTests, Factory, Factory, AllowedHostsTests, Factory, Factory, HardenedApiFactory (+6 more)

### Community 53 - "ApiKeyAuthenticationHandler"
Cohesion: 0.10
Nodes (7): AccountEndpoints, AccountDefaults, ApiKeyAuthenticationHandler, ApiKeyExtensions, ApiKeyStore, Count, Enabled

### Community 54 - "geometry.ts"
Cohesion: 0.04
Nodes (81): Review Focus, Task 12: Final check and notes, Task 1: Geometry, Task 2: Regions (where a card may go), Task 3: Group layout, Task 4: Placing cards, Task 5: Viewport maths, Task 9: Selecting and adding to groups (rules and state) (+73 more)

### Community 55 - "vitest"
Cohesion: 0.04
Nodes (88): Task 8: App shell, Task 4: The popover, svelte, vitest, api, createApi(), reportTo(), throwOnAuthAndConflict (+80 more)

### Community 57 - "status-changes.svelte.ts"
Cohesion: 0.04
Nodes (91): Task 2: API layer, Task 7: The open task, Constraints, ChangedElsewhereError, ifMatch(), addNote(), completeTask(), Completion (+83 more)

### Community 58 - "TaskMappings.ToResponse"
Cohesion: 0.18
Nodes (5): Reminder, ReminderAnchor, Due, Scheduled, ReminderRuleTests

### Community 59 - "AddToGroupPopover.svelte"
Cohesion: 0.07
Nodes (23): NoteRequest, Body, Kind, NoteMappings, NoteKind, Decision, Feedback, Log (+15 more)

### Community 60 - "ApiFixture"
Cohesion: 0.13
Nodes (7): Program, ApiFixture, Clock, Commands, SaveGate, ListLoggerProvider, WebRootFilter

### Community 61 - "Import Input Formatter"
Cohesion: 0.13
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "FilterBar.svelte"
Cohesion: 0.07
Nodes (51): Task 3: View and filter logic (pure), addressOf(), dayIn(), DUE_NAMES, filterFromAddress(), idIn(), queryOf(), read() (+43 more)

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
Nodes (82): deleteGroup(), getGroup(), updateGroup(), writing(), deleteMilestone(), getMilestone(), listMilestones(), reachMilestone() (+74 more)

### Community 67 - "Web app structure and first screens"
Cohesion: 0.11
Nodes (17): Anti-goals, API changes that may come later (not in this round, ask the owner first), Approaches, Decided by the owner, Folder structure, Folders, routing and state (my calls, not discussed with the owner), Goals, Group map behaviour (+9 more)

### Community 68 - "WebAppHostingTests"
Cohesion: 0.11
Nodes (4): WebAppHostingTests, Accounts, Keyed, Open

### Community 69 - "Launch Settings"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 70 - "TaskWorkflow.ImportAsync"
Cohesion: 0.30
Nodes (5): ImportRequest, CreateMissing, Tasks, ImportOutcome, ImportWorkflowTests

### Community 72 - "BlockedByField.svelte"
Cohesion: 0.25
Nodes (8): add(), choices, {
    ids = $bindable(),
    selfId = null,
    disabled = false,
  }, onkeydown(), query, results, searched, titles

### Community 73 - "TaskInput"
Cohesion: 0.05
Nodes (36): BulkCompleteRequest, Ids, Note, LinkMappings, NoPathSeparatorAttribute, ReminderDto, MinutesBefore, Of (+28 more)

### Community 75 - "ImportNoteRequest"
Cohesion: 0.29
Nodes (4): ImportNoteRequest, Body, CreatedAt, Kind

### Community 76 - "ImportNode"
Cohesion: 0.13
Nodes (14): ImportNode, Blockers, Children, GroupIds, Index, Key, MilestoneId, Parent (+6 more)

### Community 77 - "Group"
Cohesion: 0.08
Nodes (14): Group, Archived, Color, Description, Id, Links, Name, OwnerId (+6 more)

### Community 78 - "createEditor"
Cohesion: 0.16
Nodes (23): Global Constraints, Review Focus, Task 1: Counting, Task 2: "2 of 5" on cards, Task 3: Loading and writing, Task 5: Records, Web subtasks Implementation Plan, loadReference() (+15 more)

### Community 79 - "IReadOnlyCollection"
Cohesion: 0.04
Nodes (26): CompletionPage, ITaskRepository, ParentLink, TagCount, TaskDependencyView, Blocked, SubtaskCount, SubtasksDone (+18 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 85 - "DateTime"
Cohesion: 0.13
Nodes (6): RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs, LastOccurrenceException, TaskService, Step

### Community 86 - "ProblemKind"
Cohesion: 0.40
Nodes (5): ProblemKind, Conflict, NotFound, PreconditionFailed, Validation

### Community 89 - "LinkDto"
Cohesion: 0.22
Nodes (8): Global Constraints, Review Focus, ✓ Task 2: Centred popovers and the wide window, ✓ Task 3: Quick add, ✓ Task 4: Notes, links, history, ✓ Task 5: The remaining fields, ✓ Task 6: Delete and duplicate, then check, Web task window Implementation Plan

### Community 91 - "Web: open, edit and move tasks"
Cohesion: 0.15
Nodes (12): Anti-goals, Approaches, Behaviour, Cards that show their content, Decided by the owner (2026-12-03), Goals, Intent and why, My calls (not discussed with the owner) (+4 more)

### Community 92 - "compilerOptions"
Cohesion: 0.14
Nodes (13): @tsconfig/svelte/tsconfig.json, compilerOptions, allowArbitraryExtensions, allowJs, checkJs, module, moduleDetection, noEmit (+5 more)

### Community 94 - "ShortcutTip.svelte"
Cohesion: 0.22
Nodes (13): { combo }, Combo, comboOf(), KEY_NAMES, ShortcutGroup, SHORTCUTS, tipName(), hide() (+5 more)

### Community 96 - "card-content.ts"
Cohesion: 0.15
Nodes (12): Task 2: Tall cards on the map, CardContent, cardContent(), cardRows(), EXTRA_LINES, showsContent(), Source, link (+4 more)

### Community 99 - "group-changes.svelte.ts"
Cohesion: 0.08
Nodes (49): Task 10: Selecting and dragging in the view, Task 11: Removing, keyboard, search, cached layout, UnauthorizedError, addGroupIds(), applyAddGroups(), BULK_CAP, changedGroups(), DropInterruptedError (+41 more)

### Community 100 - "RecurrenceLimitTests"
Cohesion: 0.25
Nodes (3): RecurrenceLimitTests, FixedClock, LocalTimeZone

### Community 101 - "submit.svelte.ts"
Cohesion: 0.06
Nodes (65): Task 10: Add popovers and Filter popover, Task 5: Form drafts and validation (pure), createGroup(), createMilestone(), NewGroup, NewMilestone, onkeydown(), { size = 14 } (+57 more)

### Community 102 - "schema.d.ts"
Cohesion: 0.09
Nodes (43): ✓ Task 1: Form rules, NewTask, TaskPatch, emptyReminder(), MAX_REMINDERS, MINUTES, minutesOf(), ReminderDto (+35 more)

### Community 103 - "ApiFixture.cs"
Cohesion: 0.40
Nodes (4): Decided, Intent, My calls, Web: top bar, filters, dashboard and add forms

### Community 104 - "ApiKeyAuthentication.cs"
Cohesion: 0.07
Nodes (8): TaskTracker.Api.Hardening, TaskTracker.Api.Formatters, ApiKeyDefaults, RateLimitHardening, HttpCurrentUser, Id, NoCurrentUser, Id

### Community 106 - "CopyNode"
Cohesion: 0.11
Nodes (11): TaskWorkflow, CopyNode, Index, Parent, Path, Place, Request, ShiftFailed (+3 more)

### Community 109 - "TaskPatchDtoTests"
Cohesion: 0.14
Nodes (3): TaskMappings, TaskPatchMappings, TaskPatchDtoTests

### Community 112 - "StatusType"
Cohesion: 0.15
Nodes (10): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+2 more)

### Community 113 - "CompletionsApiTests"
Cohesion: 0.06
Nodes (6): CalendarFeedResponse, CalendarTokenResponse, CalendarApiTests, CompletionsApiTests, LocationApiTests, SubtaskCountApiTests

### Community 114 - "Review Focus"
Cohesion: 0.14
Nodes (12): RFC-7396, Global Constraints, Review Focus, Task 13: Final check and graph, Task 1: Branch, folder skeleton, move Login, Task 7: Shared state, Web app shell, popovers, Dashboard and Board: Implementation Plan, components (+4 more)

### Community 118 - "README.md"
Cohesion: 0.40
Nodes (4): Folder guide, Opening, editing and moving tasks, TaskTracker.Web, The Group map

### Community 119 - "ConcurrencyApiTests"
Cohesion: 0.09
Nodes (5): DbErrors, GroupResponse, ConcurrencyApiTests, ListLogger, LinksApiTests

### Community 121 - "Web: the task window and quick add"
Cohesion: 0.25
Nodes (7): Anti-goals, Approaches, Goals, Intent and why, Non-goals, Rules the builder must keep, Web: the task window and quick add

### Community 122 - "TimeProvider"
Cohesion: 0.10
Nodes (12): ZonedTimeProvider, LocalTimeZone, TimestampFrequency, TestClock, LocalTimeZone, Now, FixedClock, LocalTimeZone (+4 more)

### Community 124 - "TaskSort"
Cohesion: 0.17
Nodes (11): SortOrder, Asc, Desc, TaskSort, CreatedAt, DueDate, Priority, Rank (+3 more)

### Community 125 - "API V0.3.0: subtask counts, locations, calendar"
Cohesion: 0.18
Nodes (10): Anti-goals, API V0.3.0: subtask counts, locations, calendar, Approaches, Behaviour, Data, Goals, Intent and why, My calls (not discussed with the owner) (+2 more)

### Community 126 - "RateLimitOptions"
Cohesion: 0.29
Nodes (7): RateLimitOptions, Enabled, Mode, PermitLimit, QueueLimit, SegmentsPerWindow, WindowSeconds

### Community 127 - "TaskCompletion"
Cohesion: 0.14
Nodes (11): CompletionListResponse, CompletionMappings, CompletionResponse, TaskCompletion, CompletedAt, DueDate, Id, Note (+3 more)

### Community 128 - "Web: subtasks"
Cohesion: 0.22
Nodes (8): Anti-goals, Approaches, Behaviour, Goals, Intent and why, Non-goals, Web: subtasks, What is left to the builder

### Community 131 - "HardeningExtensions.UseApiHardening"
Cohesion: 0.16
Nodes (5): TaskTracker.Api.Hosting, CorsHardening, HardeningExtensions, TimeZoneHardening, WebAppHosting

### Community 134 - "RepeatFrom"
Cohesion: 0.50
Nodes (3): RepeatFrom, Completion, Schedule

### Community 135 - "SearchScope"
Cohesion: 0.50
Nodes (3): SearchScope, Title, TitleAndDescription

### Community 136 - "TaskCard.svelte"
Cohesion: 0.05
Nodes (42): Task 8: Cards, band, { priority }, chipTitle, completable, dimmed, due, extra (+34 more)

### Community 138 - "Dropdown.svelte"
Cohesion: 0.09
Nodes (17): show(), {
    title,
    onclose,
    children,
    size = 'narrow',
  }, titleId, tick(), close(), {
    label,
    children,
    class: className = '',
    title,
    disabled = false,
    filled = false,
  }, onkeydown(), open (+9 more)

### Community 139 - "CalendarDates"
Cohesion: 0.29
Nodes (5): CalendarDates, Both, Due, Scheduled, CalendarFile

## Knowledge Gaps
- **350 isolated node(s):** `Now`, `Note`, `LocalTimeZone`, `RFC-7396`, `Index` (+345 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1229 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **32 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StatusType` connect `StatusType` to `ActionResult`, `Move Position DTOs`, `TaskWorkflow`, `TasksController.GetAll`, `Task Workflow & Groups`, `StatusMovesWorkflowTests`, `Rank & Ordering Tests`, `TaskWorkflow.CopyAsync`, `MilestoneWorkflowTests`, `WaitingAndReviewApiTests`, `Bulk Complete API Tests`, `IReadOnlyCollection`, `task-popover.svelte.ts`, `DTO Namespace Imports`, `status-changes.svelte.ts`, `TasksApiTests`, `Task Service Recurrence Tests`?**
  _High betweenness centrality (0.232) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Now`, `Note`, `LocalTimeZone` to the rest of the system?**
  _350 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Dashboard.svelte` be split into smaller, more focused modules?**
  _Cohesion score 0.07058823529411765 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `status-changes.svelte.ts` to `StatusType`, `Review Focus`, `vitest`?**
  _High betweenness centrality (0.230) - this node is a cross-community bridge._
- **Should `ActionResult` be split into smaller, more focused modules?**
  _Cohesion score 0.0817317025820229 - nodes in this community are weakly interconnected._
- **Why does `Task 5: Form drafts and validation (pure)` connect `submit.svelte.ts` to `LinksRuleTests`, `Review Focus`, `MilestoneWorkflowTests`?**
  _High betweenness centrality (0.186) - this node is a cross-community bridge._