# Graph Report - TaskTracker  (2026-12-04)

## Corpus Check
- 361 files · ~295,822 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 4626 nodes · 16956 edges · 139 communities (97 shown, 42 thin omitted)
- Extraction: 92% EXTRACTED · 8% INFERRED · 0% AMBIGUOUS · INFERRED: 1330 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `c9055b6b`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Dashboard.svelte
- EndpointSummary
- types.ts
- TaskItem
- MilestonesApiTests
- TaskWorkflowTests
- TaskCard.svelte
- CopyApiTests
- NotesApiTests
- drag.ts
- DependenciesApiTests
- IReadOnlyCollection
- Milestone
- WaitingAndReviewApiTests
- ImportNames
- BulkCompleteApiTests
- TaskPatchApiTests
- ImportTaskRequest
- ServiceResult
- TaskTracker.Api.Dtos
- RankApiTests
- CompletionsApiTests
- Task (entity and fields)
- package.json
- ImportApiTests
- GroupRequest
- map.svelte.ts
- CreateDoneApiTests
- TaskTracker.Api.Model
- Fact
- TestSqlServer.CreateDatabaseAsync
- TaskDbContext
- CalendarController.GetFeed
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
- Subtasks.svelte
- TestClock
- ProgressAndAssigneeRuleTests
- SearchBox.svelte
- CommandCounter.ReaderExecutingAsync
- Links.svelte
- IConfiguration
- HardenedApiFactory
- ApiKeyAuthenticationHandler
- geometry.ts
- GroupMap.svelte
- Task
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
- TaskTracker.Api.Repositories
- HttpClient
- ImportNode
- TasksController.GetAll
- DateTime
- CancellationToken
- compilerOptions
- ApiKeyAuthentication.cs
- LinksApiTests
- Copilot Instructions
- LICENSE.txt
- ApiFixture
- IEnumerable
- TaskMappings
- Review Focus
- Rect
- Web: open, edit and move tasks
- compilerOptions
- CompletionListResponse
- TaskMilestoneWorkflowTests
- BatchOrder.Sort
- HealthExtensions
- RecurrenceLimitTests
- IClassFixture
- Task
- NoteWorkflow
- data.svelte.ts
- task-edit.ts
- Web: top bar, filters, dashboard and add forms
- CurrentUser.cs
- ErrorHandlingExtensions.AddApiErrorHandling
- TasksController.GetAll
- Group
- CLAUDE.md
- TaskPatchDtoTests
- MilestoneWorkflowTests
- StatusType
- LocationApiTests
- App.svelte
- tsconfig.json
- Folder guide
- ConcurrencyApiTests
- ApiKeyExtensions.AddApiKeyAuth
- Web: the task window and quick add
- ZonedTimeProvider
- RecurrenceOptions
- TaskNote
- API V0.3.0: subtask counts, locations, calendar
- RateLimitOptions
- WebAppHosting
- Web: subtasks
- RepeatFrom
- SearchScope
- Factory
- WaitRequest
- board.ts
- ServiceResult
- AccountEndpoints.MapAccountApi
- ImportNoteRequest
- WebAppHostingTests.cs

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
- `Task 5: Form and patch (pure)` --references--> `rebase()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/task-edit.ts
- `Task 2: "2 of 5" on cards` --references--> `progressLabel()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-subtasks.md → TaskTracker.Web/src/lib/subtasks.ts
- `Task 6: Dashboard and Board logic (pure)` --references--> `localDate()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/lib/dashboard.ts
- `Task 6: Dashboard and Board logic (pure)` --references--> `weekRange()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/lib/dashboard.ts
- `Task 6: Dashboard and Board logic (pure)` --references--> `dashboardQueries()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/lib/dashboard.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (139 total, 42 thin omitted)

### Community 0 - "Dashboard.svelte"
Cohesion: 0.05
Nodes (63): Task 11: Dashboard view, Task 7: Map state (layout, tasks, stats), dashboardQueries(), localDate(), milestonePercent(), openMilestones(), pad(), tileFilter() (+55 more)

### Community 1 - "EndpointSummary"
Cohesion: 0.10
Nodes (9): ApiControllerBase, GroupsController, MilestonesController, NotesController, TasksController, Now, BulkTasksResponse, CompletionRequest (+1 more)

### Community 2 - "types.ts"
Cohesion: 0.06
Nodes (47): Global Constraints, Review Focus, Task 11: End to end, notes, review, Task 1: Card content, Task 3: API calls, Task 4: Status moves (pure), Task 5: Form and patch (pure), Task 6: Status changes with undo (+39 more)

### Community 3 - "TaskItem"
Cohesion: 0.04
Nodes (43): UpdateTaskRequest, Status, HistoryModel, CompletedAt, CreatedAt, UpdatedAt, TaskItem, Assignee (+35 more)

### Community 5 - "TaskWorkflowTests"
Cohesion: 0.10
Nodes (4): SetTaskGroupsRequest, GroupIds, BulkCompleteWorkflowTests, TaskWorkflowTests

### Community 6 - "TaskCard.svelte"
Cohesion: 0.07
Nodes (30): Task 8: Cards, chipTitle, completable, dimmed, due, extra, interactive, onclick() (+22 more)

### Community 8 - "NotesApiTests"
Cohesion: 0.14
Nodes (10): NoteRequest, Body, Kind, NoteListResponse, NoteResponse, NoteKind, Decision, Feedback (+2 more)

### Community 9 - "drag.ts"
Cohesion: 0.09
Nodes (31): cardRows(), DRAG_THRESHOLD, dragNote(), DropPreview, dropText(), echoNotes(), EDGE_SPEED, EDGE_ZONE (+23 more)

### Community 11 - "IReadOnlyCollection"
Cohesion: 0.10
Nodes (9): GroupMilestones, TaskDependencyView, Blocked, SubtaskCount, SubtasksDone, BatchOpenWork, Completed, IOpenWork (+1 more)

### Community 12 - "Milestone"
Cohesion: 0.05
Nodes (21): MilestoneMappings, ETags, Milestone, Description, GroupId, Id, Kind, Name (+13 more)

### Community 13 - "WaitingAndReviewApiTests"
Cohesion: 0.05
Nodes (6): TagResponse, AuthOnTests, CorsAllowListTests, ETagTests, TaskDtoTests, WaitingAndReviewApiTests

### Community 14 - "ImportNames"
Cohesion: 0.13
Nodes (6): GroupName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 17 - "ImportTaskRequest"
Cohesion: 0.07
Nodes (29): ImportTaskRequest, Assignee, BlockedBy, CompletedAt, CreatedAt, Description, DueDate, FollowUpDate (+21 more)

### Community 18 - "ServiceResult"
Cohesion: 0.08
Nodes (17): SaveGuard, ServiceProblem, Detail, Errors, Kind, Title, ServiceResult, Problem (+9 more)

### Community 19 - "TaskTracker.Api.Dtos"
Cohesion: 0.07
Nodes (8): TaskTracker.Api.Dtos, CalendarFeedResponse, CalendarTokenResponse, MovePosition, First, Last, ReachMilestoneRequest, MoveOpenTasksTo

### Community 20 - "RankApiTests"
Cohesion: 0.15
Nodes (3): TaskListResponse, TaskResponse, RankApiTests

### Community 22 - "Task (entity and fields)"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.07
Nodes (34): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+26 more)

### Community 25 - "GroupRequest"
Cohesion: 0.11
Nodes (10): GroupRequest, Archived, Color, Description, Links, Name, ParentId, GroupTaskCount (+2 more)

### Community 26 - "map.svelte.ts"
Cohesion: 0.04
Nodes (82): Task 6: Hints and loading rules (pure), combineQueries(), OverlapHint, hintsFromTasks(), browserStorage(), coversExactly(), isRect(), loadLayout() (+74 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.14
Nodes (4): TaskTracker.Tests.Fakes, TaskTracker.Api.Model, TaskTracker.Api.Service, TaskTracker.Tests

### Community 31 - "TaskDbContext"
Cohesion: 0.07
Nodes (13): TaskDbContext, CalendarFeeds, Completions, Dependencies, Groups, Milestones, Notes, TaskGroups (+5 more)

### Community 32 - "CalendarController.GetFeed"
Cohesion: 0.12
Nodes (5): CalendarController, ServiceResultExtensions, CalendarRepository, ICalendarRepository, BoomController

### Community 34 - "TaskWorkflow.MoveInListAsync"
Cohesion: 0.14
Nodes (11): MoveTaskRequest, After, Before, Position, Ranks, ProblemKind, Conflict, NotFound (+3 more)

### Community 35 - "HashSet"
Cohesion: 0.14
Nodes (5): GroupLink, GroupMembership, GroupTree, GroupRepository, GroupTaskCounts

### Community 36 - "TaskWorkflow.ImportAsync"
Cohesion: 0.33
Nodes (4): ImportRequest, CreateMissing, Tasks, ImportWorkflowTests

### Community 37 - "colors.ts"
Cohesion: 0.07
Nodes (43): Task 4: Colours and marks (pure), Task 9: Shared components, Global Constraints, Task 8: Map view (rendering, pan, zoom, key, minimap), Web Group map: Implementation Plan, Group, colors, { groups, size = 16 } (+35 more)

### Community 38 - "vitest"
Cohesion: 0.06
Nodes (50): distance(), FIT_PADDING, FLIGHT_MS, flightAt(), focusRect(), gesture(), keyViewport(), middle() (+42 more)

### Community 39 - "MapPointer"
Cohesion: 0.08
Nodes (16): onsurfacepointerdown(), MapPointer, modified(), PointerHost, at(), captured, card(), carry() (+8 more)

### Community 40 - "LinksRuleTests"
Cohesion: 0.18
Nodes (8): LinkDto, Label, ThumbnailUrl, Url, SetTaskLinksRequest, Links, Link, LinksRuleTests

### Community 44 - "TaskWorkflow.CopyAsync"
Cohesion: 0.08
Nodes (22): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, TaskDependency (+14 more)

### Community 45 - "Subtasks.svelte"
Cohesion: 0.11
Nodes (16): progressLabel(), tally(), count, items, label, locked, onkeydown(), ours (+8 more)

### Community 46 - "TestClock"
Cohesion: 0.14
Nodes (7): TestClock, LocalTimeZone, Now, FixedClock, LocalTimeZone, FixedClock, LocalTimeZone

### Community 47 - "ProgressAndAssigneeRuleTests"
Cohesion: 0.17
Nodes (3): SetTaskAssigneeRequest, Assignee, ProgressAndAssigneeRuleTests

### Community 48 - "SearchBox.svelte"
Cohesion: 0.05
Nodes (44): Task, matchGroups(), notFoundText(), offMapReason(), quoted(), resultHint(), Searched, task (+36 more)

### Community 49 - "CommandCounter.ReaderExecutingAsync"
Cohesion: 0.18
Nodes (3): CommandCounter, Count, SaveGate

### Community 50 - "Links.svelte"
Cohesion: 0.17
Nodes (13): Link, add(), check(), clean(), draft, editing, label, links (+5 more)

### Community 51 - "IConfiguration"
Cohesion: 0.18
Nodes (4): AccountsExtensions, ConfigList, HardeningExtensions, RateLimitHardening

### Community 52 - "HardenedApiFactory"
Cohesion: 0.07
Nodes (19): AccountTool, AppUser, AccountsTests, AuthEnvironmentVariableStyleTests, Factory, Factory, AllowedHostsTests, Factory (+11 more)

### Community 53 - "ApiKeyAuthenticationHandler"
Cohesion: 0.10
Nodes (6): AccountDefaults, ApiKeyAuthenticationHandler, ApiKeyExtensions, ApiKeyStore, Count, Enabled

### Community 54 - "geometry.ts"
Cohesion: 0.08
Nodes (44): Task 1: Geometry, Task 2: Regions (where a card may go), labelArea(), area(), carve(), cellsIn(), contains(), hasArea() (+36 more)

### Community 55 - "GroupMap.svelte"
Cohesion: 0.06
Nodes (43): onkeydown(), expired, {
    message,
    lasting = false,
    onundo,
    shortcut,
  }, isTextEntry(), clearOnEscape(), clearSelection(), select(), selected (+35 more)

### Community 56 - "Task"
Cohesion: 0.07
Nodes (3): OperabilityApiTests, ProgressAndAssigneeApiTests, WebAppHostingTests

### Community 57 - "status-changes.svelte.ts"
Cohesion: 0.04
Nodes (116): Task 2: API layer, Task 3: Loading and writing, Task 4: The popover, Task 10: Board drag, Task 7: The open task, ifMatch(), addNote(), completeTask() (+108 more)

### Community 58 - "ReminderRuleTests"
Cohesion: 0.14
Nodes (9): ReminderDto, MinutesBefore, Of, ReminderMappings, Reminder, ReminderAnchor, Due, Scheduled (+1 more)

### Community 59 - "TaskNote"
Cohesion: 0.11
Nodes (9): ImportResponse, INoteRepository, NotePage, NoteRepository, ImportOutcome, FakeNoteRepository, All, Saves (+1 more)

### Community 60 - "HardenedApiFactory.ConfigureWebHost"
Cohesion: 0.19
Nodes (3): ListLoggerProvider, WebRootFilter, TimeZoneConfigurationTests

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
Nodes (21): gate(), group(), groupOf(), instantApi(), isCount(), isSample(), json(), laidOut() (+13 more)

### Community 64 - "TaskPatchRequest"
Cohesion: 0.07
Nodes (26): TaskPatchRequest, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, Latitude (+18 more)

### Community 65 - "TaskTracker.Api"
Cohesion: 0.12
Nodes (17): coverlet.collector (6.0.2), Ical.Net (5.2.4), Microsoft.AspNetCore.Identity.EntityFrameworkCore (9.0.23), Microsoft.AspNetCore.Mvc.Testing (9.0.23), Microsoft.AspNetCore.OpenApi (9.0.22), Microsoft.EntityFrameworkCore.SqlServer (9.0.23), Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore (9.0.23), Microsoft.NET.Test.Sdk (17.12.0) (+9 more)

### Community 66 - "regions.ts"
Cohesion: 0.08
Nodes (35): Review Focus, Task 12: Final check and notes, Task 3: Group layout, Task 4: Placing cards, Task 5: Viewport maths, Block, cardBlock(), chainsOf() (+27 more)

### Community 67 - "Web app structure and first screens"
Cohesion: 0.11
Nodes (17): Anti-goals, API changes that may come later (not in this round, ask the owner first), Approaches, Decided by the owner, Folder structure, Folders, routing and state (my calls, not discussed with the owner), Goals, Group map behaviour (+9 more)

### Community 68 - "TaskCompletion"
Cohesion: 0.22
Nodes (8): TaskCompletion, CompletedAt, DueDate, Id, Note, ScheduledDate, Skipped, TaskId

### Community 69 - "http"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 71 - "TaskService"
Cohesion: 0.15
Nodes (3): LastOccurrenceException, TaskService, Step

### Community 73 - "TaskInput"
Cohesion: 0.06
Nodes (30): BulkCompleteRequest, Ids, Note, SetTaskBlockedByRequest, BlockedBy, TaskInput, Assignee, BlockedBy (+22 more)

### Community 74 - "TaskTracker.Api.Repositories"
Cohesion: 0.13
Nodes (4): TaskTracker.Api.Http, TaskTracker.Api.Controllers, TaskTracker.Api.Formatters, TaskTracker.Api.Repositories

### Community 76 - "ImportNode"
Cohesion: 0.13
Nodes (14): ImportNode, Blockers, Children, GroupIds, Index, Key, MilestoneId, Parent (+6 more)

### Community 77 - "TasksController.GetAll"
Cohesion: 0.17
Nodes (11): SortOrder, Asc, Desc, TaskSort, CreatedAt, DueDate, Priority, Rank (+3 more)

### Community 78 - "DateTime"
Cohesion: 0.11
Nodes (7): CreateTaskRequest, CompletedAt, CreatedAt, Status, HistoryRequest, CompletedAt, CreatedAt

### Community 79 - "CancellationToken"
Cohesion: 0.04
Nodes (21): TagsController, CompletionPage, ITaskRepository, MilestoneName, ParentLink, TagCount, TaskRank, TaskTree (+13 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 85 - "ApiFixture"
Cohesion: 0.25
Nodes (5): Program, ApiFixture, Clock, Commands, SaveGate

### Community 89 - "Review Focus"
Cohesion: 0.22
Nodes (8): Global Constraints, Review Focus, ✓ Task 2: Centred popovers and the wide window, ✓ Task 3: Quick add, ✓ Task 4: Notes, links, history, ✓ Task 5: The remaining fields, ✓ Task 6: Delete and duplicate, then check, Web task window Implementation Plan

### Community 90 - "Rect"
Cohesion: 0.08
Nodes (32): Task 2: Tall cards on the map, aboveLabelWidth(), drawOrder(), depth(), groupCss(), milestoneText(), overlapAreas(), Parents (+24 more)

### Community 91 - "Web: open, edit and move tasks"
Cohesion: 0.15
Nodes (12): Anti-goals, Approaches, Behaviour, Cards that show their content, Decided by the owner (2026-12-03), Goals, Intent and why, My calls (not discussed with the owner) (+4 more)

### Community 92 - "compilerOptions"
Cohesion: 0.14
Nodes (13): @tsconfig/svelte/tsconfig.json, compilerOptions, allowArbitraryExtensions, allowJs, checkJs, module, moduleDetection, noEmit (+5 more)

### Community 93 - "CompletionListResponse"
Cohesion: 0.38
Nodes (3): CompletionListResponse, CompletionMappings, CompletionResponse

### Community 94 - "TaskMilestoneWorkflowTests"
Cohesion: 0.43
Nodes (3): SetTaskMilestoneRequest, MilestoneId, TaskMilestoneWorkflowTests

### Community 97 - "RecurrenceLimitTests"
Cohesion: 0.26
Nodes (3): RecurrenceLimitTests, FixedClock, LocalTimeZone

### Community 98 - "IClassFixture"
Cohesion: 0.06
Nodes (10): AuthOffTests, CalendarApiTests, CalendarWithAuthTests, CorsDefaultTests, FixedWindowRateLimitTests, RateLimitBeforeAuthTests, RateLimitOffTests, SlidingWindowRateLimitTests (+2 more)

### Community 99 - "Task"
Cohesion: 0.05
Nodes (77): Task 7: Shared state, Task 10: Selecting and dragging in the view, Task 11: Removing, keyboard, search, cached layout, Task 9: Selecting and adding to groups (rules and state), Constraints, api, ChangedElsewhereError, createApi() (+69 more)

### Community 101 - "data.svelte.ts"
Cohesion: 0.04
Nodes (85): Task 10: Add popovers and Filter popover, Task 5: Form drafts and validation (pure), createGroup(), listGroups(), Seen, stubApi(), createMilestone(), listMilestones() (+77 more)

### Community 102 - "task-edit.ts"
Cohesion: 0.08
Nodes (40): RFC-7396, Task 1: Branch, folder skeleton, move Login, ✓ Task 1: Form rules, components, $defs, operations, paths, webhooks (+32 more)

### Community 103 - "Web: top bar, filters, dashboard and add forms"
Cohesion: 0.40
Nodes (4): Decided, Intent, My calls, Web: top bar, filters, dashboard and add forms

### Community 104 - "CurrentUser.cs"
Cohesion: 0.13
Nodes (7): TaskTracker.Api.Infrastructure, HttpCurrentUser, Id, ICurrentUser, Id, NoCurrentUser, Id

### Community 107 - "Group"
Cohesion: 0.05
Nodes (24): GroupMappings, Group, Archived, Color, Description, Id, Links, Name (+16 more)

### Community 110 - "MilestoneWorkflowTests"
Cohesion: 0.09
Nodes (14): MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate, MilestoneStatus (+6 more)

### Community 112 - "StatusType"
Cohesion: 0.14
Nodes (10): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+2 more)

### Community 114 - "App.svelte"
Cohesion: 0.05
Nodes (44): Task 3: View and filter logic (pure), Task 8: App shell, svelte, busy, email, error, { onsignedin }, password (+36 more)

### Community 118 - "Folder guide"
Cohesion: 0.40
Nodes (4): Folder guide, Opening, editing and moving tasks, TaskTracker.Web, The Group map

### Community 119 - "ConcurrencyApiTests"
Cohesion: 0.12
Nodes (4): DbErrors, GroupResponse, ConcurrencyApiTests, ListLogger

### Community 121 - "Web: the task window and quick add"
Cohesion: 0.25
Nodes (7): Anti-goals, Approaches, Goals, Intent and why, Non-goals, Rules the builder must keep, Web: the task window and quick add

### Community 122 - "ZonedTimeProvider"
Cohesion: 0.18
Nodes (6): TimeZoneHardening, ZonedTimeProvider, LocalTimeZone, TimestampFrequency, ZonedTimeProviderTests, UtcClock

### Community 123 - "RecurrenceOptions"
Cohesion: 0.50
Nodes (3): RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs

### Community 124 - "TaskNote"
Cohesion: 0.17
Nodes (7): NoteMappings, TaskNote, Body, CreatedAt, Id, Kind, TaskId

### Community 125 - "API V0.3.0: subtask counts, locations, calendar"
Cohesion: 0.18
Nodes (10): Anti-goals, API V0.3.0: subtask counts, locations, calendar, Approaches, Behaviour, Data, Goals, Intent and why, My calls (not discussed with the owner) (+2 more)

### Community 126 - "RateLimitOptions"
Cohesion: 0.29
Nodes (7): RateLimitOptions, Enabled, Mode, PermitLimit, QueueLimit, SegmentsPerWindow, WindowSeconds

### Community 128 - "Web: subtasks"
Cohesion: 0.22
Nodes (8): Anti-goals, Approaches, Behaviour, Goals, Intent and why, Non-goals, Web: subtasks, What is left to the builder

### Community 129 - "RepeatFrom"
Cohesion: 0.67
Nodes (3): RepeatFrom, Completion, Schedule

### Community 130 - "SearchScope"
Cohesion: 0.50
Nodes (3): SearchScope, Title, TitleAndDescription

### Community 133 - "WaitRequest"
Cohesion: 0.40
Nodes (3): WaitRequest, FollowUpDate, WaitingOn

### Community 134 - "board.ts"
Cohesion: 0.10
Nodes (25): Global Constraints, Review Focus, Task 12: Board view, Task 13: Final check and graph, Task 6: Dashboard and Board logic (pure), Web app shell, popovers, Dashboard and Board: Implementation Plan, Global Constraints, Review Focus (+17 more)

### Community 137 - "ServiceResult"
Cohesion: 0.33
Nodes (3): ServiceResult, Problem, Succeeded

### Community 139 - "ImportNoteRequest"
Cohesion: 0.29
Nodes (4): ImportNoteRequest, Body, CreatedAt, Kind

## Knowledge Gaps
- **350 isolated node(s):** `Now`, `Note`, `Body`, `Kind`, `RFC-7396` (+345 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1142 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **42 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StatusType` connect `StatusType` to `EndpointSummary`, `TaskWorkflow.MoveInListAsync`, `TaskItem`, `TaskWorkflowTests`, `TasksController.GetAll`, `StatusMovesWorkflowTests`, `TaskWorkflow.CopyAsync`, `WaitingAndReviewApiTests`, `DateTime`, `BulkCompleteApiTests`, `MilestoneWorkflowTests`, `CancellationToken`, `ServiceResult`, `TaskTracker.Api.Dtos`, `InvalidOperationException`, `status-changes.svelte.ts`, `CreateDoneApiTests`?**
  _High betweenness centrality (0.207) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Now`, `Note`, `Body` to the rest of the system?**
  _350 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Dashboard.svelte` be split into smaller, more focused modules?**
  _Cohesion score 0.05194805194805195 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `status-changes.svelte.ts` to `StatusType`, `Task`, `board.ts`?**
  _High betweenness centrality (0.205) - this node is a cross-community bridge._
- **Should `EndpointSummary` be split into smaller, more focused modules?**
  _Cohesion score 0.10057471264367816 - nodes in this community are weakly interconnected._
- **Why does `Task 5: Form drafts and validation (pure)` connect `data.svelte.ts` to `GroupRequest`, `MilestoneWorkflowTests`, `board.ts`?**
  _High betweenness centrality (0.187) - this node is a cross-community bridge._