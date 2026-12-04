# Graph Report - TaskTracker  (2026-12-04)

## Corpus Check
- 362 files · ~297,384 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 4644 nodes · 16983 edges · 141 communities (96 shown, 45 thin omitted)
- Extraction: 92% EXTRACTED · 8% INFERRED · 0% AMBIGUOUS · INFERRED: 1329 edges (avg confidence: 0.85)
- Token cost: 109,739 input · 0 output

## Graph Freshness
- Built from commit: `44f384cf`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- AddToGroupPopover.svelte
- ActionResult
- types.ts
- TaskWorkflow
- Milestone API Tests
- Task Workflow & Groups
- Subtasks.svelte
- Task Copy Tests
- NotesApiTests
- TaskDbContext
- TaskResponse
- Rank & Ordering Tests
- Task
- WaitingAndReviewApiTests
- ImportNames
- Bulk Complete API Tests
- Task Patch Tests
- ImportTaskRequest
- task-popover.svelte.ts
- DTO Namespace Imports
- GroupMap.svelte
- TaskDtoTests
- README Concepts
- package.json
- Import API Tests
- Group Request DTO
- map.svelte.ts
- TasksApiTests
- TaskTracker.Api.Model
- Task Service Recurrence Tests
- TestSqlServer.CreateDatabaseAsync
- CompletionsApiTests
- TaskItem
- TasksApiTests.Create
- Move Position DTOs
- HashSet
- Group Response & Concurrency Tests
- colors.ts
- viewport.ts
- pointer.svelte.ts
- LinksRuleTests
- AccountSignInTests
- StatusMovesWorkflowTests
- Test Infrastructure Imports
- TaskWorkflow.CopyAsync
- GroupRequest
- Theory
- Progress & Assignee Rules
- SearchBox.svelte
- drag.ts
- TaskCard.svelte
- ApiKeyExtensions.AddApiKeyAuth
- HardenedApiFactory
- ApiKeyAuthenticationHandler
- TimeProvider
- TaskCard.svelte
- JsonElement
- status-changes.svelte.ts
- TaskMappings.ToResponse
- AddToGroupPopover.svelte
- ApiFixture
- Import Input Formatter
- RecurrenceLimitTests
- map.test.ts
- TaskPatchRequest
- NuGet Packages
- data.svelte.ts
- Web app structure and first screens
- Launch Settings
- HardeningExtensions.UseApiHardening
- TaskService
- loader.ts
- TaskInput
- HttpClient
- TaskWorkflow
- Group
- AccountTool.RunAsync
- IReadOnlyCollection
- compilerOptions
- microsoft_aspnetcore_mvc
- ReminderRuleTests
- Copilot Instructions
- License
- DateTime
- TaskMappings
- TaskPersistenceTests
- LinkDto
- vitest
- Web: open, edit and move tasks
- compilerOptions
- WebAppHostingTests
- Ranks
- BatchOrder.Sort
- card-content.ts
- CalendarRepository
- AuthOnTests
- group-changes.svelte.ts
- RecurrenceLimitTests
- submit.svelte.ts
- schema.d.ts
- ApiFixture.cs
- ApiKeyAuthentication.cs
- ErrorHandlingExtensions.AddApiErrorHandling
- RepeatFrom
- GroupTaskCounts.cs
- CLAUDE.md
- TaskPatchDtoTests
- StatusType
- JsonSerializerOptions
- Review Focus
- tsconfig.json
- README.md
- ConcurrencyApiTests
- ApiKeyAuthorizationHandler
- Web: the task window and quick add
- TimeProvider
- GroupRequest
- TaskSort
- API V0.3.0: subtask counts, locations, calendar
- RateLimitOptions
- Web: subtasks
- LinkDto
- WaitingAndReviewApiTests.The_status_filter_finds_Waiting_and_InReview_tasks
- BulkCompleteWorkflowTests
- AccountEndpoints.MapAccountApi
- ProblemKind
- RepeatFrom
- SearchScope
- NoPathSeparatorAttribute
- WebAppHostingTests.cs
- ImportNoteRequest

## God Nodes (most connected - your core abstractions)
1. `TaskItem` - 185 edges
2. `TaskResponse` - 154 edges
3. `TasksApiTests` - 140 edges
4. `TaskTracker.Api.Model` - 105 edges
5. `TaskWorkflow` - 93 edges
6. `TaskTracker.Api.Dtos` - 86 edges
7. `FakeTaskRepository` - 82 edges
8. `MilestonesApiTests` - 72 edges
9. `CopyApiTests` - 67 edges
10. `DependenciesApiTests` - 64 edges

## Surprising Connections (you probably didn't know these)
- `Task 1: Counting` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-subtasks.md → TaskTracker.Web/src/api/tasks.ts
- `Task 5: Form and patch (pure)` --references--> `rebase()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/task-edit.ts
- `Task 1: Branch, folder skeleton, move Login` --references--> `components`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/api/schema.d.ts
- `Task 3: View and filter logic (pure)` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/api/tasks.ts
- `Task 11: Removing, keyboard, search, cached layout` --references--> `listTasks()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-group-map.md → TaskTracker.Web/src/api/tasks.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (141 total, 45 thin omitted)

### Community 0 - "AddToGroupPopover.svelte"
Cohesion: 0.08
Nodes (51): Task 11: Dashboard view, Task 12: Board view, Task 6: Dashboard and Board logic (pure), Task 6: Hints and loading rules (pure), Task 7: Map state (layout, tasks, stats), countTasks(), listTasks(), TaskQuery (+43 more)

### Community 1 - "ActionResult"
Cohesion: 0.08
Nodes (12): ApiControllerBase, CalendarController, GroupsController, MilestonesController, ServiceResultExtensions, TagsController, TasksController, Now (+4 more)

### Community 2 - "types.ts"
Cohesion: 0.04
Nodes (73): Global Constraints, Review Focus, Task 10: Board drag, Task 11: End to end, notes, review, Task 1: Card content, Task 3: API calls, Task 4: Status moves (pure), Task 5: Form and patch (pure) (+65 more)

### Community 3 - "TaskWorkflow"
Cohesion: 0.04
Nodes (40): HistoryModel, CompletedAt, CreatedAt, UpdatedAt, TaskItem, Assignee, CompletionCount, Dependencies (+32 more)

### Community 5 - "Task Workflow & Groups"
Cohesion: 0.11
Nodes (3): SetTaskGroupsRequest, GroupIds, TaskWorkflowTests

### Community 6 - "Subtasks.svelte"
Cohesion: 0.08
Nodes (20): Global Constraints, Review Focus, Task 1: Counting, Task 2: "2 of 5" on cards, Task 5: Records, Web subtasks Implementation Plan, progressLabel(), tally() (+12 more)

### Community 7 - "Task Copy Tests"
Cohesion: 0.11
Nodes (3): CopyTaskResponse, ImportResponse, CopyApiTests

### Community 8 - "NotesApiTests"
Cohesion: 0.09
Nodes (14): NoteListResponse, NoteMappings, NoteResponse, NoteKind, Decision, Feedback, Log, TaskNote (+6 more)

### Community 9 - "TaskDbContext"
Cohesion: 0.12
Nodes (24): DRAG_THRESHOLD, dragNote(), DropPreview, dropText(), echoNotes(), EDGE_SPEED, EDGE_ZONE, edgeVelocity() (+16 more)

### Community 10 - "TaskResponse"
Cohesion: 0.06
Nodes (5): TaskListResponse, TaskResponse, DependenciesApiTests, RankApiTests, RemindersApiTests

### Community 11 - "Rank & Ordering Tests"
Cohesion: 0.12
Nodes (3): UpdateTaskRequest, Status, TaskDtoTests

### Community 12 - "Task"
Cohesion: 0.05
Nodes (34): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate (+26 more)

### Community 14 - "ImportNames"
Cohesion: 0.12
Nodes (7): GroupName, MilestoneName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 17 - "ImportTaskRequest"
Cohesion: 0.07
Nodes (29): ImportTaskRequest, Assignee, BlockedBy, CompletedAt, CreatedAt, Description, DueDate, FollowUpDate (+21 more)

### Community 18 - "task-popover.svelte.ts"
Cohesion: 0.06
Nodes (24): SetTaskBlockedByRequest, BlockedBy, SetTaskMilestoneRequest, MilestoneId, ServiceProblem, Detail, Errors, Kind (+16 more)

### Community 19 - "DTO Namespace Imports"
Cohesion: 0.08
Nodes (3): TaskTracker.Api.Dtos, ReachMilestoneRequest, MoveOpenTasksTo

### Community 20 - "GroupMap.svelte"
Cohesion: 0.04
Nodes (56): onkeydown(), isTextEntry(), aboveLabelWidth(), drawOrder(), labelArea(), milestoneText(), overlapAreas(), Parents (+48 more)

### Community 22 - "README Concepts"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.07
Nodes (34): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+26 more)

### Community 24 - "Import API Tests"
Cohesion: 0.05
Nodes (17): AuthOffTests, Factory, CalendarWithAuthTests, Factory, CorsDefaultTests, Factory, ImportApiTests, FixedWindowRateLimitTests (+9 more)

### Community 25 - "Group Request DTO"
Cohesion: 0.05
Nodes (16): ICurrentUser, Id, GroupLink, GroupRepository, GroupMilestones, GroupParentLink, GroupWithCount, Milestones (+8 more)

### Community 26 - "map.svelte.ts"
Cohesion: 0.06
Nodes (57): OverlapHint, hintsFromTasks(), browserStorage(), coversExactly(), isRect(), loadLayout(), saveLayout(), structureKey() (+49 more)

### Community 27 - "TasksApiTests"
Cohesion: 0.10
Nodes (12): CompletionListResponse, CompletionMappings, CompletionResponse, TaskCompletion, CompletedAt, DueDate, Id, Note (+4 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.10
Nodes (8): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Infrastructure, TaskTracker.Api.Service, TaskTracker.Api.Repositories, TaskTracker.Tests, BatchOrder

### Community 31 - "CompletionsApiTests"
Cohesion: 0.07
Nodes (13): TaskDbContext, CalendarFeeds, Completions, Dependencies, Groups, Milestones, Notes, TaskGroups (+5 more)

### Community 34 - "Move Position DTOs"
Cohesion: 0.17
Nodes (8): MovePosition, First, Last, MoveTaskRequest, After, Before, Position, RankWorkflowTests

### Community 35 - "HashSet"
Cohesion: 0.07
Nodes (8): HistoryRequest, CompletedAt, CreatedAt, GroupMembership, GroupTree, GroupTaskCounts, TaskFilter, TaskPage

### Community 36 - "Group Response & Concurrency Tests"
Cohesion: 0.28
Nodes (5): ImportRequest, CreateMissing, Tasks, ImportOutcome, ImportWorkflowTests

### Community 37 - "colors.ts"
Cohesion: 0.08
Nodes (34): Task 4: Colours and marks (pure), Task 9: Shared components, Global Constraints, Web Group map: Implementation Plan, colors, { groups, size = 16 }, names, chromaOf() (+26 more)

### Community 38 - "viewport.ts"
Cohesion: 0.06
Nodes (51): Task 8: Map view (rendering, pan, zoom, key, minimap), vitest, distance(), FIT_PADDING, FLIGHT_MS, flightAt(), focusRect(), gesture() (+43 more)

### Community 39 - "pointer.svelte.ts"
Cohesion: 0.07
Nodes (28): groupParents(), clearOnEscape(), clearSelection(), select(), selected, selectMany(), selectOnClick(), toggle() (+20 more)

### Community 40 - "LinksRuleTests"
Cohesion: 0.23
Nodes (4): SetTaskLinksRequest, Links, Link, LinksRuleTests

### Community 44 - "TaskWorkflow.CopyAsync"
Cohesion: 0.17
Nodes (11): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, TaskDependency (+3 more)

### Community 45 - "GroupRequest"
Cohesion: 0.08
Nodes (29): Milestone, groupOptions(), GroupRow, groupsOf(), groupTree(), visit(), isInGroup(), milestoneOptions() (+21 more)

### Community 47 - "Progress & Assignee Rules"
Cohesion: 0.16
Nodes (3): SetTaskAssigneeRequest, Assignee, ProgressAndAssigneeRuleTests

### Community 48 - "SearchBox.svelte"
Cohesion: 0.05
Nodes (56): dueLabel(), duePresets(), DueSet, emptyFilter, Filter, isFilterActive(), plusDays(), SEARCH_DEBOUNCE_MS (+48 more)

### Community 49 - "drag.ts"
Cohesion: 0.18
Nodes (3): CommandCounter, Count, SaveGate

### Community 50 - "TaskCard.svelte"
Cohesion: 0.18
Nodes (12): add(), check(), clean(), draft, editing, label, links, problem (+4 more)

### Community 51 - "ApiKeyExtensions.AddApiKeyAuth"
Cohesion: 0.18
Nodes (3): AccountDefaults, AccountsExtensions, ApiKeyExtensions

### Community 52 - "HardenedApiFactory"
Cohesion: 0.15
Nodes (8): AccountsTests, AuthEnvironmentVariableStyleTests, Factory, AllowedHostsTests, Factory, HardenedApiFactory, Logs, TimeZoneConfigurationTests

### Community 53 - "ApiKeyAuthenticationHandler"
Cohesion: 0.12
Nodes (5): ApiKeyAuthenticationHandler, ApiKeyStore, Count, Enabled, ConfigList

### Community 54 - "TimeProvider"
Cohesion: 0.06
Nodes (69): Review Focus, Task 12: Final check and notes, Task 1: Geometry, Task 2: Regions (where a card may go), Task 3: Group layout, Task 5: Viewport maths, depth(), area() (+61 more)

### Community 55 - "TaskCard.svelte"
Cohesion: 0.04
Nodes (45): Task 8: Cards, svelte, Group, chipTitle, completable, dimmed, due, extra (+37 more)

### Community 57 - "status-changes.svelte.ts"
Cohesion: 0.04
Nodes (96): Task 2: API layer, Task 3: Loading and writing, Task 4: The popover, Task 7: The open task, ChangedElsewhereError, createApi(), ifMatch(), throwOnAuthAndConflict (+88 more)

### Community 58 - "TaskMappings.ToResponse"
Cohesion: 0.16
Nodes (9): ReminderDto, MinutesBefore, Of, ReminderMappings, Reminder, ReminderAnchor, Due, Scheduled (+1 more)

### Community 59 - "AddToGroupPopover.svelte"
Cohesion: 0.10
Nodes (13): NotesController, NoteRequest, Body, Kind, INoteRepository, NotePage, NoteRepository, NoteWorkflow (+5 more)

### Community 60 - "ApiFixture"
Cohesion: 0.13
Nodes (7): Program, ApiFixture, Clock, Commands, SaveGate, ListLoggerProvider, WebRootFilter

### Community 61 - "Import Input Formatter"
Cohesion: 0.18
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "RecurrenceLimitTests"
Cohesion: 0.25
Nodes (8): add(), choices, {
    ids = $bindable(),
    selfId = null,
    disabled = false,
  }, onkeydown(), query, results, searched, titles

### Community 63 - "map.test.ts"
Cohesion: 0.14
Nodes (21): gate(), group(), groupOf(), instantApi(), isCount(), isSample(), json(), laidOut() (+13 more)

### Community 64 - "TaskPatchRequest"
Cohesion: 0.07
Nodes (26): TaskPatchRequest, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, Latitude (+18 more)

### Community 65 - "NuGet Packages"
Cohesion: 0.12
Nodes (17): coverlet.collector (6.0.2), Ical.Net (5.2.4), Microsoft.AspNetCore.Identity.EntityFrameworkCore (9.0.23), Microsoft.AspNetCore.Mvc.Testing (9.0.23), Microsoft.AspNetCore.OpenApi (9.0.22), Microsoft.EntityFrameworkCore.SqlServer (9.0.23), Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore (9.0.23), Microsoft.NET.Test.Sdk (17.12.0) (+9 more)

### Community 66 - "data.svelte.ts"
Cohesion: 0.08
Nodes (37): Task 3: View and filter logic (pure), Task 8: App shell, busy, email, error, { onsignedin }, password, submit() (+29 more)

### Community 67 - "Web app structure and first screens"
Cohesion: 0.11
Nodes (18): Anti-goals, API changes that may come later (not in this round, ask the owner first), Approaches, Constraints, Decided by the owner, Folder structure, Folders, routing and state (my calls, not discussed with the owner), Goals (+10 more)

### Community 69 - "Launch Settings"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 70 - "HardeningExtensions.UseApiHardening"
Cohesion: 0.17
Nodes (4): TaskTracker.Api.Hosting, CorsHardening, HardeningExtensions, WebAppHosting

### Community 71 - "TaskService"
Cohesion: 0.21
Nodes (4): RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs, TaskService

### Community 72 - "loader.ts"
Cohesion: 0.11
Nodes (26): Cursor, EVICT_ABOVE, GROUP_PAGE, groupPageQuery(), isComplete(), mapView(), nextLoads(), NO_GROUP_MAX_PAGES (+18 more)

### Community 73 - "TaskInput"
Cohesion: 0.07
Nodes (25): TaskInput, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, Latitude (+17 more)

### Community 76 - "TaskWorkflow"
Cohesion: 0.08
Nodes (18): CreateTaskRequest, CompletedAt, CreatedAt, Status, ImportNode, Blockers, Children, GroupIds (+10 more)

### Community 77 - "Group"
Cohesion: 0.11
Nodes (11): GroupMappings, Group, Archived, Color, Description, Id, Links, Name (+3 more)

### Community 79 - "IReadOnlyCollection"
Cohesion: 0.04
Nodes (23): CompletionPage, ITaskRepository, ParentLink, TagCount, TaskRank, TaskTree, TaskRepository, CurrentOwnerId (+15 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 85 - "DateTime"
Cohesion: 0.14
Nodes (7): CalendarDates, Both, Due, Scheduled, CalendarFile, LastOccurrenceException, Step

### Community 87 - "TaskMappings"
Cohesion: 0.21
Nodes (4): TaskMappings, WaitRequest, FollowUpDate, WaitingOn

### Community 88 - "TaskPersistenceTests"
Cohesion: 0.18
Nodes (4): TaskGroup, GroupId, TaskId, TaskPersistenceTests

### Community 89 - "LinkDto"
Cohesion: 0.22
Nodes (8): Global Constraints, Review Focus, ✓ Task 2: Centred popovers and the wide window, ✓ Task 3: Quick add, ✓ Task 4: Notes, links, history, ✓ Task 5: The remaining fields, ✓ Task 6: Delete and duplicate, then check, Web task window Implementation Plan

### Community 90 - "vitest"
Cohesion: 0.07
Nodes (33): Task 4: Placing cards, Task 2: Tall cards on the map, Rect, LayoutGroup, cardsInRect(), groupsAt(), ARROW_KEYS, Shortcut (+25 more)

### Community 91 - "Web: open, edit and move tasks"
Cohesion: 0.15
Nodes (12): Anti-goals, Approaches, Behaviour, Cards that show their content, Decided by the owner (2026-12-03), Goals, Intent and why, My calls (not discussed with the owner) (+4 more)

### Community 92 - "compilerOptions"
Cohesion: 0.14
Nodes (13): @tsconfig/svelte/tsconfig.json, compilerOptions, allowArbitraryExtensions, allowJs, checkJs, module, moduleDetection, noEmit (+5 more)

### Community 93 - "WebAppHostingTests"
Cohesion: 0.11
Nodes (4): WebAppHostingTests, Accounts, Keyed, Open

### Community 96 - "card-content.ts"
Cohesion: 0.16
Nodes (10): CardContent, cardContent(), cardRows(), EXTRA_LINES, showsContent(), Source, link, groupWeights() (+2 more)

### Community 99 - "group-changes.svelte.ts"
Cohesion: 0.07
Nodes (62): Task 10: Selecting and dragging in the view, Task 11: Removing, keyboard, search, cached layout, Task 9: Selecting and adding to groups (rules and state), api, UnauthorizedError, addGroupIds(), applyAddGroups(), BULK_CAP (+54 more)

### Community 100 - "RecurrenceLimitTests"
Cohesion: 0.29
Nodes (3): RecurrenceLimitTests, FixedClock, LocalTimeZone

### Community 101 - "submit.svelte.ts"
Cohesion: 0.05
Nodes (66): Task 10: Add popovers and Filter popover, Task 5: Form drafts and validation (pure), createGroup(), Seen, stubApi(), createMilestone(), NewGroup, NewMilestone (+58 more)

### Community 102 - "schema.d.ts"
Cohesion: 0.09
Nodes (41): ✓ Task 1: Form rules, emptyReminder(), MAX_REMINDERS, MINUTES, minutesOf(), ReminderDto, reminderDtos(), reminderKey() (+33 more)

### Community 103 - "ApiFixture.cs"
Cohesion: 0.40
Nodes (4): Decided, Intent, My calls, Web: top bar, filters, dashboard and add forms

### Community 104 - "ApiKeyAuthentication.cs"
Cohesion: 0.09
Nodes (6): TaskTracker.Api.Hardening, ApiKeyDefaults, HttpCurrentUser, Id, NoCurrentUser, Id

### Community 106 - "RepeatFrom"
Cohesion: 0.11
Nodes (11): TaskWorkflow, CopyNode, Index, Parent, Path, Place, Request, ShiftFailed (+3 more)

### Community 112 - "StatusType"
Cohesion: 0.14
Nodes (10): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+2 more)

### Community 113 - "JsonSerializerOptions"
Cohesion: 0.06
Nodes (6): CalendarFeedResponse, CalendarTokenResponse, HealthExtensions, CalendarApiTests, LocationApiTests, SubtaskCountApiTests

### Community 114 - "Review Focus"
Cohesion: 0.14
Nodes (12): RFC-7396, Global Constraints, Review Focus, Task 13: Final check and graph, Task 1: Branch, folder skeleton, move Login, Task 7: Shared state, Web app shell, popovers, Dashboard and Board: Implementation Plan, components (+4 more)

### Community 118 - "README.md"
Cohesion: 0.40
Nodes (4): Folder guide, Opening, editing and moving tasks, TaskTracker.Web, The Group map

### Community 119 - "ConcurrencyApiTests"
Cohesion: 0.12
Nodes (3): DbErrors, ConcurrencyApiTests, ListLogger

### Community 121 - "Web: the task window and quick add"
Cohesion: 0.25
Nodes (7): Anti-goals, Approaches, Goals, Intent and why, Non-goals, Rules the builder must keep, Web: the task window and quick add

### Community 122 - "TimeProvider"
Cohesion: 0.09
Nodes (13): TimeZoneHardening, ZonedTimeProvider, LocalTimeZone, TimestampFrequency, TestClock, LocalTimeZone, Now, FixedClock (+5 more)

### Community 123 - "GroupRequest"
Cohesion: 0.13
Nodes (11): BulkCompleteRequest, Ids, Note, GroupRequest, Archived, Color, Description, Links (+3 more)

### Community 124 - "TaskSort"
Cohesion: 0.17
Nodes (11): SortOrder, Asc, Desc, TaskSort, CreatedAt, DueDate, Priority, Rank (+3 more)

### Community 125 - "API V0.3.0: subtask counts, locations, calendar"
Cohesion: 0.18
Nodes (10): Anti-goals, API V0.3.0: subtask counts, locations, calendar, Approaches, Behaviour, Data, Goals, Intent and why, My calls (not discussed with the owner) (+2 more)

### Community 126 - "RateLimitOptions"
Cohesion: 0.20
Nodes (8): RateLimitHardening, RateLimitOptions, Enabled, Mode, PermitLimit, QueueLimit, SegmentsPerWindow, WindowSeconds

### Community 128 - "Web: subtasks"
Cohesion: 0.22
Nodes (8): Anti-goals, Approaches, Behaviour, Goals, Intent and why, Non-goals, Web: subtasks, What is left to the builder

### Community 129 - "LinkDto"
Cohesion: 0.29
Nodes (5): LinkDto, Label, ThumbnailUrl, Url, LinkMappings

### Community 133 - "ProblemKind"
Cohesion: 0.40
Nodes (5): ProblemKind, Conflict, NotFound, PreconditionFailed, Validation

### Community 134 - "RepeatFrom"
Cohesion: 0.50
Nodes (3): RepeatFrom, Completion, Schedule

### Community 135 - "SearchScope"
Cohesion: 0.50
Nodes (3): SearchScope, Title, TitleAndDescription

### Community 139 - "ImportNoteRequest"
Cohesion: 0.40
Nodes (4): ImportNoteRequest, Body, CreatedAt, Kind

## Knowledge Gaps
- **350 isolated node(s):** `Id`, `TokenHash`, `CreatedAt`, `Both`, `Due` (+345 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1146 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **45 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Task 5: Form drafts and validation (pure)` connect `submit.svelte.ts` to `Review Focus`, `GroupRequest`, `Task`?**
  _High betweenness centrality (0.202) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Id`, `TokenHash`, `CreatedAt` to the rest of the system?**
  _350 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `AddToGroupPopover.svelte` be split into smaller, more focused modules?**
  _Cohesion score 0.07539450613676213 - nodes in this community are weakly interconnected._
- **Why does `StatusType` connect `StatusType` to `ActionResult`, `Move Position DTOs`, `HashSet`, `Task Workflow & Groups`, `StatusMovesWorkflowTests`, `Rank & Ordering Tests`, `TaskWorkflow`, `TaskWorkflow.CopyAsync`, `Theory`, `Bulk Complete API Tests`, `Task`, `IReadOnlyCollection`, `task-popover.svelte.ts`, `DTO Namespace Imports`, `WaitingAndReviewApiTests`, `status-changes.svelte.ts`, `Task Service Recurrence Tests`?**
  _High betweenness centrality (0.199) - this node is a cross-community bridge._
- **Should `ActionResult` be split into smaller, more focused modules?**
  _Cohesion score 0.08404040404040404 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `status-changes.svelte.ts` to `StatusType`, `Review Focus`?**
  _High betweenness centrality (0.195) - this node is a cross-community bridge._