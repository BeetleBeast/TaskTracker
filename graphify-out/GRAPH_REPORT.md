# Graph Report - TaskTracker  (2026-12-03)

## Corpus Check
- 341 files · ~284,568 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 4435 nodes · 16476 edges · 145 communities (85 shown, 60 thin omitted)
- Extraction: 92% EXTRACTED · 8% INFERRED · 0% AMBIGUOUS · INFERRED: 1317 edges (avg confidence: 0.85)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `c716e9a9`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Dashboard.svelte
- EndpointSummary
- types.ts
- TaskItem
- MilestonesApiTests
- TaskWorkflowTests
- MilestoneWorkflow.UpdateAsync
- CopyApiTests
- NotesApiTests
- AccountTool.RunAsync
- DependenciesApiTests
- JsonElement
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
- TasksApiTests
- TaskWorkflow.MoveInListAsync
- HashSet
- ConcurrencyApiTests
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
- CompletionsApiTests
- FakeTaskRepository.Seed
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
- CompletionListResponse
- http
- HardeningExtensions.UseApiHardening
- TaskService
- TaskResponse
- TaskInput
- FakeGroupRepository
- HttpClient
- ValidationErrors
- TasksController.GetAll
- WebAppHostingTests
- CancellationToken
- compilerOptions
- ApiKeyAuthentication.cs
- LinksApiTests
- Copilot Instructions
- LICENSE.txt
- place-tasks.test.ts
- IEnumerable
- TaskMappings
- GroupRepository
- UpdateTaskRequest
- Rect
- Web: open, edit and move tasks
- compilerOptions
- ETags.Version
- BatchOrder.Sort
- HealthExtensions
- RecurrenceLimitTests
- AuthOffTests
- Task
- NoteWorkflow.AddAsync
- data.svelte.ts
- schema.d.ts
- ApiKeyAuthentication.cs
- ErrorHandlingExtensions.AddApiErrorHandling
- TasksController.GetAll
- Group
- CLAUDE.md
- TaskPatchDtoTests
- MilestoneWorkflow.ReachAsync
- pointer.svelte.test.ts
- StatusType
- LocationApiTests
- App.svelte
- tsconfig.json
- Folder guide
- Func
- ApiKeyExtensions.AddApiKeyAuth
- Camera
- TimeProvider
- GroupWorkflow.CheckRequestAsync
- NoteKind
- API V0.3.0: subtask counts, locations, calendar
- RateLimitOptions
- WebAppHosting
- Web: subtasks
- RepeatFrom
- SearchScope
- Program.cs
- Login.svelte
- WaitRequest
- RecurrenceLimitApiTests
- ProblemKind
- FixedWindowRateLimitTests
- RateLimitBeforeAuthTests
- RateLimitOffTests
- SlidingWindowRateLimitTests
- NoPathSeparatorAttribute
- WebAppHostingTests.cs
- GroupTaskCounts.cs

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
- `Task 2: "2 of 5" on cards` --references--> `progressLabel()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-subtasks.md → TaskTracker.Web/src/lib/subtasks.ts
- `Task 3: View and filter logic (pure)` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/api/tasks.ts
- `Task 11: Dashboard view` --references--> `listTasks()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/api/tasks.ts
- `Task 12: Board view` --references--> `listTasks()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/api/tasks.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (145 total, 60 thin omitted)

### Community 0 - "Dashboard.svelte"
Cohesion: 0.04
Nodes (72): Global Constraints, Review Focus, Task 11: Dashboard view, Task 12: Board view, Task 13: Final check and graph, Task 6: Dashboard and Board logic (pure), Task 7: Shared state, Web app shell, popovers, Dashboard and Board: Implementation Plan (+64 more)

### Community 1 - "EndpointSummary"
Cohesion: 0.09
Nodes (9): ApiControllerBase, CalendarController, GroupsController, MilestonesController, NotesController, ServiceResultExtensions, TasksController, Now (+1 more)

### Community 2 - "types.ts"
Cohesion: 0.04
Nodes (76): Global Constraints, Review Focus, Task 10: Board drag, Task 11: End to end, notes, review, Task 1: Card content, Task 3: API calls, Task 4: Status moves (pure), Task 5: Form and patch (pure) (+68 more)

### Community 3 - "TaskItem"
Cohesion: 0.04
Nodes (39): TaskItem, Assignee, CompletionCount, Dependencies, Description, DueDate, FollowUpDate, History (+31 more)

### Community 5 - "TaskWorkflowTests"
Cohesion: 0.15
Nodes (3): SetTaskGroupsRequest, GroupIds, TaskWorkflowTests

### Community 6 - "MilestoneWorkflow.UpdateAsync"
Cohesion: 0.09
Nodes (13): MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate, MilestoneStatus (+5 more)

### Community 7 - "CopyApiTests"
Cohesion: 0.11
Nodes (3): CopyTaskResponse, ImportResponse, CopyApiTests

### Community 8 - "NotesApiTests"
Cohesion: 0.18
Nodes (4): NoteListResponse, NoteMappings, NoteResponse, NotesApiTests

### Community 12 - "Milestone"
Cohesion: 0.10
Nodes (12): MilestoneMappings, Milestone, Description, GroupId, Id, Kind, Name, OwnerId (+4 more)

### Community 14 - "ImportNames"
Cohesion: 0.13
Nodes (6): GroupName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 15 - "BulkCompleteApiTests"
Cohesion: 0.08
Nodes (9): AccountEndpoints, ApiFixture, Clock, Commands, SaveGate, CommandCounter, Count, BulkCompleteApiTests (+1 more)

### Community 17 - "ImportTaskRequest"
Cohesion: 0.06
Nodes (37): ImportNoteRequest, Body, CreatedAt, Kind, ImportRequest, CreateMissing, Tasks, ImportTaskRequest (+29 more)

### Community 18 - "ServiceResult"
Cohesion: 0.08
Nodes (16): SetTaskMilestoneRequest, MilestoneId, SaveGuard, ServiceProblem, Detail, Errors, Kind, Title (+8 more)

### Community 19 - "TaskTracker.Api.Dtos"
Cohesion: 0.08
Nodes (8): TaskTracker.Api.Dtos, TaskTracker.Api.Controllers, BulkTasksResponse, CompletionRequest, Note, ReachMilestoneRequest, MoveOpenTasksTo, TagResponse

### Community 21 - "TaskDtoTests"
Cohesion: 0.12
Nodes (5): CreateTaskRequest, CompletedAt, CreatedAt, Status, TaskDtoTests

### Community 22 - "Task (entity and fields)"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.07
Nodes (34): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+26 more)

### Community 26 - "map.svelte.ts"
Cohesion: 0.03
Nodes (101): CardContent, cardContent(), cardRows(), EXTRA_LINES, showsContent(), Source, link, hintsFromTasks() (+93 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.10
Nodes (8): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Infrastructure, TaskTracker.Api.Service, TaskTracker.Api.Repositories, TaskTracker.Tests, BatchOrder

### Community 31 - "TaskDbContext"
Cohesion: 0.05
Nodes (15): TaskDbContext, CalendarFeeds, Completions, Dependencies, Groups, Milestones, Notes, TaskGroups (+7 more)

### Community 32 - "TaskPersistenceTests"
Cohesion: 0.18
Nodes (4): TaskGroup, GroupId, TaskId, TaskPersistenceTests

### Community 34 - "TaskWorkflow.MoveInListAsync"
Cohesion: 0.17
Nodes (8): MovePosition, First, Last, MoveTaskRequest, After, Before, Position, RankWorkflowTests

### Community 35 - "HashSet"
Cohesion: 0.11
Nodes (6): HistoryRequest, CompletedAt, CreatedAt, GroupMembership, GroupTree, TaskTree

### Community 37 - "colors.ts"
Cohesion: 0.06
Nodes (44): Task 4: Colours and marks (pure), Task 9: Shared components, Global Constraints, Task 8: Map view (rendering, pan, zoom, key, minimap), Web Group map: Implementation Plan, Group, colors, { groups, size = 16 } (+36 more)

### Community 38 - "vitest"
Cohesion: 0.09
Nodes (41): distance(), FIT_PADDING, FLIGHT_MS, flightAt(), focusRect(), gesture(), keyViewport(), middle() (+33 more)

### Community 39 - "MapPointer"
Cohesion: 0.11
Nodes (14): edgeVelocity(), along(), movedPast(), groupsAt(), screenToWorld(), pointIn(), onsurfacepointerdown(), browser (+6 more)

### Community 40 - "LinksRuleTests"
Cohesion: 0.19
Nodes (8): LinkDto, Label, ThumbnailUrl, Url, SetTaskLinksRequest, Links, Link, LinksRuleTests

### Community 44 - "TaskWorkflow.CopyAsync"
Cohesion: 0.08
Nodes (22): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, TaskDependency (+14 more)

### Community 45 - "GroupRequest"
Cohesion: 0.14
Nodes (9): GroupMappings, GroupRequest, Archived, Color, Description, Links, Name, ParentId (+1 more)

### Community 46 - "Theory"
Cohesion: 0.08
Nodes (5): AuthOnTests, CalendarWithAuthTests, Factory, CorsAllowListTests, ETagTests

### Community 47 - "ProgressAndAssigneeRuleTests"
Cohesion: 0.17
Nodes (3): SetTaskAssigneeRequest, Assignee, ProgressAndAssigneeRuleTests

### Community 48 - "SearchBox.svelte"
Cohesion: 0.06
Nodes (43): emptyFilter, Filter, isFilterActive(), SEARCH_DEBOUNCE_MS, searchDebounce(), toTaskQuery(), matchGroups(), notFoundText() (+35 more)

### Community 52 - "HardenedApiFactory"
Cohesion: 0.14
Nodes (9): AccountsTests, AuthEnvironmentVariableStyleTests, Factory, AllowedHostsTests, Factory, Factory, HardenedApiFactory, Logs (+1 more)

### Community 53 - "ApiKeyAuthenticationHandler"
Cohesion: 0.14
Nodes (4): ApiKeyAuthenticationHandler, ApiKeyStore, Count, Enabled

### Community 54 - "geometry.ts"
Cohesion: 0.11
Nodes (30): Task 1: Geometry, Task 2: Regions (where a card may go), area(), carve(), cellsIn(), contains(), hasArea(), inflate() (+22 more)

### Community 55 - "GroupMap.svelte"
Cohesion: 0.04
Nodes (69): onkeydown(), expired, {
    message,
    lasting = false,
    onundo,
    shortcut,
  }, DRAG_THRESHOLD, dragNote(), DropPreview, dropText(), echoNotes() (+61 more)

### Community 57 - "status-changes.svelte.ts"
Cohesion: 0.05
Nodes (77): Task 2: API layer, Global Constraints, Review Focus, Task 1: Counting, Task 2: "2 of 5" on cards, Task 3: Loading and writing, Task 4: The popover, Task 5: Records (+69 more)

### Community 58 - "ReminderRuleTests"
Cohesion: 0.13
Nodes (9): ReminderDto, MinutesBefore, Of, ReminderMappings, Reminder, ReminderAnchor, Due, Scheduled (+1 more)

### Community 59 - "TaskNote"
Cohesion: 0.10
Nodes (13): TaskNote, Body, CreatedAt, Id, Kind, TaskId, INoteRepository, NotePage (+5 more)

### Community 61 - "Setup"
Cohesion: 0.13
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "JsonSerializerOptions"
Cohesion: 0.18
Nodes (3): CalendarFeedResponse, CalendarTokenResponse, CalendarApiTests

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
Cohesion: 0.11
Nodes (31): Task 3: Group layout, Block, cardBlock(), chainsOf(), join(), order(), root(), cleanWeight() (+23 more)

### Community 67 - "Web app structure and first screens"
Cohesion: 0.11
Nodes (17): Anti-goals, API changes that may come later (not in this round, ask the owner first), Approaches, Decided by the owner, Folder structure, Folders, routing and state (my calls, not discussed with the owner), Goals, Group map behaviour (+9 more)

### Community 68 - "CompletionListResponse"
Cohesion: 0.38
Nodes (3): CompletionListResponse, CompletionMappings, CompletionResponse

### Community 69 - "http"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 71 - "TaskService"
Cohesion: 0.21
Nodes (4): RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs, TaskService

### Community 72 - "TaskResponse"
Cohesion: 0.12
Nodes (4): TaskResponse, CorsDefaultTests, RemindersApiTests, SubtaskCountApiTests

### Community 73 - "TaskInput"
Cohesion: 0.06
Nodes (30): BulkCompleteRequest, Ids, Note, SetTaskBlockedByRequest, BlockedBy, TaskInput, Assignee, BlockedBy (+22 more)

### Community 74 - "FakeGroupRepository"
Cohesion: 0.12
Nodes (6): IGroupRepository, FakeGroupRepository, All, MilestoneCounts, Saves, TaskCounts

### Community 76 - "ValidationErrors"
Cohesion: 0.05
Nodes (32): TaskCompletion, CompletedAt, DueDate, Id, Note, ScheduledDate, Skipped, TaskId (+24 more)

### Community 77 - "TasksController.GetAll"
Cohesion: 0.17
Nodes (11): SortOrder, Asc, Desc, TaskSort, CreatedAt, DueDate, Priority, Rank (+3 more)

### Community 78 - "WebAppHostingTests"
Cohesion: 0.11
Nodes (4): WebAppHostingTests, Accounts, Keyed, Open

### Community 79 - "CancellationToken"
Cohesion: 0.03
Nodes (35): TagsController, IMilestoneRepository, CompletionPage, ITaskRepository, MilestoneName, ParentLink, TagCount, TaskDependencyView (+27 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 85 - "place-tasks.test.ts"
Cohesion: 0.15
Nodes (12): Task 4: Placing cards, LayoutGroup, OverlapHint, Overflow, box(), byId(), expectSound(), expectStable() (+4 more)

### Community 88 - "GroupRepository"
Cohesion: 0.19
Nodes (5): GroupLink, GroupRepository, GroupMilestones, GroupWithCount, Milestones

### Community 89 - "UpdateTaskRequest"
Cohesion: 0.14
Nodes (6): UpdateTaskRequest, Status, HistoryModel, CompletedAt, CreatedAt, UpdatedAt

### Community 90 - "Rect"
Cohesion: 0.08
Nodes (31): Task 2: Tall cards on the map, aboveLabelWidth(), drawOrder(), depth(), labelArea(), milestoneText(), overlapAreas(), Parents (+23 more)

### Community 91 - "Web: open, edit and move tasks"
Cohesion: 0.15
Nodes (12): Anti-goals, Approaches, Behaviour, Cards that show their content, Decided by the owner (2026-12-03), Goals, Intent and why, My calls (not discussed with the owner) (+4 more)

### Community 92 - "compilerOptions"
Cohesion: 0.14
Nodes (13): @tsconfig/svelte/tsconfig.json, compilerOptions, allowArbitraryExtensions, allowJs, checkJs, module, moduleDetection, noEmit (+5 more)

### Community 99 - "Task"
Cohesion: 0.05
Nodes (76): Review Focus, Task 10: Selecting and dragging in the view, Task 11: Removing, keyboard, search, cached layout, Task 12: Final check and notes, Task 5: Viewport maths, Task 9: Selecting and adding to groups (rules and state), createApi(), UnauthorizedError (+68 more)

### Community 100 - "NoteWorkflow.AddAsync"
Cohesion: 0.29
Nodes (5): NoteRequest, Body, Kind, NoteWorkflow, NoteWorkflowTests

### Community 101 - "data.svelte.ts"
Cohesion: 0.07
Nodes (58): Task 10: Add popovers and Filter popover, Task 5: Form drafts and validation (pure), vitest, api, ChangedElsewhereError, throwOnAuthAndConflict, createGroup(), listGroups() (+50 more)

### Community 102 - "schema.d.ts"
Cohesion: 0.25
Nodes (7): RFC-7396, Task 1: Branch, folder skeleton, move Login, components, $defs, operations, paths, webhooks

### Community 104 - "ApiKeyAuthentication.cs"
Cohesion: 0.08
Nodes (10): TaskTracker.Api.Hardening, ApiKeyDefaults, HardeningExtensions, RateLimitHardening, HttpCurrentUser, Id, ICurrentUser, Id (+2 more)

### Community 107 - "Group"
Cohesion: 0.11
Nodes (10): Group, Archived, Color, Description, Id, Links, Name, OwnerId (+2 more)

### Community 111 - "pointer.svelte.test.ts"
Cohesion: 0.13
Nodes (12): at(), captured, card(), carry(), clickSwallowed(), element(), empty, Fake (+4 more)

### Community 112 - "StatusType"
Cohesion: 0.13
Nodes (10): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+2 more)

### Community 114 - "App.svelte"
Cohesion: 0.06
Nodes (34): Task 3: View and filter logic (pure), Task 8: App shell, svelte, load(), onsignedin(), groups, task, parseView() (+26 more)

### Community 118 - "Folder guide"
Cohesion: 0.40
Nodes (4): Folder guide, Opening, editing and moving tasks, TaskTracker.Web, The Group map

### Community 120 - "ApiKeyExtensions.AddApiKeyAuth"
Cohesion: 0.10
Nodes (6): AccountDefaults, AccountsExtensions, ApiKeyAuthorizationHandler, ApiKeyExtensions, ApiKeyRequirement, ConfigList

### Community 121 - "Camera"
Cohesion: 0.20
Nodes (3): Camera, step(), wheel()

### Community 122 - "TimeProvider"
Cohesion: 0.09
Nodes (15): TimeZoneHardening, ZonedTimeProvider, LocalTimeZone, TimestampFrequency, TestClock, LocalTimeZone, Now, FixedClock (+7 more)

### Community 124 - "NoteKind"
Cohesion: 0.40
Nodes (4): NoteKind, Decision, Feedback, Log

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
Cohesion: 0.50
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

### Community 135 - "ProblemKind"
Cohesion: 0.40
Nodes (5): ProblemKind, Conflict, NotFound, PreconditionFailed, Validation

## Knowledge Gaps
- **350 isolated node(s):** `Now`, `RFC-7396`, `Archived`, `Color`, `Description` (+345 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1049 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **60 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StatusType` connect `StatusType` to `EndpointSummary`, `TaskWorkflow.MoveInListAsync`, `TaskWorkflowTests`, `StatusMovesWorkflowTests`, `ValidationErrors`, `TaskWorkflow.CopyAsync`, `MilestoneWorkflow.ReachAsync`, `BulkCompleteApiTests`, `CancellationToken`, `Theory`, `ServiceResult`, `WaitingAndReviewApiTests`, `TaskDtoTests`, `UpdateTaskRequest`, `CreateDoneApiTests`, `Fact`, `status-changes.svelte.ts`?**
  _High betweenness centrality (0.205) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Now`, `RFC-7396`, `Archived` to the rest of the system?**
  _350 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Dashboard.svelte` be split into smaller, more focused modules?**
  _Cohesion score 0.04119850187265917 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `status-changes.svelte.ts` to `Dashboard.svelte`, `Task`, `StatusType`?**
  _High betweenness centrality (0.202) - this node is a cross-community bridge._
- **Should `EndpointSummary` be split into smaller, more focused modules?**
  _Cohesion score 0.08815484956869346 - nodes in this community are weakly interconnected._
- **Why does `Task 5: Form drafts and validation (pure)` connect `data.svelte.ts` to `Dashboard.svelte`, `GroupRequest`, `MilestoneWorkflow.UpdateAsync`?**
  _High betweenness centrality (0.186) - this node is a cross-community bridge._