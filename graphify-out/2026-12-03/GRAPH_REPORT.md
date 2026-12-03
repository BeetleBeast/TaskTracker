# Graph Report - TaskTracker  (2026-12-03)

## Corpus Check
- 305 files · ~254,989 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 4034 nodes · 15294 edges · 119 communities (81 shown, 38 thin omitted)
- Extraction: 92% EXTRACTED · 8% INFERRED · 0% AMBIGUOUS · INFERRED: 1272 edges (avg confidence: 0.85)
- Token cost: 109,739 input · 0 output

## Graph Freshness
- Built from commit: `9381b567`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- TaskSort
- ActionResult
- Dashboard.svelte
- TaskWorkflow
- Milestone API Tests
- Task Workflow & Groups
- Milestone Mappings
- Task Copy Tests
- Fact
- TaskDbContext
- Dependency Tests
- Rank & Ordering Tests
- Group
- WaitingAndReviewApiTests
- ImportNames
- Bulk Complete API Tests
- Task Patch Tests
- ImportTaskRequest
- TaskMilestoneWorkflowTests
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
- pointer.svelte.ts
- LinksRuleTests
- AccountSignInTests
- StatusMovesWorkflowTests
- Test Infrastructure Imports
- TaskService
- GroupRequest
- Auth-On Tests
- Progress & Assignee Rules
- HardeningExtensions.UseApiHardening
- Milestone
- TaskCard.svelte
- NoteWorkflow.AddAsync
- HardenedApiFactory
- Authentication Handlers
- TimeProvider
- GroupMap.svelte
- Task
- Status Types
- CreateDoneApiTests
- JsonSerializerOptions
- Import Input Formatter
- ApiKeyExtensions.AddApiKeyAuth
- map.test.ts
- TaskPatchRequest
- NuGet Packages
- FakeTaskRepository.Seed
- Web app structure and first screens
- Rate Limiting & Health
- Launch Settings
- LinksApiTests
- UpdateTaskRequest
- ApiKeyExtensions.AddApiKeyAuth
- TaskInput
- FakeGroupRepository
- HttpClient
- ImportNode
- Error Handling
- HistoryModel
- IReadOnlyCollection
- compilerOptions
- ApiKeyAuthentication.cs
- ReminderRuleTests
- Copilot Instructions
- License
- TaskPersistenceTests
- IEnumerable
- TaskMappings
- HardenedApiFactory.ConfigureWebHost
- microsoft_aspnetcore_mvc
- geometry.ts
- ControllerBase
- compilerOptions
- HardenedApiFactory.InitializeAsync
- WaitingAndReviewApiTests.The_status_filter_finds_Waiting_and_InReview_tasks
- BatchOrder.Sort
- HealthExtensions
- CreateTaskRequest
- IClassFixture
- vitest
- MilestoneWorkflow.DeleteAsync
- types.ts
- schema.d.ts
- GroupTaskCount
- WebAppHostingTests.cs
- NoteResponse
- ApiFixture
- ETags.Version
- CLAUDE.md
- Login.svelte
- MilestoneRequest
- WaitRequest
- SetTaskBlockedByRequest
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
- `Task 10: Add popovers and Filter popover` --references--> `groupColor()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/lib/colors.ts
- `Task 8: Map view (rendering, pan, zoom, key, minimap)` --references--> `groupColor()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-group-map.md → TaskTracker.Web/src/lib/colors.ts
- `Task 8: Map view (rendering, pan, zoom, key, minimap)` --references--> `groupTokens()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-group-map.md → TaskTracker.Web/src/lib/colors.ts
- `Task 10: Add popovers and Filter popover` --references--> `colorDistance()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/lib/colors.ts
- `Task 7: Map state (layout, tasks, stats)` --references--> `localDate()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-group-map.md → TaskTracker.Web/src/lib/dashboard.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (119 total, 38 thin omitted)

### Community 0 - "TaskSort"
Cohesion: 0.18
Nodes (8): TaskSort, CreatedAt, DueDate, Priority, Rank, ScheduledDate, Title, UpdatedAt

### Community 1 - "ActionResult"
Cohesion: 0.11
Nodes (8): ApiControllerBase, GroupsController, MilestonesController, TasksController, Now, BulkTasksResponse, CompletionRequest, Note

### Community 2 - "Dashboard.svelte"
Cohesion: 0.04
Nodes (72): Global Constraints, Review Focus, Task 11: Dashboard view, Task 12: Board view, Task 13: Final check and graph, Task 6: Dashboard and Board logic (pure), Task 7: Shared state, Web app shell, popovers, Dashboard and Board: Implementation Plan (+64 more)

### Community 3 - "TaskWorkflow"
Cohesion: 0.07
Nodes (17): ServiceProblem, Detail, Errors, Kind, Title, ServiceResult, ServiceResult, Problem (+9 more)

### Community 5 - "Task Workflow & Groups"
Cohesion: 0.15
Nodes (3): SetTaskGroupsRequest, GroupIds, TaskWorkflowTests

### Community 7 - "Task Copy Tests"
Cohesion: 0.10
Nodes (6): CompletionListResponse, CompletionMappings, CompletionResponse, CopyTaskResponse, ImportResponse, CopyApiTests

### Community 8 - "Fact"
Cohesion: 0.07
Nodes (3): AuthOffTests, NotesApiTests, WebAppHostingTests

### Community 9 - "TaskDbContext"
Cohesion: 0.11
Nodes (12): TaskDbContext, Dependencies, Groups, Milestones, TaskGroups, Tasks, TaskDependency, BlockedById (+4 more)

### Community 11 - "Rank & Ordering Tests"
Cohesion: 0.15
Nodes (3): TaskListResponse, TaskResponse, RankApiTests

### Community 12 - "Group"
Cohesion: 0.10
Nodes (10): Group, Archived, Color, Description, Id, Links, Name, OwnerId (+2 more)

### Community 14 - "ImportNames"
Cohesion: 0.12
Nodes (7): GroupName, MilestoneName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 15 - "Bulk Complete API Tests"
Cohesion: 0.10
Nodes (4): CommandCounter, Count, BulkCompleteApiTests, SaveGate

### Community 17 - "ImportTaskRequest"
Cohesion: 0.06
Nodes (38): ImportNoteRequest, Body, CreatedAt, Kind, ImportRequest, CreateMissing, Tasks, ImportTaskRequest (+30 more)

### Community 18 - "TaskMilestoneWorkflowTests"
Cohesion: 0.36
Nodes (3): SetTaskMilestoneRequest, MilestoneId, TaskMilestoneWorkflowTests

### Community 19 - "DTO Namespace Imports"
Cohesion: 0.08
Nodes (3): TaskTracker.Api.Dtos, ReachMilestoneRequest, MoveOpenTasksTo

### Community 20 - "FakeMilestoneRepository"
Cohesion: 0.10
Nodes (8): IMilestoneRepository, MilestoneRepository, FakeMilestoneRepository, All, GroupIds, Notes, Saves, Tasks

### Community 21 - "TaskDtoTests"
Cohesion: 0.10
Nodes (5): CreateTaskRequest, CompletedAt, CreatedAt, Status, TaskDtoTests

### Community 22 - "README Concepts"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.07
Nodes (34): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+26 more)

### Community 26 - "map.svelte.ts"
Cohesion: 0.03
Nodes (99): Task 6: Hints and loading rules (pure), Block, cardBlock(), chainsOf(), join(), order(), root(), cleanWeight() (+91 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.09
Nodes (6): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Infrastructure, TaskTracker.Api.Service, TaskTracker.Api.Repositories

### Community 29 - "Task Service Recurrence Tests"
Cohesion: 0.09
Nodes (6): RecurrenceLimitTests, FixedClock, LocalTimeZone, TaskServiceTests, FixedClock, LocalTimeZone

### Community 32 - "TaskItem Entity"
Cohesion: 0.04
Nodes (43): Completions, TaskCompletion, CompletedAt, DueDate, Id, Note, ScheduledDate, Skipped (+35 more)

### Community 33 - "Task Copy Request"
Cohesion: 0.14
Nodes (9): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, Ranks (+1 more)

### Community 34 - "Move Position DTOs"
Cohesion: 0.13
Nodes (13): MovePosition, First, Last, MoveTaskRequest, After, Before, Position, ProblemKind (+5 more)

### Community 35 - "HashSet"
Cohesion: 0.11
Nodes (7): HistoryRequest, CompletedAt, CreatedAt, NoteListResponse, GroupMembership, GroupTree, GroupTaskCounts

### Community 36 - "Group Response & Concurrency Tests"
Cohesion: 0.12
Nodes (4): DbErrors, GroupResponse, ConcurrencyApiTests, ListLogger

### Community 37 - "colors.ts"
Cohesion: 0.08
Nodes (34): Task 4: Colours and marks (pure), Task 9: Shared components, Global Constraints, Web Group map: Implementation Plan, colors, { groups, size = 16 }, names, chromaOf() (+26 more)

### Community 38 - "viewport.ts"
Cohesion: 0.07
Nodes (45): Task 8: Map view (rendering, pan, zoom, key, minimap), distance(), FIT_PADDING, FLIGHT_MS, flightAt(), focusRect(), gesture(), keyViewport() (+37 more)

### Community 39 - "pointer.svelte.ts"
Cohesion: 0.07
Nodes (28): Task 10: Selecting and dragging in the view, groupParents(), clearSelection(), select(), selected, selectMany(), selectOnClick(), toggle() (+20 more)

### Community 40 - "LinksRuleTests"
Cohesion: 0.15
Nodes (9): LinkDto, Label, ThumbnailUrl, Url, LinkMappings, SetTaskLinksRequest, Links, Link (+1 more)

### Community 43 - "Test Infrastructure Imports"
Cohesion: 0.12
Nodes (3): TaskTracker.Tests, TaskTracker.Api.Data, SaveGuard

### Community 44 - "TaskService"
Cohesion: 0.21
Nodes (4): RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs, TaskService

### Community 45 - "GroupRequest"
Cohesion: 0.17
Nodes (8): GroupMappings, GroupRequest, Archived, Color, Description, Links, Name, ParentId

### Community 46 - "Auth-On Tests"
Cohesion: 0.15
Nodes (3): AuthOnTests, CorsAllowListTests, ETagTests

### Community 47 - "Progress & Assignee Rules"
Cohesion: 0.17
Nodes (3): SetTaskAssigneeRequest, Assignee, ProgressAndAssigneeRuleTests

### Community 48 - "HardeningExtensions.UseApiHardening"
Cohesion: 0.24
Nodes (3): TaskTracker.Api.Hosting, CorsHardening, WebAppHosting

### Community 49 - "Milestone"
Cohesion: 0.08
Nodes (11): Milestone, Description, GroupId, Id, Kind, Name, OwnerId, ReachedAt (+3 more)

### Community 50 - "TaskCard.svelte"
Cohesion: 0.08
Nodes (24): chipTitle, dimmed, due, interactive, onkeydown(), overdue, removable, {
    task,
    groups,
    size = 'compact',
    selected = false,
    onselect,
    onopen,
    onremovegroup,
  } (+16 more)

### Community 51 - "NoteWorkflow.AddAsync"
Cohesion: 0.07
Nodes (20): NotesController, Notes, NoteRequest, Body, Kind, TaskNote, Body, CreatedAt (+12 more)

### Community 52 - "HardenedApiFactory"
Cohesion: 0.08
Nodes (16): AuthEnvironmentVariableStyleTests, Factory, Factory, AllowedHostsTests, Factory, Factory, HardenedApiFactory, Logs (+8 more)

### Community 53 - "Authentication Handlers"
Cohesion: 0.11
Nodes (5): ApiKeyAuthenticationHandler, ApiKeyExtensions, ApiKeyStore, Count, Enabled

### Community 54 - "TimeProvider"
Cohesion: 0.09
Nodes (12): TimeZoneHardening, ZonedTimeProvider, LocalTimeZone, TimestampFrequency, TestClock, LocalTimeZone, Now, FixedClock (+4 more)

### Community 55 - "GroupMap.svelte"
Cohesion: 0.06
Nodes (40): isTextEntry(), mapShortcut(), selectionBounds(), free, groupsOf(), glide(), places, addSelectionToGroup() (+32 more)

### Community 58 - "Status Types"
Cohesion: 0.18
Nodes (10): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+2 more)

### Community 61 - "Import Input Formatter"
Cohesion: 0.13
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "ApiKeyExtensions.AddApiKeyAuth"
Cohesion: 0.15
Nodes (4): AccountEndpoints, AccountDefaults, ApiKeyAuthorizationHandler, ApiKeyRequirement

### Community 63 - "map.test.ts"
Cohesion: 0.13
Nodes (19): gate(), group(), groupOf(), instantApi(), isSample(), json(), laidOut(), loaded() (+11 more)

### Community 64 - "TaskPatchRequest"
Cohesion: 0.08
Nodes (23): TaskPatchRequest, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, LinkedTaskId (+15 more)

### Community 65 - "NuGet Packages"
Cohesion: 0.12
Nodes (17): coverlet.collector (6.0.2), Ical.Net (5.2.4), Microsoft.AspNetCore.Identity.EntityFrameworkCore (9.0.23), Microsoft.AspNetCore.Mvc.Testing (9.0.23), Microsoft.AspNetCore.OpenApi (9.0.22), Microsoft.EntityFrameworkCore.SqlServer (9.0.23), Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore (9.0.23), Microsoft.NET.Test.Sdk (17.12.0) (+9 more)

### Community 67 - "Web app structure and first screens"
Cohesion: 0.11
Nodes (17): Anti-goals, API changes that may come later (not in this round, ask the owner first), Approaches, Decided by the owner, Folder structure, Folders, routing and state (my calls, not discussed with the owner), Goals, Group map behaviour (+9 more)

### Community 68 - "Rate Limiting & Health"
Cohesion: 0.29
Nodes (7): RateLimitOptions, Enabled, Mode, PermitLimit, QueueLimit, SegmentsPerWindow, WindowSeconds

### Community 69 - "Launch Settings"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 71 - "UpdateTaskRequest"
Cohesion: 0.19
Nodes (4): TaskPatchMappings, UpdateTaskRequest, Status, TaskPatchDtoTests

### Community 72 - "ApiKeyExtensions.AddApiKeyAuth"
Cohesion: 0.20
Nodes (3): AccountsExtensions, ConfigList, HardeningExtensions

### Community 73 - "TaskInput"
Cohesion: 0.08
Nodes (25): BulkCompleteRequest, Ids, Note, TaskInput, Assignee, BlockedBy, Description, DueDate (+17 more)

### Community 74 - "FakeGroupRepository"
Cohesion: 0.10
Nodes (8): GroupLink, GroupRepository, IGroupRepository, FakeGroupRepository, All, MilestoneCounts, Saves, TaskCounts

### Community 76 - "ImportNode"
Cohesion: 0.12
Nodes (14): ImportNode, Blockers, Children, GroupIds, Index, Key, MilestoneId, Parent (+6 more)

### Community 78 - "HistoryModel"
Cohesion: 0.29
Nodes (4): HistoryModel, CompletedAt, CreatedAt, UpdatedAt

### Community 79 - "IReadOnlyCollection"
Cohesion: 0.03
Nodes (33): SearchScope, Title, TitleAndDescription, SortOrder, Asc, Desc, GroupMilestones, CompletionPage (+25 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 81 - "ApiKeyAuthentication.cs"
Cohesion: 0.07
Nodes (9): TaskTracker.Api.Hardening, ApiKeyDefaults, RateLimitHardening, HttpCurrentUser, Id, ICurrentUser, Id, NoCurrentUser (+1 more)

### Community 82 - "ReminderRuleTests"
Cohesion: 0.22
Nodes (5): Reminder, ReminderAnchor, Due, Scheduled, ReminderRuleTests

### Community 86 - "IEnumerable"
Cohesion: 0.16
Nodes (5): NoPathSeparatorAttribute, ReminderDto, MinutesBefore, Of, ReminderMappings

### Community 90 - "geometry.ts"
Cohesion: 0.03
Nodes (112): Review Focus, Task 12: Final check and notes, Task 1: Geometry, Task 2: Regions (where a card may go), Task 3: Group layout, Task 4: Placing cards, Task 5: Viewport maths, DRAG_THRESHOLD (+104 more)

### Community 91 - "ControllerBase"
Cohesion: 0.32
Nodes (3): ServiceResultExtensions, TagsController, BoomController

### Community 92 - "compilerOptions"
Cohesion: 0.14
Nodes (13): @tsconfig/svelte/tsconfig.json, compilerOptions, allowArbitraryExtensions, allowJs, checkJs, module, moduleDetection, noEmit (+5 more)

### Community 93 - "HardenedApiFactory.InitializeAsync"
Cohesion: 0.22
Nodes (3): AccountTool, AppUser, AccountsTests

### Community 97 - "CreateTaskRequest"
Cohesion: 0.17
Nodes (10): CopyNode, Index, Parent, Path, Place, Request, ShiftFailed, Source (+2 more)

### Community 98 - "IClassFixture"
Cohesion: 0.19
Nodes (6): CorsDefaultTests, FixedWindowRateLimitTests, RateLimitBeforeAuthTests, RateLimitOffTests, SlidingWindowRateLimitTests, RecurrenceLimitApiTests

### Community 99 - "vitest"
Cohesion: 0.04
Nodes (93): Task 2: API layer, Task 11: Removing, keyboard, search, cached layout, Task 7: Map state (layout, tasks, stats), Task 9: Selecting and adding to groups (rules and state), Constraints, vitest, ChangedElsewhereError, createApi() (+85 more)

### Community 101 - "types.ts"
Cohesion: 0.05
Nodes (81): Task 10: Add popovers and Filter popover, Task 5: Form drafts and validation (pure), Task 8: App shell, api, createGroup(), listGroups(), createMilestone(), listMilestones() (+73 more)

### Community 102 - "schema.d.ts"
Cohesion: 0.25
Nodes (7): RFC-7396, Task 1: Branch, folder skeleton, move Login, components, $defs, operations, paths, webhooks

### Community 103 - "GroupTaskCount"
Cohesion: 0.18
Nodes (4): GroupTaskCount, GroupParentLink, GroupWithCount, Milestones

### Community 105 - "NoteResponse"
Cohesion: 0.22
Nodes (6): NoteMappings, NoteResponse, NoteKind, Decision, Feedback, Log

### Community 106 - "ApiFixture"
Cohesion: 0.25
Nodes (5): Program, ApiFixture, Clock, Commands, SaveGate

### Community 109 - "Login.svelte"
Cohesion: 0.29
Nodes (6): busy, email, error, { onsignedin }, password, submit()

### Community 110 - "MilestoneRequest"
Cohesion: 0.11
Nodes (12): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate (+4 more)

### Community 111 - "WaitRequest"
Cohesion: 0.40
Nodes (3): WaitRequest, FollowUpDate, WaitingOn

### Community 114 - "TopBar.svelte"
Cohesion: 0.08
Nodes (23): Task 3: View and filter logic (pure), svelte, groups, task, parseView(), View, viewHash(), VIEWS (+15 more)

### Community 118 - "README.md"
Cohesion: 0.50
Nodes (3): Folder guide, TaskTracker.Web, The Group map

## Knowledge Gaps
- **330 isolated node(s):** `Title`, `TitleAndDescription`, `Asc`, `Desc`, `CreatedAt` (+325 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 906 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **38 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StatusType` connect `Status Types` to `ActionResult`, `TaskWorkflow`, `Task Workflow & Groups`, `Milestone Mappings`, `Rank & Ordering Tests`, `WaitingAndReviewApiTests`, `Bulk Complete API Tests`, `ImportTaskRequest`, `DTO Namespace Imports`, `TaskDtoTests`, `Task Service Recurrence Tests`, `TaskItem Entity`, `Task Copy Request`, `Move Position DTOs`, `HashSet`, `StatusMovesWorkflowTests`, `CreateDoneApiTests`, `TaskPatchRequest`, `UpdateTaskRequest`, `IReadOnlyCollection`, `IEnumerable`, `vitest`, `TheoryData`?**
  _High betweenness centrality (0.257) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Title`, `TitleAndDescription`, `Asc` to the rest of the system?**
  _330 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `ActionResult` be split into smaller, more focused modules?**
  _Cohesion score 0.10843373493975904 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `vitest` to `Dashboard.svelte`, `Status Types`?**
  _High betweenness centrality (0.253) - this node is a cross-community bridge._
- **Should `Dashboard.svelte` be split into smaller, more focused modules?**
  _Cohesion score 0.04163554891710231 - nodes in this community are weakly interconnected._
- **Why does `Task 5: Form drafts and validation (pure)` connect `types.ts` to `Dashboard.svelte`, `GroupRequest`, `MilestoneRequest`?**
  _High betweenness centrality (0.142) - this node is a cross-community bridge._