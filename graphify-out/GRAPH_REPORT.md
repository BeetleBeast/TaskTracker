# Graph Report - TaskTracker  (2026-12-04)

## Corpus Check
- 362 files · ~297,286 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 4640 nodes · 16986 edges · 131 communities (95 shown, 36 thin omitted)
- Extraction: 92% EXTRACTED · 8% INFERRED · 0% AMBIGUOUS · INFERRED: 1330 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `c3f5e2b0`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Dashboard.svelte
- EndpointSummary
- types.ts
- TaskItem
- MilestonesApiTests
- TaskWorkflowTests
- Task
- CopyApiTests
- NotesApiTests
- drag.ts
- DependenciesApiTests
- TaskDtoTests
- Milestone
- WaitingAndReviewApiTests
- ImportNames
- BulkCompleteApiTests
- TaskPatchApiTests
- ImportTaskRequest
- TaskWorkflow
- TaskTracker.Api.Dtos
- RankApiTests
- CompletionsApiTests
- Task (entity and fields)
- package.json
- ImportApiTests
- FakeGroupRepository
- map.svelte.ts
- CreateDoneApiTests
- TaskTracker.Api.Model
- Fact
- TestSqlServer.CreateDatabaseAsync
- TaskDbContext
- ProgressAndAssigneeApiTests
- Fact
- TaskWorkflow.MoveInListAsync
- HashSet
- TaskWorkflow.ImportAsync
- colors.ts
- vitest
- MapPointer
- LinksRuleTests
- AccountSignInTests
- StatusMovesWorkflowTests
- system_text_json
- TaskWorkflow.CopyAsync
- lib/groups.ts
- Theory
- ProgressAndAssigneeRuleTests
- SearchBox.svelte
- CommandCounter.ReaderExecutingAsync
- Links.svelte
- IConfiguration
- HardenedApiFactory
- ApiKeyAuthenticationHandler
- geometry.ts
- GroupMap.svelte
- Fact
- status-changes.svelte.ts
- ReminderRuleTests
- TaskNote
- HardenedApiFactory.ConfigureWebHost
- Setup
- BlockedByField.svelte
- map.test.ts
- TaskPatchRequest
- TaskTracker.Api
- regions.ts
- Web app structure and first screens
- TaskCompletion
- http
- HardeningExtensions.UseApiHardening
- TaskService
- RemindersApiTests
- TaskInput
- TaskTracker.Api.Data
- HttpClient
- ImportNode
- CalendarApiTests
- HardenedApiFactory.InitializeAsync
- CancellationToken
- compilerOptions
- microsoft_aspnetcore_mvc
- LinksApiTests
- Copilot Instructions
- LICENSE.txt
- ApiFixture
- IEnumerable
- TaskMappings
- pointer.svelte.test.ts
- Review Focus
- Rect
- Web: open, edit and move tasks
- compilerOptions
- CompletionListResponse
- ServiceResult
- BatchOrder.Sort
- HealthExtensions
- MilestoneRequest
- IClassFixture
- Task
- NoteWorkflow.AddAsync
- data.svelte.ts
- task-edit.ts
- Web: top bar, filters, dashboard and add forms
- CurrentUser.cs
- ErrorHandlingExtensions.AddApiErrorHandling
- CopyNode
- GroupMappings.ToResponse
- CLAUDE.md
- TaskPatchDtoTests
- MilestoneWorkflowTests
- StatusType
- LocationApiTests
- Camera
- tsconfig.json
- Folder guide
- ConcurrencyApiTests
- ApiKeyExtensions.AddApiKeyAuth
- Web: the task window and quick add
- ZonedTimeProvider
- GroupRequest
- HistoryModel
- API V0.3.0: subtask counts, locations, calendar
- RateLimitOptions
- MilestoneWorkflow
- Web: subtasks
- ImportNoteRequest

## God Nodes (most connected - your core abstractions)
1. `TaskItem` - 192 edges
2. `TaskResponse` - 161 edges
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
- `Web Group map: Implementation Plan` --references--> `isInGroup()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-group-map.md → TaskTracker.Web/src/lib/groups.ts
- `Task 9: The popovers` --references--> `TaskForm`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/task-edit.ts
- `Web task window Implementation Plan` --references--> `TaskForm`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-window.md → TaskTracker.Web/src/lib/task-edit.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (131 total, 36 thin omitted)

### Community 0 - "Dashboard.svelte"
Cohesion: 0.07
Nodes (45): Task 11: Dashboard view, Task 3: View and filter logic (pure), Task 6: Dashboard and Board logic (pure), Task 7: Map state (layout, tasks, stats), countTasks(), listTasks(), dashboardQueries(), localDate() (+37 more)

### Community 1 - "EndpointSummary"
Cohesion: 0.06
Nodes (33): ApiControllerBase, CalendarController, GroupsController, MilestonesController, NotesController, ServiceResultExtensions, TagsController, TasksController (+25 more)

### Community 2 - "types.ts"
Cohesion: 0.04
Nodes (78): Task 12: Board view, Global Constraints, Review Focus, Task 11: End to end, notes, review, Task 1: Card content, Task 3: API calls, Task 4: Status moves (pure), Task 5: Form and patch (pure) (+70 more)

### Community 3 - "TaskItem"
Cohesion: 0.04
Nodes (42): TaskItem, Assignee, CompletionCount, Dependencies, Description, DueDate, FollowUpDate, History (+34 more)

### Community 4 - "MilestonesApiTests"
Cohesion: 0.06
Nodes (17): GroupMappings, MilestoneResponse, Group, Archived, Color, Description, Id, Links (+9 more)

### Community 5 - "TaskWorkflowTests"
Cohesion: 0.10
Nodes (4): SetTaskGroupsRequest, GroupIds, BulkCompleteWorkflowTests, TaskWorkflowTests

### Community 6 - "Task"
Cohesion: 0.04
Nodes (47): Global Constraints, Review Focus, Task 1: Counting, Task 2: "2 of 5" on cards, Task 5: Records, Web subtasks Implementation Plan, Task 8: Cards, Task (+39 more)

### Community 7 - "CopyApiTests"
Cohesion: 0.11
Nodes (3): CopyTaskResponse, ImportResponse, CopyApiTests

### Community 8 - "NotesApiTests"
Cohesion: 0.21
Nodes (3): NoteListResponse, NoteResponse, NotesApiTests

### Community 9 - "drag.ts"
Cohesion: 0.09
Nodes (33): DRAG_THRESHOLD, dragNote(), DropPreview, dropText(), echoNotes(), EDGE_SPEED, EDGE_ZONE, edgeVelocity() (+25 more)

### Community 11 - "TaskDtoTests"
Cohesion: 0.12
Nodes (3): UpdateTaskRequest, Status, TaskDtoTests

### Community 12 - "Milestone"
Cohesion: 0.06
Nodes (19): Milestone, Description, GroupId, Id, Kind, Name, OwnerId, ReachedAt (+11 more)

### Community 14 - "ImportNames"
Cohesion: 0.13
Nodes (6): GroupName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 17 - "ImportTaskRequest"
Cohesion: 0.07
Nodes (29): ImportTaskRequest, Assignee, BlockedBy, CompletedAt, CreatedAt, Description, DueDate, FollowUpDate (+21 more)

### Community 18 - "TaskWorkflow"
Cohesion: 0.06
Nodes (21): ProblemKind, Conflict, NotFound, PreconditionFailed, Validation, ServiceProblem, Detail, Errors (+13 more)

### Community 20 - "RankApiTests"
Cohesion: 0.10
Nodes (4): DbErrors, TaskListResponse, ListLogger, RankApiTests

### Community 22 - "Task (entity and fields)"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.07
Nodes (34): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+26 more)

### Community 25 - "FakeGroupRepository"
Cohesion: 0.06
Nodes (14): GroupLink, GroupRepository, GroupTaskCount, GroupParentLink, GroupWithCount, Milestones, IGroupRepository, GroupWorkflow (+6 more)

### Community 26 - "map.svelte.ts"
Cohesion: 0.04
Nodes (93): Task 6: Hints and loading rules (pure), combineQueries(), drawnParents(), browserStorage(), coversExactly(), isRect(), loadLayout(), saveLayout() (+85 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.13
Nodes (5): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Service, TaskTracker.Api.Repositories

### Community 29 - "Fact"
Cohesion: 0.08
Nodes (9): RepeatFrom, Completion, Schedule, RecurrenceLimitTests, FixedClock, LocalTimeZone, TaskServiceTests, FixedClock (+1 more)

### Community 31 - "TaskDbContext"
Cohesion: 0.08
Nodes (12): TaskDbContext, CalendarFeeds, Dependencies, Groups, Milestones, Notes, TaskGroups, Tasks (+4 more)

### Community 34 - "TaskWorkflow.MoveInListAsync"
Cohesion: 0.15
Nodes (8): MovePosition, First, Last, MoveTaskRequest, After, Before, Position, RankWorkflowTests

### Community 35 - "HashSet"
Cohesion: 0.08
Nodes (6): HistoryRequest, CompletedAt, CreatedAt, GroupMembership, GroupTree, TaskFilter

### Community 36 - "TaskWorkflow.ImportAsync"
Cohesion: 0.29
Nodes (4): ImportRequest, CreateMissing, Tasks, ImportWorkflowTests

### Community 37 - "colors.ts"
Cohesion: 0.06
Nodes (48): Global Constraints, Review Focus, Task 10: Add popovers and Filter popover, Task 13: Final check and graph, Task 4: Colours and marks (pure), Task 9: Shared components, Web app shell, popovers, Dashboard and Board: Implementation Plan, Global Constraints (+40 more)

### Community 38 - "vitest"
Cohesion: 0.09
Nodes (41): distance(), FIT_PADDING, FLIGHT_MS, flightAt(), gesture(), keyViewport(), middle(), minimapBounds() (+33 more)

### Community 39 - "MapPointer"
Cohesion: 0.16
Nodes (6): groupParents(), pointIn(), onsurfacepointerdown(), MapPointer, modified(), PointerHost

### Community 40 - "LinksRuleTests"
Cohesion: 0.18
Nodes (8): LinkDto, Label, ThumbnailUrl, Url, SetTaskLinksRequest, Links, Link, LinksRuleTests

### Community 44 - "TaskWorkflow.CopyAsync"
Cohesion: 0.12
Nodes (12): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, TaskDependency (+4 more)

### Community 45 - "lib/groups.ts"
Cohesion: 0.10
Nodes (21): groupOptions(), GroupRow, groupsOf(), groupTree(), visit(), isInGroup(), milestoneOptions(), NamedGroup (+13 more)

### Community 46 - "Theory"
Cohesion: 0.14
Nodes (3): AuthOnTests, CorsAllowListTests, ETagTests

### Community 47 - "ProgressAndAssigneeRuleTests"
Cohesion: 0.19
Nodes (5): CreateTaskRequest, CompletedAt, CreatedAt, Status, ProgressAndAssigneeRuleTests

### Community 48 - "SearchBox.svelte"
Cohesion: 0.06
Nodes (34): matchGroups(), notFoundText(), offMapReason(), quoted(), resultHint(), Searched, task, buttons() (+26 more)

### Community 49 - "CommandCounter.ReaderExecutingAsync"
Cohesion: 0.13
Nodes (4): AccountEndpoints, CommandCounter, Count, SaveGate

### Community 50 - "Links.svelte"
Cohesion: 0.08
Nodes (22): log, { task }, add(), check(), clean(), draft, editing, label (+14 more)

### Community 51 - "IConfiguration"
Cohesion: 0.14
Nodes (6): AccountsExtensions, ConfigList, HardeningExtensions, RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs

### Community 52 - "HardenedApiFactory"
Cohesion: 0.08
Nodes (16): AuthEnvironmentVariableStyleTests, Factory, Factory, AllowedHostsTests, Factory, Factory, HardenedApiFactory, Logs (+8 more)

### Community 53 - "ApiKeyAuthenticationHandler"
Cohesion: 0.15
Nodes (4): ApiKeyAuthenticationHandler, ApiKeyStore, Count, Enabled

### Community 54 - "geometry.ts"
Cohesion: 0.06
Nodes (57): Task 1: Geometry, Task 2: Regions (where a card may go), aboveLabelWidth(), drawOrder(), depth(), labelArea(), milestoneText(), overlapAreas() (+49 more)

### Community 55 - "GroupMap.svelte"
Cohesion: 0.03
Nodes (68): svelte, onkeydown(), groups, task, expired, {
    message,
    lasting = false,
    onundo,
    shortcut,
  }, focusRect(), isTextEntry() (+60 more)

### Community 56 - "Fact"
Cohesion: 0.04
Nodes (5): SetTaskAssigneeRequest, Assignee, AuthOffTests, OperabilityApiTests, WebAppHostingTests

### Community 57 - "status-changes.svelte.ts"
Cohesion: 0.04
Nodes (128): Task 2: API layer, Task 8: App shell, Task 3: Loading and writing, Task 4: The popover, Task 10: Board drag, Task 7: The open task, Constraints, vitest (+120 more)

### Community 58 - "ReminderRuleTests"
Cohesion: 0.16
Nodes (9): ReminderDto, MinutesBefore, Of, ReminderMappings, Reminder, ReminderAnchor, Due, Scheduled (+1 more)

### Community 59 - "TaskNote"
Cohesion: 0.09
Nodes (14): NoteMappings, TaskNote, Body, CreatedAt, Id, Kind, TaskId, INoteRepository (+6 more)

### Community 61 - "Setup"
Cohesion: 0.18
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "BlockedByField.svelte"
Cohesion: 0.25
Nodes (8): add(), choices, {
    ids = $bindable(),
    selfId = null,
    disabled = false,
  }, onkeydown(), query, results, searched, titles

### Community 63 - "map.test.ts"
Cohesion: 0.14
Nodes (20): gate(), group(), groupOf(), instantApi(), isCount(), isSample(), json(), laidOut() (+12 more)

### Community 64 - "TaskPatchRequest"
Cohesion: 0.07
Nodes (26): TaskPatchRequest, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, Latitude (+18 more)

### Community 65 - "TaskTracker.Api"
Cohesion: 0.12
Nodes (17): coverlet.collector (6.0.2), Ical.Net (5.2.4), Microsoft.AspNetCore.Identity.EntityFrameworkCore (9.0.23), Microsoft.AspNetCore.Mvc.Testing (9.0.23), Microsoft.AspNetCore.OpenApi (9.0.22), Microsoft.EntityFrameworkCore.SqlServer (9.0.23), Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore (9.0.23), Microsoft.NET.Test.Sdk (17.12.0) (+9 more)

### Community 66 - "regions.ts"
Cohesion: 0.07
Nodes (36): Review Focus, Task 12: Final check and notes, Task 3: Group layout, Task 4: Placing cards, Task 5: Viewport maths, Block, cardBlock(), chainsOf() (+28 more)

### Community 67 - "Web app structure and first screens"
Cohesion: 0.11
Nodes (17): Anti-goals, API changes that may come later (not in this round, ask the owner first), Approaches, Decided by the owner, Folder structure, Folders, routing and state (my calls, not discussed with the owner), Goals, Group map behaviour (+9 more)

### Community 68 - "TaskCompletion"
Cohesion: 0.15
Nodes (9): Completions, TaskCompletion, CompletedAt, DueDate, Id, Note, ScheduledDate, Skipped (+1 more)

### Community 69 - "http"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 70 - "HardeningExtensions.UseApiHardening"
Cohesion: 0.24
Nodes (3): TaskTracker.Api.Hosting, CorsHardening, WebAppHosting

### Community 71 - "TaskService"
Cohesion: 0.10
Nodes (4): CalendarRepository, LastOccurrenceException, TaskService, Step

### Community 73 - "TaskInput"
Cohesion: 0.07
Nodes (25): TaskInput, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, Latitude (+17 more)

### Community 74 - "TaskTracker.Api.Data"
Cohesion: 0.07
Nodes (5): TaskTracker.Api.Infrastructure, TaskTracker.Api.Data, Program, GroupTaskCounts, SaveGuard

### Community 76 - "ImportNode"
Cohesion: 0.13
Nodes (14): ImportNode, Blockers, Children, GroupIds, Index, Key, MilestoneId, Parent (+6 more)

### Community 78 - "HardenedApiFactory.InitializeAsync"
Cohesion: 0.20
Nodes (3): AccountTool, AppUser, AccountsTests

### Community 79 - "CancellationToken"
Cohesion: 0.03
Nodes (27): SetTaskBlockedByRequest, BlockedBy, GroupMilestones, CompletionPage, ITaskRepository, MilestoneName, ParentLink, TagCount (+19 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 81 - "microsoft_aspnetcore_mvc"
Cohesion: 0.09
Nodes (4): TaskTracker.Api.Hardening, TaskTracker.Api.Controllers, TaskTracker.Api.Formatters, ApiKeyDefaults

### Community 85 - "ApiFixture"
Cohesion: 0.17
Nodes (7): ApiFixture, Clock, Commands, SaveGate, TestClock, LocalTimeZone, Now

### Community 86 - "IEnumerable"
Cohesion: 0.14
Nodes (5): BulkCompleteRequest, Ids, Note, LinkMappings, NoPathSeparatorAttribute

### Community 87 - "TaskMappings"
Cohesion: 0.16
Nodes (5): TaskMappings, TaskPatchMappings, WaitRequest, FollowUpDate, WaitingOn

### Community 88 - "pointer.svelte.test.ts"
Cohesion: 0.13
Nodes (12): at(), captured, card(), carry(), clickSwallowed(), element(), empty, Fake (+4 more)

### Community 89 - "Review Focus"
Cohesion: 0.22
Nodes (8): Global Constraints, Review Focus, ✓ Task 2: Centred popovers and the wide window, ✓ Task 3: Quick add, ✓ Task 4: Notes, links, history, ✓ Task 5: The remaining fields, ✓ Task 6: Delete and duplicate, then check, Web task window Implementation Plan

### Community 90 - "Rect"
Cohesion: 0.11
Nodes (19): Task 2: Tall cards on the map, Rect, cardsInRect(), groupsAt(), ARROW_KEYS, selectionBounds(), Shortcut, free (+11 more)

### Community 91 - "Web: open, edit and move tasks"
Cohesion: 0.15
Nodes (12): Anti-goals, Approaches, Behaviour, Cards that show their content, Decided by the owner (2026-12-03), Goals, Intent and why, My calls (not discussed with the owner) (+4 more)

### Community 92 - "compilerOptions"
Cohesion: 0.14
Nodes (13): @tsconfig/svelte/tsconfig.json, compilerOptions, allowArbitraryExtensions, allowJs, checkJs, module, moduleDetection, noEmit (+5 more)

### Community 93 - "CompletionListResponse"
Cohesion: 0.38
Nodes (3): CompletionListResponse, CompletionMappings, CompletionResponse

### Community 94 - "ServiceResult"
Cohesion: 0.12
Nodes (8): SetTaskMilestoneRequest, MilestoneId, Ranks, ServiceResult, Problem, Succeeded, Value, TaskMilestoneWorkflowTests

### Community 97 - "MilestoneRequest"
Cohesion: 0.13
Nodes (12): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate (+4 more)

### Community 98 - "IClassFixture"
Cohesion: 0.11
Nodes (8): CalendarWithAuthTests, Factory, CorsDefaultTests, FixedWindowRateLimitTests, RateLimitBeforeAuthTests, RateLimitOffTests, SlidingWindowRateLimitTests, RecurrenceLimitApiTests

### Community 99 - "Task"
Cohesion: 0.04
Nodes (88): Task 7: Shared state, Task 10: Selecting and dragging in the view, Task 11: Removing, keyboard, search, cached layout, Task 9: Selecting and adding to groups (rules and state), createApi(), UnauthorizedError, stubApi(), stubApi() (+80 more)

### Community 100 - "NoteWorkflow.AddAsync"
Cohesion: 0.21
Nodes (9): NoteRequest, Body, Kind, NoteKind, Decision, Feedback, Log, NoteWorkflow (+1 more)

### Community 101 - "data.svelte.ts"
Cohesion: 0.06
Nodes (62): Task 5: Form drafts and validation (pure), createMilestone(), NewGroup, NewMilestone, NewTask, { size = 14 }, dayLabel(), DayPick (+54 more)

### Community 102 - "task-edit.ts"
Cohesion: 0.08
Nodes (47): RFC-7396, Task 1: Branch, folder skeleton, move Login, ✓ Task 1: Form rules, components, $defs, operations, paths, webhooks (+39 more)

### Community 103 - "Web: top bar, filters, dashboard and add forms"
Cohesion: 0.40
Nodes (4): Decided, Intent, My calls, Web: top bar, filters, dashboard and add forms

### Community 104 - "CurrentUser.cs"
Cohesion: 0.22
Nodes (6): HttpCurrentUser, Id, ICurrentUser, Id, NoCurrentUser, Id

### Community 106 - "CopyNode"
Cohesion: 0.14
Nodes (10): CopyNode, Index, Parent, Path, Place, Request, ShiftFailed, Source (+2 more)

### Community 112 - "StatusType"
Cohesion: 0.14
Nodes (10): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+2 more)

### Community 114 - "Camera"
Cohesion: 0.22
Nodes (3): Camera, step(), wheel()

### Community 118 - "Folder guide"
Cohesion: 0.40
Nodes (4): Folder guide, Opening, editing and moving tasks, TaskTracker.Web, The Group map

### Community 120 - "ApiKeyExtensions.AddApiKeyAuth"
Cohesion: 0.15
Nodes (4): AccountDefaults, ApiKeyAuthorizationHandler, ApiKeyExtensions, ApiKeyRequirement

### Community 121 - "Web: the task window and quick add"
Cohesion: 0.25
Nodes (7): Anti-goals, Approaches, Goals, Intent and why, Non-goals, Rules the builder must keep, Web: the task window and quick add

### Community 122 - "ZonedTimeProvider"
Cohesion: 0.11
Nodes (9): TimeZoneHardening, ZonedTimeProvider, LocalTimeZone, TimestampFrequency, FixedClock, LocalTimeZone, TimeZoneConfigurationTests, ZonedTimeProviderTests (+1 more)

### Community 123 - "GroupRequest"
Cohesion: 0.20
Nodes (7): GroupRequest, Archived, Color, Description, Links, Name, ParentId

### Community 124 - "HistoryModel"
Cohesion: 0.33
Nodes (4): HistoryModel, CompletedAt, CreatedAt, UpdatedAt

### Community 125 - "API V0.3.0: subtask counts, locations, calendar"
Cohesion: 0.18
Nodes (10): Anti-goals, API V0.3.0: subtask counts, locations, calendar, Approaches, Behaviour, Data, Goals, Intent and why, My calls (not discussed with the owner) (+2 more)

### Community 126 - "RateLimitOptions"
Cohesion: 0.20
Nodes (8): RateLimitHardening, RateLimitOptions, Enabled, Mode, PermitLimit, QueueLimit, SegmentsPerWindow, WindowSeconds

### Community 128 - "Web: subtasks"
Cohesion: 0.22
Nodes (8): Anti-goals, Approaches, Behaviour, Goals, Intent and why, Non-goals, Web: subtasks, What is left to the builder

### Community 139 - "ImportNoteRequest"
Cohesion: 0.22
Nodes (4): ImportNoteRequest, Body, CreatedAt, Kind

## Knowledge Gaps
- **350 isolated node(s):** `Now`, `Note`, `RFC-7396`, `Id`, `Id` (+345 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1148 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **36 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StatusType` connect `StatusType` to `EndpointSummary`, `TaskWorkflow.MoveInListAsync`, `TaskWorkflowTests`, `StatusMovesWorkflowTests`, `TaskDtoTests`, `TaskWorkflow.CopyAsync`, `WaitingAndReviewApiTests`, `MilestoneWorkflowTests`, `ProgressAndAssigneeRuleTests`, `BulkCompleteApiTests`, `CancellationToken`, `TaskWorkflow`, `TaskTracker.Api.Dtos`, `Theory`, `status-changes.svelte.ts`, `CreateDoneApiTests`, `Fact`, `ServiceResult`?**
  _High betweenness centrality (0.222) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Now`, `Note`, `RFC-7396` to the rest of the system?**
  _350 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Dashboard.svelte` be split into smaller, more focused modules?**
  _Cohesion score 0.07407407407407407 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `status-changes.svelte.ts` to `StatusType`, `Task`, `colors.ts`?**
  _High betweenness centrality (0.218) - this node is a cross-community bridge._
- **Should `EndpointSummary` be split into smaller, more focused modules?**
  _Cohesion score 0.05712581991651759 - nodes in this community are weakly interconnected._
- **Why does `Task 5: Form drafts and validation (pure)` connect `data.svelte.ts` to `MilestoneRequest`, `GroupRequest`, `colors.ts`?**
  _High betweenness centrality (0.187) - this node is a cross-community bridge._