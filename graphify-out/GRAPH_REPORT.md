# Graph Report - TaskTracker  (2026-12-03)

## Corpus Check
- 307 files · ~260,200 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 4068 nodes · 15415 edges · 116 communities (74 shown, 42 thin omitted)
- Extraction: 92% EXTRACTED · 8% INFERRED · 0% AMBIGUOUS · INFERRED: 1275 edges (avg confidence: 0.85)
- Token cost: 109,739 input · 0 output

## Graph Freshness
- Built from commit: `604f6684`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- TasksController.GetAll
- ActionResult
- Dashboard.svelte
- TaskWorkflow
- Milestone API Tests
- Task Workflow & Groups
- Milestone Mappings
- Task Copy Tests
- NotesApiTests
- TaskDbContext
- Dependency Tests
- Rank & Ordering Tests
- Group
- WaitingAndReviewApiTests
- ImportNames
- Bulk Complete API Tests
- Task Patch Tests
- ImportTaskRequest
- UpdateTaskRequest
- DTO Namespace Imports
- FakeMilestoneRepository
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
- TaskItem Entity
- Task Copy Request
- Move Position DTOs
- HashSet
- Group Response & Concurrency Tests
- colors.ts
- viewport.ts
- pointer.svelte.test.ts
- LinksRuleTests
- AccountSignInTests
- StatusMovesWorkflowTests
- Test Infrastructure Imports
- TaskService
- GroupRequest
- IClassFixture
- Progress & Assignee Rules
- TaskNote
- Milestone
- card.test.ts
- FakeNoteRepository
- HardenedApiFactory
- ApiKeyAuthenticationHandler
- TimeProvider
- GroupMap.svelte
- Task
- TaskService.cs
- TaskMappings.ToResponse
- CreateDoneApiTests
- JsonSerializerOptions
- Import Input Formatter
- RecurrenceLimitTests
- map.test.ts
- TaskPatchRequest
- NuGet Packages
- FakeTaskRepository.Seed
- Web app structure and first screens
- TaskWorkflow.ImportAsync
- Launch Settings
- LinksApiTests
- UpdateTaskRequest
- Theory
- TaskInput
- FakeGroupRepository
- HttpClient
- StatusType
- HistoryModel
- IReadOnlyCollection
- compilerOptions
- ApiKeyAuthentication.cs
- ReminderRuleTests
- Copilot Instructions
- License
- TaskPersistenceTests
- TaskMappings
- ApiFixture
- LinkDto
- geometry.ts
- MilestoneStatus
- compilerOptions
- CompletionResponse.cs
- TagResponse
- BatchOrder.Sort
- HealthExtensions
- CreateTaskRequest
- DateTime
- group-changes.svelte.ts
- MilestoneWorkflow
- types.ts
- schema.d.ts
- NoPathSeparatorAttribute
- RepeatFrom
- NoteWorkflow.AddAsync
- ETags.Version
- CLAUDE.md
- Login.svelte
- MilestoneRequest
- TopBar.svelte
- tsconfig.json
- README.md

## God Nodes (most connected - your core abstractions)
1. `TaskItem` - 182 edges
2. `TaskResponse` - 154 edges
3. `TasksApiTests` - 140 edges
4. `TaskWorkflow` - 101 edges
5. `TaskTracker.Api.Model` - 101 edges
6. `FakeTaskRepository` - 82 edges
7. `TaskTracker.Api.Dtos` - 81 edges
8. `MilestonesApiTests` - 72 edges
9. `StatusType` - 69 edges
10. `CopyApiTests` - 67 edges

## Surprising Connections (you probably didn't know these)
- `Task 9: Selecting and adding to groups (rules and state)` --references--> `UnauthorizedError`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-group-map.md → TaskTracker.Web/src/api/client.ts
- `Task 9: Selecting and adding to groups (rules and state)` --references--> `ChangedElsewhereError`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-group-map.md → TaskTracker.Web/src/api/client.ts
- `Task 7: Map state (layout, tasks, stats)` --references--> `createApi()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-group-map.md → TaskTracker.Web/src/api/client.ts
- `Task 10: Add popovers and Filter popover` --references--> `groupColor()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/lib/colors.ts
- `Task 8: Map view (rendering, pan, zoom, key, minimap)` --references--> `groupColor()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-group-map.md → TaskTracker.Web/src/lib/colors.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (116 total, 42 thin omitted)

### Community 0 - "TasksController.GetAll"
Cohesion: 0.10
Nodes (16): SearchScope, Title, TitleAndDescription, SortOrder, Asc, Desc, TaskSort, CreatedAt (+8 more)

### Community 1 - "ActionResult"
Cohesion: 0.08
Nodes (14): ApiControllerBase, GroupsController, MilestonesController, NotesController, ServiceResultExtensions, TagsController, TasksController, Now (+6 more)

### Community 2 - "Dashboard.svelte"
Cohesion: 0.03
Nodes (101): Global Constraints, Review Focus, Task 11: Dashboard view, Task 12: Board view, Task 13: Final check and graph, Task 1: Branch, folder skeleton, move Login, Task 6: Dashboard and Board logic (pure), Web app shell, popovers, Dashboard and Board: Implementation Plan (+93 more)

### Community 3 - "TaskWorkflow"
Cohesion: 0.08
Nodes (21): CompletionListResponse, ImportResponse, SetTaskBlockedByRequest, BlockedBy, GroupWorkflow, ServiceProblem, Detail, Errors (+13 more)

### Community 5 - "Task Workflow & Groups"
Cohesion: 0.15
Nodes (3): SetTaskGroupsRequest, GroupIds, TaskWorkflowTests

### Community 9 - "TaskDbContext"
Cohesion: 0.06
Nodes (23): TaskDbContext, Completions, Dependencies, Groups, Milestones, TaskGroups, Tasks, AccountTool (+15 more)

### Community 11 - "Rank & Ordering Tests"
Cohesion: 0.15
Nodes (3): TaskListResponse, TaskResponse, RankApiTests

### Community 12 - "Group"
Cohesion: 0.10
Nodes (11): GroupMappings, Group, Archived, Color, Description, Id, Links, Name (+3 more)

### Community 14 - "ImportNames"
Cohesion: 0.13
Nodes (6): GroupName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 15 - "Bulk Complete API Tests"
Cohesion: 0.10
Nodes (4): CommandCounter, Count, BulkCompleteApiTests, SaveGate

### Community 17 - "ImportTaskRequest"
Cohesion: 0.08
Nodes (26): ImportTaskRequest, Assignee, BlockedBy, CompletedAt, CreatedAt, Description, DueDate, FollowUpDate (+18 more)

### Community 18 - "UpdateTaskRequest"
Cohesion: 0.15
Nodes (8): SetTaskMilestoneRequest, MilestoneId, UpdateTaskRequest, Status, WaitRequest, FollowUpDate, WaitingOn, TaskMilestoneWorkflowTests

### Community 19 - "DTO Namespace Imports"
Cohesion: 0.08
Nodes (4): TaskTracker.Api.Dtos, TaskTracker.Api.Controllers, ReachMilestoneRequest, MoveOpenTasksTo

### Community 20 - "FakeMilestoneRepository"
Cohesion: 0.10
Nodes (8): IMilestoneRepository, MilestoneRepository, FakeMilestoneRepository, All, GroupIds, Notes, Saves, Tasks

### Community 21 - "TaskDtoTests"
Cohesion: 0.11
Nodes (5): CreateTaskRequest, CompletedAt, CreatedAt, Status, TaskDtoTests

### Community 22 - "README Concepts"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.07
Nodes (34): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+26 more)

### Community 26 - "map.svelte.ts"
Cohesion: 0.04
Nodes (95): Task 8: Map view (rendering, pan, zoom, key, minimap), browserStorage(), coversExactly(), isRect(), loadLayout(), saveLayout(), structureKey(), broken (+87 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.10
Nodes (7): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Infrastructure, TaskTracker.Api.Service, TaskTracker.Api.Repositories, GroupTaskCounts

### Community 32 - "TaskItem Entity"
Cohesion: 0.05
Nodes (32): TaskItem, Assignee, CompletionCount, Dependencies, Description, DueDate, FollowUpDate, History (+24 more)

### Community 33 - "Task Copy Request"
Cohesion: 0.19
Nodes (8): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, CopyWorkflowTests

### Community 34 - "Move Position DTOs"
Cohesion: 0.11
Nodes (13): MovePosition, First, Last, MoveTaskRequest, After, Before, Position, ProblemKind (+5 more)

### Community 35 - "HashSet"
Cohesion: 0.10
Nodes (9): HistoryRequest, CompletedAt, CreatedAt, GroupLink, GroupMembership, GroupTree, GroupTaskCount, GroupWithCount (+1 more)

### Community 36 - "Group Response & Concurrency Tests"
Cohesion: 0.12
Nodes (4): DbErrors, GroupResponse, ConcurrencyApiTests, ListLogger

### Community 37 - "colors.ts"
Cohesion: 0.07
Nodes (43): Task 4: Colours and marks (pure), Task 9: Shared components, Global Constraints, Web Group map: Implementation Plan, Group, colors, { groups, size = 16 }, names (+35 more)

### Community 38 - "viewport.ts"
Cohesion: 0.05
Nodes (56): distance(), FIT_PADDING, FLIGHT_MS, flightAt(), focusRect(), gesture(), keyViewport(), middle() (+48 more)

### Community 39 - "pointer.svelte.test.ts"
Cohesion: 0.07
Nodes (28): add(), blocked, groupsById, matches, notOnMap, onsubmit(), tasks, text (+20 more)

### Community 40 - "LinksRuleTests"
Cohesion: 0.23
Nodes (4): SetTaskLinksRequest, Links, Link, LinksRuleTests

### Community 43 - "Test Infrastructure Imports"
Cohesion: 0.12
Nodes (4): TaskTracker.Tests, TaskTracker.Api.Data, SaveGuard, TestWebRoot

### Community 44 - "TaskService"
Cohesion: 0.21
Nodes (4): RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs, TaskService

### Community 45 - "GroupRequest"
Cohesion: 0.14
Nodes (10): BulkCompleteRequest, Ids, Note, GroupRequest, Archived, Color, Description, Links (+2 more)

### Community 46 - "IClassFixture"
Cohesion: 0.12
Nodes (7): AuthOnTests, CorsAllowListTests, CorsDefaultTests, FixedWindowRateLimitTests, RateLimitBeforeAuthTests, RateLimitOffTests, SlidingWindowRateLimitTests

### Community 47 - "Progress & Assignee Rules"
Cohesion: 0.14
Nodes (3): SetTaskAssigneeRequest, Assignee, ProgressAndAssigneeRuleTests

### Community 48 - "TaskNote"
Cohesion: 0.13
Nodes (8): Notes, NoteMappings, TaskNote, Body, CreatedAt, Id, Kind, TaskId

### Community 49 - "Milestone"
Cohesion: 0.09
Nodes (11): Milestone, Description, GroupId, Id, Kind, Name, OwnerId, ReachedAt (+3 more)

### Community 50 - "card.test.ts"
Cohesion: 0.28
Nodes (7): onkeydown(), cardKeyAction(), isRepeatClick(), both, neither, openOnly, selectOnly

### Community 51 - "FakeNoteRepository"
Cohesion: 0.16
Nodes (7): INoteRepository, NotePage, NoteRepository, FakeNoteRepository, All, Saves, TaskIds

### Community 52 - "HardenedApiFactory"
Cohesion: 0.08
Nodes (17): AccountsTests, AuthEnvironmentVariableStyleTests, Factory, Factory, AllowedHostsTests, Factory, Factory, HardenedApiFactory (+9 more)

### Community 53 - "ApiKeyAuthenticationHandler"
Cohesion: 0.05
Nodes (19): AccountEndpoints, AccountDefaults, ApiKeyAuthenticationHandler, ApiKeyAuthorizationHandler, ApiKeyExtensions, ApiKeyRequirement, ApiKeyStore, Count (+11 more)

### Community 54 - "TimeProvider"
Cohesion: 0.09
Nodes (13): TimeZoneHardening, ZonedTimeProvider, LocalTimeZone, TimestampFrequency, TestClock, LocalTimeZone, Now, FixedClock (+5 more)

### Community 55 - "GroupMap.svelte"
Cohesion: 0.06
Nodes (38): onkeydown(), isTextEntry(), mapShortcut(), selectionBounds(), free, glide(), places, addSelectionToGroup() (+30 more)

### Community 56 - "Task"
Cohesion: 0.06
Nodes (4): AuthOffTests, OperabilityApiTests, ProgressAndAssigneeApiTests, WebAppHostingTests

### Community 58 - "TaskMappings.ToResponse"
Cohesion: 0.17
Nodes (8): ReminderDto, MinutesBefore, Of, ReminderMappings, Reminder, ReminderAnchor, Due, Scheduled

### Community 61 - "Import Input Formatter"
Cohesion: 0.13
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "RecurrenceLimitTests"
Cohesion: 0.22
Nodes (3): RecurrenceLimitTests, FixedClock, LocalTimeZone

### Community 63 - "map.test.ts"
Cohesion: 0.14
Nodes (21): gate(), group(), groupOf(), instantApi(), isCount(), isSample(), json(), laidOut() (+13 more)

### Community 64 - "TaskPatchRequest"
Cohesion: 0.08
Nodes (23): TaskPatchRequest, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, LinkedTaskId (+15 more)

### Community 65 - "NuGet Packages"
Cohesion: 0.12
Nodes (17): coverlet.collector (6.0.2), Ical.Net (5.2.4), Microsoft.AspNetCore.Identity.EntityFrameworkCore (9.0.23), Microsoft.AspNetCore.Mvc.Testing (9.0.23), Microsoft.AspNetCore.OpenApi (9.0.22), Microsoft.EntityFrameworkCore.SqlServer (9.0.23), Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore (9.0.23), Microsoft.NET.Test.Sdk (17.12.0) (+9 more)

### Community 67 - "Web app structure and first screens"
Cohesion: 0.11
Nodes (17): Anti-goals, API changes that may come later (not in this round, ask the owner first), Approaches, Decided by the owner, Folder structure, Folders, routing and state (my calls, not discussed with the owner), Goals, Group map behaviour (+9 more)

### Community 68 - "TaskWorkflow.ImportAsync"
Cohesion: 0.21
Nodes (8): ImportNoteRequest, Body, CreatedAt, Kind, ImportRequest, CreateMissing, Tasks, ImportWorkflowTests

### Community 69 - "Launch Settings"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 73 - "TaskInput"
Cohesion: 0.09
Nodes (22): TaskInput, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, LinkedTaskId (+14 more)

### Community 74 - "FakeGroupRepository"
Cohesion: 0.08
Nodes (10): ICurrentUser, Id, GroupRepository, GroupParentLink, IGroupRepository, FakeGroupRepository, All, MilestoneCounts (+2 more)

### Community 76 - "StatusType"
Cohesion: 0.06
Nodes (27): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+19 more)

### Community 78 - "HistoryModel"
Cohesion: 0.25
Nodes (4): HistoryModel, CompletedAt, CreatedAt, UpdatedAt

### Community 79 - "IReadOnlyCollection"
Cohesion: 0.04
Nodes (26): GroupMilestones, CompletionPage, ITaskRepository, MilestoneName, ParentLink, TagCount, TaskDependencyView, Blocked (+18 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 81 - "ApiKeyAuthentication.cs"
Cohesion: 0.06
Nodes (11): TaskTracker.Api.Hardening, TaskTracker.Api.Formatters, TaskTracker.Api.Hosting, AccountsExtensions, ApiKeyDefaults, ConfigList, WebAppHosting, HttpCurrentUser (+3 more)

### Community 88 - "ApiFixture"
Cohesion: 0.13
Nodes (7): Program, ApiFixture, Clock, Commands, SaveGate, ListLoggerProvider, WebRootFilter

### Community 89 - "LinkDto"
Cohesion: 0.29
Nodes (5): LinkDto, Label, ThumbnailUrl, Url, LinkMappings

### Community 90 - "geometry.ts"
Cohesion: 0.03
Nodes (134): Task 1: Geometry, Task 2: Regions (where a card may go), Task 4: Placing cards, DRAG_THRESHOLD, dragNote(), DropPreview, dropText(), echoNotes() (+126 more)

### Community 91 - "MilestoneStatus"
Cohesion: 0.32
Nodes (4): MilestoneStatus, Active, Planned, Reached

### Community 92 - "compilerOptions"
Cohesion: 0.14
Nodes (13): @tsconfig/svelte/tsconfig.json, compilerOptions, allowArbitraryExtensions, allowJs, checkJs, module, moduleDetection, noEmit (+5 more)

### Community 97 - "CreateTaskRequest"
Cohesion: 0.17
Nodes (10): CopyNode, Index, Parent, Path, Place, Request, ShiftFailed, Source (+2 more)

### Community 98 - "DateTime"
Cohesion: 0.16
Nodes (4): LastOccurrenceException, Step, RecurrenceLimitApiTests, Factory

### Community 99 - "group-changes.svelte.ts"
Cohesion: 0.07
Nodes (56): Review Focus, Task 10: Selecting and dragging in the view, Task 11: Removing, keyboard, search, cached layout, Task 12: Final check and notes, Task 3: Group layout, Task 5: Viewport maths, Task 9: Selecting and adding to groups (rules and state), setTaskGroups() (+48 more)

### Community 101 - "types.ts"
Cohesion: 0.05
Nodes (87): Task 10: Add popovers and Filter popover, Task 2: API layer, Task 5: Form drafts and validation (pure), Task 7: Shared state, Task 8: App shell, Constraints, vitest, api (+79 more)

### Community 102 - "schema.d.ts"
Cohesion: 0.33
Nodes (5): RFC-7396, $defs, operations, paths, webhooks

### Community 104 - "RepeatFrom"
Cohesion: 0.67
Nodes (3): RepeatFrom, Completion, Schedule

### Community 105 - "NoteWorkflow.AddAsync"
Cohesion: 0.20
Nodes (9): NoteRequest, Body, Kind, NoteKind, Decision, Feedback, Log, NoteWorkflow (+1 more)

### Community 109 - "Login.svelte"
Cohesion: 0.29
Nodes (6): busy, email, error, { onsignedin }, password, submit()

### Community 110 - "MilestoneRequest"
Cohesion: 0.18
Nodes (8): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate

### Community 114 - "TopBar.svelte"
Cohesion: 0.05
Nodes (36): Task 3: View and filter logic (pure), svelte, groups, task, parseView(), View, viewHash(), VIEWS (+28 more)

### Community 118 - "README.md"
Cohesion: 0.50
Nodes (3): Folder guide, TaskTracker.Web, The Group map

## Knowledge Gaps
- **330 isolated node(s):** `CreatedAt`, `DueDate`, `Priority`, `Rank`, `ScheduledDate` (+325 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 914 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **42 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StatusType` connect `StatusType` to `TasksController.GetAll`, `ActionResult`, `TaskWorkflow`, `Task Workflow & Groups`, `Milestone Mappings`, `Rank & Ordering Tests`, `WaitingAndReviewApiTests`, `Bulk Complete API Tests`, `ImportTaskRequest`, `UpdateTaskRequest`, `DTO Namespace Imports`, `TaskDtoTests`, `Task Service Recurrence Tests`, `TaskItem Entity`, `Task Copy Request`, `Move Position DTOs`, `HashSet`, `StatusMovesWorkflowTests`, `CreateDoneApiTests`, `TaskPatchRequest`, `Theory`, `IReadOnlyCollection`, `IEnumerable`, `types.ts`, `TheoryData`?**
  _High betweenness centrality (0.256) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `CreatedAt`, `DueDate`, `Priority` to the rest of the system?**
  _330 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `TasksController.GetAll` be split into smaller, more focused modules?**
  _Cohesion score 0.0967741935483871 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `types.ts` to `Dashboard.svelte`, `StatusType`?**
  _High betweenness centrality (0.253) - this node is a cross-community bridge._
- **Should `ActionResult` be split into smaller, more focused modules?**
  _Cohesion score 0.08483676975945018 - nodes in this community are weakly interconnected._
- **Why does `Task 5: Form drafts and validation (pure)` connect `types.ts` to `Dashboard.svelte`, `GroupRequest`, `MilestoneRequest`?**
  _High betweenness centrality (0.154) - this node is a cross-community bridge._