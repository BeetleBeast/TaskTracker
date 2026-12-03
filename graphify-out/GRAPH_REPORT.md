# Graph Report - TaskTracker  (2026-12-03)

## Corpus Check
- 359 files · ~293,013 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 4593 nodes · 16878 edges · 144 communities (101 shown, 43 thin omitted)
- Extraction: 92% EXTRACTED · 8% INFERRED · 0% AMBIGUOUS · INFERRED: 1328 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `38b5fb01`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Dashboard.svelte
- EndpointSummary
- types.ts
- TaskItem
- MilestonesApiTests
- TaskWorkflowTests
- AddTaskPopover.svelte
- CopyApiTests
- NotesApiTests
- drag.ts
- DependenciesApiTests
- CopyNode
- Milestone
- WaitingAndReviewApiTests
- ImportNames
- BulkCompleteApiTests
- TaskPatchApiTests
- ImportTaskRequest
- ServiceResult
- TaskTracker.Api.Dtos
- RankApiTests
- TaskDtoTests
- Task (entity and fields)
- package.json
- ImportApiTests
- GroupWorkflowTests
- map.svelte.ts
- CreateDoneApiTests
- TaskTracker.Api.Model
- Fact
- TestSqlServer.CreateDatabaseAsync
- TaskDbContext
- TaskPersistenceTests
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
- GroupRequest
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
- Task
- status-changes.svelte.ts
- ReminderRuleTests
- TaskNote
- HardenedApiFactory.ConfigureWebHost
- Setup
- JsonSerializerOptions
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
- microsoft_aspnetcore_mvc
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
- Rect
- IEnumerable
- TaskMappings
- Minimap.svelte
- Review Focus
- Rect
- Web: open, edit and move tasks
- compilerOptions
- ITaskRepository.NextRankAsync
- ETags.Version
- BatchOrder.Sort
- HealthExtensions
- RecurrenceLimitTests
- IClassFixture
- Task
- NoteWorkflow.AddAsync
- data.svelte.ts
- task-edit.ts
- CurrentUser.cs
- ErrorHandlingExtensions.AddApiErrorHandling
- TasksController.GetAll
- Group
- CLAUDE.md
- TaskPatchDtoTests
- MilestoneWorkflowTests
- pointer.svelte.test.ts
- StatusType
- LocationApiTests
- App.svelte
- tsconfig.json
- Folder guide
- Func
- ApiKeyExtensions.AddApiKeyAuth
- Web: the task window and quick add
- TimeProvider
- LinkDto
- TaskNote
- API V0.3.0: subtask counts, locations, calendar
- RateLimitOptions
- WebAppHosting
- Web: subtasks
- RepeatFrom
- SearchScope
- Login.svelte
- WaitRequest
- Review Focus
- ProblemKind
- IValidatableObject
- ServiceResult
- AccountEndpoints.MapAccountApi
- ImportNoteRequest
- TagResponse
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
- `Task 1: Counting` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-subtasks.md → TaskTracker.Web/src/api/tasks.ts
- `Task 5: Form and patch (pure)` --references--> `rebase()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/task-edit.ts
- `Task 2: "2 of 5" on cards` --references--> `progressLabel()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-subtasks.md → TaskTracker.Web/src/lib/subtasks.ts
- `Task 3: View and filter logic (pure)` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/api/tasks.ts
- `Task 12: Board view` --references--> `listTasks()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/api/tasks.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (144 total, 43 thin omitted)

### Community 0 - "Dashboard.svelte"
Cohesion: 0.10
Nodes (31): Task 11: Dashboard view, Task 7: Map state (layout, tasks, stats), countTasks(), listTasks(), dashboardQueries(), localDate(), milestonePercent(), openMilestones() (+23 more)

### Community 1 - "EndpointSummary"
Cohesion: 0.08
Nodes (12): ApiControllerBase, CalendarController, GroupsController, MilestonesController, NotesController, ServiceResultExtensions, TagsController, TasksController (+4 more)

### Community 2 - "types.ts"
Cohesion: 0.03
Nodes (100): Task 12: Board view, Task 6: Dashboard and Board logic (pure), Global Constraints, Task 6: Hints and loading rules (pure), Web Group map: Implementation Plan, Global Constraints, Review Focus, Task 11: End to end, notes, review (+92 more)

### Community 3 - "TaskItem"
Cohesion: 0.04
Nodes (40): HistoryModel, CompletedAt, CreatedAt, UpdatedAt, TaskItem, Assignee, CompletionCount, Dependencies (+32 more)

### Community 5 - "TaskWorkflowTests"
Cohesion: 0.09
Nodes (4): SetTaskGroupsRequest, GroupIds, BulkCompleteWorkflowTests, TaskWorkflowTests

### Community 6 - "AddTaskPopover.svelte"
Cohesion: 0.09
Nodes (26): dayLabel(), DayPick, dayPicks(), iso(), plus(), groupOptions(), groupsOf(), isInGroup() (+18 more)

### Community 7 - "CopyApiTests"
Cohesion: 0.11
Nodes (3): CopyTaskResponse, ImportResponse, CopyApiTests

### Community 8 - "NotesApiTests"
Cohesion: 0.21
Nodes (3): NoteListResponse, NoteResponse, NotesApiTests

### Community 9 - "drag.ts"
Cohesion: 0.11
Nodes (24): DRAG_THRESHOLD, dragNote(), DropPreview, dropText(), echoNotes(), EDGE_SPEED, EDGE_ZONE, edgeVelocity() (+16 more)

### Community 10 - "DependenciesApiTests"
Cohesion: 0.07
Nodes (3): ConcurrencyApiTests, DependenciesApiTests, ListLogger

### Community 11 - "CopyNode"
Cohesion: 0.12
Nodes (11): TaskWorkflow, CopyNode, Index, Parent, Path, Place, Request, ShiftFailed (+3 more)

### Community 12 - "Milestone"
Cohesion: 0.06
Nodes (19): Milestone, Description, GroupId, Id, Kind, Name, OwnerId, ReachedAt (+11 more)

### Community 14 - "ImportNames"
Cohesion: 0.12
Nodes (6): GroupName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 17 - "ImportTaskRequest"
Cohesion: 0.07
Nodes (29): ImportTaskRequest, Assignee, BlockedBy, CompletedAt, CreatedAt, Description, DueDate, FollowUpDate (+21 more)

### Community 18 - "ServiceResult"
Cohesion: 0.06
Nodes (20): SetTaskMilestoneRequest, MilestoneId, SaveGuard, ServiceProblem, Detail, Errors, Kind, Title (+12 more)

### Community 19 - "TaskTracker.Api.Dtos"
Cohesion: 0.08
Nodes (3): TaskTracker.Api.Dtos, ReachMilestoneRequest, MoveOpenTasksTo

### Community 20 - "RankApiTests"
Cohesion: 0.14
Nodes (4): BulkTasksResponse, TaskListResponse, TaskResponse, RankApiTests

### Community 21 - "TaskDtoTests"
Cohesion: 0.12
Nodes (3): UpdateTaskRequest, Status, TaskDtoTests

### Community 22 - "Task (entity and fields)"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.07
Nodes (34): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+26 more)

### Community 26 - "map.svelte.ts"
Cohesion: 0.04
Nodes (95): cardRows(), combineQueries(), hintsFromTasks(), browserStorage(), coversExactly(), isRect(), loadLayout(), saveLayout() (+87 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.11
Nodes (7): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Infrastructure, TaskTracker.Api.Service, TaskTracker.Api.Repositories, TaskTracker.Tests

### Community 31 - "TaskDbContext"
Cohesion: 0.06
Nodes (14): TaskDbContext, CalendarFeeds, Completions, Dependencies, Groups, Milestones, Notes, TaskGroups (+6 more)

### Community 32 - "TaskPersistenceTests"
Cohesion: 0.18
Nodes (4): TaskGroup, GroupId, TaskId, TaskPersistenceTests

### Community 34 - "TaskWorkflow.MoveInListAsync"
Cohesion: 0.18
Nodes (8): MovePosition, First, Last, MoveTaskRequest, After, Before, Position, RankWorkflowTests

### Community 35 - "HashSet"
Cohesion: 0.11
Nodes (7): HistoryRequest, CompletedAt, CreatedAt, GroupMembership, GroupTree, GroupTaskCounts, TaskTree

### Community 36 - "TaskWorkflow.ImportAsync"
Cohesion: 0.28
Nodes (5): ImportRequest, CreateMissing, Tasks, ImportOutcome, ImportWorkflowTests

### Community 37 - "colors.ts"
Cohesion: 0.09
Nodes (32): Task 4: Colours and marks (pure), Task 9: Shared components, colors, { groups, size = 16 }, names, chromaOf(), closestGroup(), colorDistance() (+24 more)

### Community 38 - "vitest"
Cohesion: 0.08
Nodes (41): Task 8: Map view (rendering, pan, zoom, key, minimap), distance(), FIT_PADDING, FLIGHT_MS, flightAt(), focusRect(), gesture(), keyViewport() (+33 more)

### Community 39 - "MapPointer"
Cohesion: 0.17
Nodes (5): movedPast(), onsurfacepointerdown(), MapPointer, modified(), PointerHost

### Community 40 - "LinksRuleTests"
Cohesion: 0.23
Nodes (4): SetTaskLinksRequest, Links, Link, LinksRuleTests

### Community 44 - "TaskWorkflow.CopyAsync"
Cohesion: 0.17
Nodes (11): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, TaskDependency (+3 more)

### Community 45 - "GroupRequest"
Cohesion: 0.19
Nodes (8): GroupRequest, Archived, Color, Description, Links, Name, ParentId, GroupTaskCount

### Community 46 - "Theory"
Cohesion: 0.11
Nodes (4): AuthOnTests, Factory, CorsAllowListTests, ETagTests

### Community 47 - "ProgressAndAssigneeRuleTests"
Cohesion: 0.11
Nodes (7): CreateTaskRequest, CompletedAt, CreatedAt, Status, SetTaskAssigneeRequest, Assignee, ProgressAndAssigneeRuleTests

### Community 48 - "SearchBox.svelte"
Cohesion: 0.06
Nodes (42): emptyFilter, Filter, isFilterActive(), SEARCH_DEBOUNCE_MS, searchDebounce(), toTaskQuery(), matchGroups(), notFoundText() (+34 more)

### Community 49 - "CommandCounter.ReaderExecutingAsync"
Cohesion: 0.18
Nodes (3): CommandCounter, Count, SaveGate

### Community 50 - "Links.svelte"
Cohesion: 0.18
Nodes (12): add(), check(), clean(), draft, editing, label, links, problem (+4 more)

### Community 51 - "IConfiguration"
Cohesion: 0.20
Nodes (3): AccountsExtensions, ConfigList, HardeningExtensions

### Community 52 - "HardenedApiFactory"
Cohesion: 0.13
Nodes (10): AccountsTests, AuthEnvironmentVariableStyleTests, AllowedHostsTests, Factory, HardenedApiFactory, Logs, TimeZoneConfigurationTests, Accounts (+2 more)

### Community 53 - "ApiKeyAuthenticationHandler"
Cohesion: 0.14
Nodes (4): ApiKeyAuthenticationHandler, ApiKeyStore, Count, Enabled

### Community 54 - "geometry.ts"
Cohesion: 0.09
Nodes (41): Task 1: Geometry, Task 2: Regions (where a card may go), labelArea(), area(), carve(), cellsIn(), contains(), hasArea() (+33 more)

### Community 55 - "GroupMap.svelte"
Cohesion: 0.06
Nodes (44): onkeydown(), expired, {
    message,
    lasting = false,
    onundo,
    shortcut,
  }, isTextEntry(), mapShortcut(), free, openPopover(), clearOnEscape() (+36 more)

### Community 56 - "Task"
Cohesion: 0.06
Nodes (8): Program, ApiFixture, Clock, Commands, SaveGate, OperabilityApiTests, ProgressAndAssigneeApiTests, WebAppHostingTests

### Community 57 - "status-changes.svelte.ts"
Cohesion: 0.04
Nodes (108): Task 10: Board drag, Task 7: The open task, ifMatch(), addNote(), completeTask(), Completion, copyTask(), deleteTask() (+100 more)

### Community 58 - "ReminderRuleTests"
Cohesion: 0.16
Nodes (9): ReminderDto, MinutesBefore, Of, ReminderMappings, Reminder, ReminderAnchor, Due, Scheduled (+1 more)

### Community 59 - "TaskNote"
Cohesion: 0.16
Nodes (7): INoteRepository, NotePage, NoteRepository, FakeNoteRepository, All, Saves, TaskIds

### Community 61 - "Setup"
Cohesion: 0.18
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "JsonSerializerOptions"
Cohesion: 0.19
Nodes (3): CalendarFeedResponse, CalendarTokenResponse, CalendarApiTests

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
Cohesion: 0.10
Nodes (34): Review Focus, Task 11: Removing, keyboard, search, cached layout, Task 12: Final check and notes, Task 3: Group layout, Task 4: Placing cards, Task 5: Viewport maths, Block, cardBlock() (+26 more)

### Community 67 - "Web app structure and first screens"
Cohesion: 0.11
Nodes (17): Anti-goals, API changes that may come later (not in this round, ask the owner first), Approaches, Decided by the owner, Folder structure, Folders, routing and state (my calls, not discussed with the owner), Goals, Group map behaviour (+9 more)

### Community 68 - "TaskCompletion"
Cohesion: 0.15
Nodes (10): CompletionMappings, CompletionResponse, TaskCompletion, CompletedAt, DueDate, Id, Note, ScheduledDate (+2 more)

### Community 69 - "http"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 71 - "TaskService"
Cohesion: 0.12
Nodes (6): RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs, LastOccurrenceException, TaskService, Step

### Community 73 - "TaskInput"
Cohesion: 0.07
Nodes (25): TaskInput, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, Latitude (+17 more)

### Community 75 - "HttpClient"
Cohesion: 0.21
Nodes (3): AccountTool, AppUser, OwnerSeamTests

### Community 76 - "ImportNode"
Cohesion: 0.13
Nodes (14): ImportNode, Blockers, Children, GroupIds, Index, Key, MilestoneId, Parent (+6 more)

### Community 77 - "TasksController.GetAll"
Cohesion: 0.17
Nodes (11): SortOrder, Asc, Desc, TaskSort, CreatedAt, DueDate, Priority, Rank (+3 more)

### Community 78 - "DateTime"
Cohesion: 0.24
Nodes (5): CalendarDates, Both, Due, Scheduled, CalendarFile

### Community 79 - "CancellationToken"
Cohesion: 0.04
Nodes (23): CalendarRepository, ICalendarRepository, CompletionPage, ITaskRepository, MilestoneName, TaskRank, TaskRepository, CurrentOwnerId (+15 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 81 - "ApiKeyAuthentication.cs"
Cohesion: 0.06
Nodes (4): TaskTracker.Api.Hardening, TaskTracker.Api.Formatters, ApiKeyDefaults, RateLimitHardening

### Community 85 - "Rect"
Cohesion: 0.11
Nodes (20): Rect, CARD, oldestFirst(), PlaceTask, placeTasks(), find(), fits(), regionOf() (+12 more)

### Community 88 - "Minimap.svelte"
Cohesion: 0.24
Nodes (10): groupCss(), bounds, BOX, colors, jump(), onpointerdown(), onpointermove(), {
    rects,
    viewport,
    size,
    onjump,
  } (+2 more)

### Community 89 - "Review Focus"
Cohesion: 0.22
Nodes (8): Global Constraints, Review Focus, ✓ Task 2: Centred popovers and the wide window, ✓ Task 3: Quick add, ✓ Task 4: Notes, links, history, ✓ Task 5: The remaining fields, ✓ Task 6: Delete and duplicate, then check, Web task window Implementation Plan

### Community 90 - "Rect"
Cohesion: 0.10
Nodes (22): Task 2: Tall cards on the map, aboveLabelWidth(), drawOrder(), depth(), milestoneText(), overlapAreas(), Parents, readingOrder() (+14 more)

### Community 91 - "Web: open, edit and move tasks"
Cohesion: 0.15
Nodes (12): Anti-goals, Approaches, Behaviour, Cards that show their content, Decided by the owner (2026-12-03), Goals, Intent and why, My calls (not discussed with the owner) (+4 more)

### Community 92 - "compilerOptions"
Cohesion: 0.14
Nodes (13): @tsconfig/svelte/tsconfig.json, compilerOptions, allowArbitraryExtensions, allowJs, checkJs, module, moduleDetection, noEmit (+5 more)

### Community 98 - "IClassFixture"
Cohesion: 0.05
Nodes (16): AuthOffTests, Factory, CalendarWithAuthTests, Factory, CorsDefaultTests, Factory, FixedWindowRateLimitTests, Factory (+8 more)

### Community 99 - "Task"
Cohesion: 0.05
Nodes (72): Task 10: Selecting and dragging in the view, Task 9: Selecting and adding to groups (rules and state), Constraints, ChangedElsewhereError, createApi(), UnauthorizedError, stubApi(), stubApi() (+64 more)

### Community 100 - "NoteWorkflow.AddAsync"
Cohesion: 0.29
Nodes (5): NoteRequest, Body, Kind, NoteWorkflow, NoteWorkflowTests

### Community 101 - "data.svelte.ts"
Cohesion: 0.05
Nodes (85): Global Constraints, Review Focus, Task 10: Add popovers and Filter popover, Task 13: Final check and graph, Task 2: API layer, Task 5: Form drafts and validation (pure), Task 7: Shared state, Task 8: App shell (+77 more)

### Community 102 - "task-edit.ts"
Cohesion: 0.08
Nodes (47): RFC-7396, Task 1: Branch, folder skeleton, move Login, ✓ Task 1: Form rules, components, $defs, operations, paths, webhooks (+39 more)

### Community 104 - "CurrentUser.cs"
Cohesion: 0.22
Nodes (6): HttpCurrentUser, Id, ICurrentUser, Id, NoCurrentUser, Id

### Community 106 - "TasksController.GetAll"
Cohesion: 0.11
Nodes (4): ParentLink, TagCount, TaskFilter, TaskPage

### Community 107 - "Group"
Cohesion: 0.04
Nodes (24): GroupMappings, Group, Archived, Color, Description, Id, Links, Name (+16 more)

### Community 110 - "MilestoneWorkflowTests"
Cohesion: 0.08
Nodes (15): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate (+7 more)

### Community 111 - "pointer.svelte.test.ts"
Cohesion: 0.13
Nodes (12): at(), captured, card(), carry(), clickSwallowed(), element(), empty, Fake (+4 more)

### Community 112 - "StatusType"
Cohesion: 0.15
Nodes (10): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+2 more)

### Community 114 - "App.svelte"
Cohesion: 0.05
Nodes (43): Task 3: View and filter logic (pure), svelte, Group, groups, task, Lod, parseView(), View (+35 more)

### Community 118 - "Folder guide"
Cohesion: 0.40
Nodes (4): Folder guide, Opening, editing and moving tasks, TaskTracker.Web, The Group map

### Community 120 - "ApiKeyExtensions.AddApiKeyAuth"
Cohesion: 0.15
Nodes (4): AccountDefaults, ApiKeyAuthorizationHandler, ApiKeyExtensions, ApiKeyRequirement

### Community 121 - "Web: the task window and quick add"
Cohesion: 0.25
Nodes (7): Anti-goals, Approaches, Goals, Intent and why, Non-goals, Rules the builder must keep, Web: the task window and quick add

### Community 122 - "TimeProvider"
Cohesion: 0.09
Nodes (15): TimeZoneHardening, ZonedTimeProvider, LocalTimeZone, TimestampFrequency, TestClock, LocalTimeZone, Now, FixedClock (+7 more)

### Community 123 - "LinkDto"
Cohesion: 0.29
Nodes (5): LinkDto, Label, ThumbnailUrl, Url, LinkMappings

### Community 124 - "TaskNote"
Cohesion: 0.14
Nodes (11): NoteMappings, NoteKind, Decision, Feedback, Log, TaskNote, Body, CreatedAt (+3 more)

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

### Community 132 - "Login.svelte"
Cohesion: 0.29
Nodes (6): busy, email, error, { onsignedin }, password, submit()

### Community 133 - "WaitRequest"
Cohesion: 0.40
Nodes (3): WaitRequest, FollowUpDate, WaitingOn

### Community 134 - "Review Focus"
Cohesion: 0.29
Nodes (6): Global Constraints, Review Focus, Task 1: Counting, Task 2: "2 of 5" on cards, Task 5: Records, Web subtasks Implementation Plan

### Community 135 - "ProblemKind"
Cohesion: 0.40
Nodes (5): ProblemKind, Conflict, NotFound, PreconditionFailed, Validation

### Community 136 - "IValidatableObject"
Cohesion: 0.33
Nodes (5): BulkCompleteRequest, Ids, Note, SetTaskBlockedByRequest, BlockedBy

### Community 137 - "ServiceResult"
Cohesion: 0.33
Nodes (3): ServiceResult, Problem, Succeeded

### Community 139 - "ImportNoteRequest"
Cohesion: 0.40
Nodes (4): ImportNoteRequest, Body, CreatedAt, Kind

## Knowledge Gaps
- **350 isolated node(s):** `Now`, `Body`, `Kind`, `RFC-7396`, `Id` (+345 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1121 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **43 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StatusType` connect `StatusType` to `EndpointSummary`, `TaskWorkflow.MoveInListAsync`, `data.svelte.ts`, `TaskWorkflowTests`, `TasksController.GetAll`, `StatusMovesWorkflowTests`, `TaskWorkflow.CopyAsync`, `WaitingAndReviewApiTests`, `MilestoneWorkflowTests`, `ProgressAndAssigneeRuleTests`, `BulkCompleteApiTests`, `Theory`, `ServiceResult`, `TaskTracker.Api.Dtos`, `TaskDtoTests`, `CreateDoneApiTests`, `Fact`?**
  _High betweenness centrality (0.195) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Now`, `Body`, `Kind` to the rest of the system?**
  _350 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Dashboard.svelte` be split into smaller, more focused modules?**
  _Cohesion score 0.10084033613445378 - nodes in this community are weakly interconnected._
- **Why does `Task 5: Form drafts and validation (pure)` connect `data.svelte.ts` to `GroupRequest`, `MilestoneWorkflowTests`?**
  _High betweenness centrality (0.194) - this node is a cross-community bridge._
- **Should `EndpointSummary` be split into smaller, more focused modules?**
  _Cohesion score 0.08250825082508251 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `data.svelte.ts` to `StatusType`, `status-changes.svelte.ts`, `Task`?**
  _High betweenness centrality (0.191) - this node is a cross-community bridge._