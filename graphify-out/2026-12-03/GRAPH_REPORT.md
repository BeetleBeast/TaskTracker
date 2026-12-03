# Graph Report - TaskTracker  (2026-12-03)

## Corpus Check
- 323 files · ~271,906 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 4214 nodes · 15875 edges · 110 communities (76 shown, 34 thin omitted)
- Extraction: 92% EXTRACTED · 8% INFERRED · 0% AMBIGUOUS · INFERRED: 1296 edges (avg confidence: 0.85)
- Token cost: 109,739 input · 0 output

## Graph Freshness
- Built from commit: `e84f58de`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- AddToGroupPopover.svelte
- ActionResult
- types.ts
- TaskWorkflow
- Milestone API Tests
- Task Workflow & Groups
- Milestone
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
- Rect
- DTO Namespace Imports
- Dashboard.svelte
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
- DateTime
- GroupRequest
- Theory
- Progress & Assignee Rules
- TaskNote
- drag.ts
- data.svelte.ts
- FakeNoteRepository
- HardenedApiFactory
- ApiKeyAuthenticationHandler
- TimeProvider
- GroupMap.svelte
- ProgressAndAssigneeApiTests
- vitest
- TaskMappings.ToResponse
- CreateDoneApiTests
- JsonSerializerOptions
- Import Input Formatter
- RecurrenceLimitTests
- map.test.ts
- TaskPatchRequest
- NuGet Packages
- groups-layout.ts
- Web app structure and first screens
- TaskWorkflow.ImportAsync
- Launch Settings
- LinksApiTests
- CommandCounter.ReaderExecutingAsync
- WebAppHostingTests
- TaskInput
- CancellationToken
- HttpClient
- TaskWorkflow
- ImportNode
- IReadOnlyCollection
- compilerOptions
- ApiKeyAuthentication.cs
- ReminderRuleTests
- Copilot Instructions
- License
- TaskPersistenceTests
- IEnumerable
- TaskMappings
- JsonElement
- LinkDto
- geometry.ts
- Web: open, edit and move tasks
- compilerOptions
- TaskCompletion
- Web: open, edit and move tasks. Implementation Plan
- BatchOrder.Sort
- HealthExtensions
- CreateTaskRequest
- IClassFixture
- group-changes.svelte.ts
- submit.svelte.ts
- schema.d.ts
- NoteResponse
- CLAUDE.md
- StatusType
- App.svelte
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
- `Task 3: View and filter logic (pure)` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/api/tasks.ts
- `Task 6: Dashboard and Board logic (pure)` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/api/tasks.ts
- `Task 11: Removing, keyboard, search, cached layout` --references--> `listTasks()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-group-map.md → TaskTracker.Web/src/api/tasks.ts
- `Task 10: Add popovers and Filter popover` --references--> `createTask()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/api/tasks.ts
- `Task 11: Removing, keyboard, search, cached layout` --references--> `setTaskGroups()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-group-map.md → TaskTracker.Web/src/api/tasks.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (110 total, 34 thin omitted)

### Community 0 - "AddToGroupPopover.svelte"
Cohesion: 0.07
Nodes (27): matchGroups(), notFoundText(), offMapReason(), quoted(), resultHint(), Searched, task, add() (+19 more)

### Community 1 - "ActionResult"
Cohesion: 0.06
Nodes (30): ApiControllerBase, GroupsController, MilestonesController, NotesController, ServiceResultExtensions, TagsController, TasksController, Now (+22 more)

### Community 2 - "types.ts"
Cohesion: 0.03
Nodes (114): Task 6: Hints and loading rules (pure), Review Focus, Task 10: Board drag, Task 11: End to end, notes, review, Task 1: Card content, Task 3: API calls, Task 4: Status moves (pure), Task 5: Form and patch (pure) (+106 more)

### Community 3 - "TaskWorkflow"
Cohesion: 0.07
Nodes (22): SetTaskMilestoneRequest, MilestoneId, MilestoneWorkflow, Now, ProblemKind, Conflict, NotFound, PreconditionFailed (+14 more)

### Community 5 - "Task Workflow & Groups"
Cohesion: 0.11
Nodes (4): SetTaskGroupsRequest, GroupIds, BulkCompleteWorkflowTests, TaskWorkflowTests

### Community 6 - "Milestone"
Cohesion: 0.05
Nodes (25): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate (+17 more)

### Community 7 - "Task Copy Tests"
Cohesion: 0.11
Nodes (3): CopyTaskResponse, ImportResponse, CopyApiTests

### Community 9 - "TaskDbContext"
Cohesion: 0.10
Nodes (13): TaskDbContext, Dependencies, Groups, Milestones, Notes, TaskGroups, Tasks, TaskDependency (+5 more)

### Community 12 - "Group"
Cohesion: 0.10
Nodes (11): GroupMappings, Group, Archived, Color, Description, Id, Links, Name (+3 more)

### Community 14 - "ImportNames"
Cohesion: 0.12
Nodes (7): GroupName, MilestoneName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 17 - "ImportTaskRequest"
Cohesion: 0.07
Nodes (29): ImportTaskRequest, Assignee, BlockedBy, CompletedAt, CreatedAt, Description, DueDate, FollowUpDate (+21 more)

### Community 18 - "Rect"
Cohesion: 0.09
Nodes (26): Review Focus, Task 11: Removing, keyboard, search, cached layout, Task 12: Final check and notes, Task 3: Group layout, Task 4: Placing cards, Task 5: Viewport maths, Task 9: Selecting and adding to groups (rules and state), Rect (+18 more)

### Community 19 - "DTO Namespace Imports"
Cohesion: 0.07
Nodes (5): TaskTracker.Api.Dtos, TaskTracker.Api.Controllers, MovePosition, First, Last

### Community 20 - "Dashboard.svelte"
Cohesion: 0.10
Nodes (34): Global Constraints, Review Focus, Task 11: Dashboard view, Task 12: Board view, Task 13: Final check and graph, Task 6: Dashboard and Board logic (pure), Task 7: Shared state, Web app shell, popovers, Dashboard and Board: Implementation Plan (+26 more)

### Community 21 - "TaskDtoTests"
Cohesion: 0.10
Nodes (5): CreateTaskRequest, CompletedAt, CreatedAt, Status, TaskDtoTests

### Community 22 - "README Concepts"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.07
Nodes (34): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+26 more)

### Community 25 - "Group Request DTO"
Cohesion: 0.12
Nodes (6): GroupTaskCount, GroupMilestones, GroupWithCount, Milestones, GroupWorkflow, GroupWorkflowTests

### Community 26 - "map.svelte.ts"
Cohesion: 0.04
Nodes (95): OPEN_STATUSES, combineQueries(), emptyFilter, Filter, isFilterActive(), SEARCH_DEBOUNCE_MS, searchDebounce(), toTaskQuery() (+87 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.09
Nodes (8): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Infrastructure, TaskTracker.Api.Service, TaskTracker.Api.Repositories, GroupTaskCounts, BatchOrder

### Community 32 - "TaskItem Entity"
Cohesion: 0.05
Nodes (32): TaskItem, Assignee, CompletionCount, Dependencies, Description, DueDate, FollowUpDate, History (+24 more)

### Community 34 - "Move Position DTOs"
Cohesion: 0.16
Nodes (6): MoveTaskRequest, After, Before, Position, Ranks, RankWorkflowTests

### Community 35 - "HashSet"
Cohesion: 0.13
Nodes (6): HistoryRequest, CompletedAt, CreatedAt, GroupLink, GroupMembership, GroupTree

### Community 36 - "Group Response & Concurrency Tests"
Cohesion: 0.12
Nodes (4): DbErrors, GroupResponse, ConcurrencyApiTests, ListLogger

### Community 37 - "colors.ts"
Cohesion: 0.08
Nodes (34): Task 4: Colours and marks (pure), Task 9: Shared components, Global Constraints, Web Group map: Implementation Plan, colors, { groups, size = 16 }, names, chromaOf() (+26 more)

### Community 38 - "viewport.ts"
Cohesion: 0.07
Nodes (47): Task 8: Map view (rendering, pan, zoom, key, minimap), distance(), FIT_PADDING, FLIGHT_MS, flightAt(), focusRect(), gesture(), keyViewport() (+39 more)

### Community 39 - "pointer.svelte.ts"
Cohesion: 0.07
Nodes (28): Task 10: Selecting and dragging in the view, clearOnEscape(), clearSelection(), select(), selected, selectMany(), selectOnClick(), toggle() (+20 more)

### Community 40 - "LinksRuleTests"
Cohesion: 0.23
Nodes (4): SetTaskLinksRequest, Links, Link, LinksRuleTests

### Community 42 - "StatusMovesWorkflowTests"
Cohesion: 0.14
Nodes (4): WaitRequest, FollowUpDate, WaitingOn, StatusMovesWorkflowTests

### Community 43 - "Test Infrastructure Imports"
Cohesion: 0.11
Nodes (4): TaskTracker.Tests, TaskTracker.Api.Data, SaveGuard, TestWebRoot

### Community 44 - "DateTime"
Cohesion: 0.11
Nodes (3): LastOccurrenceException, TaskService, Step

### Community 45 - "GroupRequest"
Cohesion: 0.20
Nodes (7): GroupRequest, Archived, Color, Description, Links, Name, ParentId

### Community 46 - "Theory"
Cohesion: 0.10
Nodes (4): AuthOnTests, Factory, CorsAllowListTests, ETagTests

### Community 47 - "Progress & Assignee Rules"
Cohesion: 0.19
Nodes (3): SetTaskAssigneeRequest, Assignee, ProgressAndAssigneeRuleTests

### Community 48 - "TaskNote"
Cohesion: 0.17
Nodes (6): TaskNote, Body, CreatedAt, Id, Kind, TaskId

### Community 49 - "drag.ts"
Cohesion: 0.09
Nodes (30): DRAG_THRESHOLD, dragNote(), DropPreview, dropText(), echoNotes(), EDGE_SPEED, EDGE_ZONE, edgeVelocity() (+22 more)

### Community 50 - "data.svelte.ts"
Cohesion: 0.04
Nodes (57): Task 8: Cards, svelte, Group, Milestone, chipTitle, completable, dimmed, due (+49 more)

### Community 51 - "FakeNoteRepository"
Cohesion: 0.10
Nodes (12): NoteRequest, Body, Kind, INoteRepository, NotePage, NoteRepository, NoteWorkflow, FakeNoteRepository (+4 more)

### Community 52 - "HardenedApiFactory"
Cohesion: 0.14
Nodes (9): AccountTool, AppUser, AccountsTests, AuthEnvironmentVariableStyleTests, AllowedHostsTests, Factory, HardenedApiFactory, Logs (+1 more)

### Community 53 - "ApiKeyAuthenticationHandler"
Cohesion: 0.04
Nodes (23): TaskTracker.Api.Hosting, AccountDefaults, ApiKeyAuthenticationHandler, ApiKeyAuthorizationHandler, ApiKeyExtensions, ApiKeyRequirement, ApiKeyStore, Count (+15 more)

### Community 54 - "TimeProvider"
Cohesion: 0.05
Nodes (18): TimeZoneHardening, ZonedTimeProvider, LocalTimeZone, TimestampFrequency, ErrorHandlingExtensions, TestClock, LocalTimeZone, Now (+10 more)

### Community 55 - "GroupMap.svelte"
Cohesion: 0.05
Nodes (57): onkeydown(), expired, {
    message,
    lasting = false,
    onundo,
    shortcut,
  }, isTextEntry(), aboveLabelWidth(), drawOrder(), labelArea(), milestoneText() (+49 more)

### Community 57 - "vitest"
Cohesion: 0.10
Nodes (16): Task 2: Tall cards on the map, vitest, cardContent(), cardRows(), isOverdue(), now, groupWeights(), Parents (+8 more)

### Community 58 - "TaskMappings.ToResponse"
Cohesion: 0.17
Nodes (8): ReminderDto, MinutesBefore, Of, ReminderMappings, Reminder, ReminderAnchor, Due, Scheduled

### Community 61 - "Import Input Formatter"
Cohesion: 0.11
Nodes (5): TaskTracker.Api.Formatters, ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 63 - "map.test.ts"
Cohesion: 0.13
Nodes (22): MAX_GROUP_PAGES, gate(), group(), groupOf(), instantApi(), isCount(), isSample(), json() (+14 more)

### Community 64 - "TaskPatchRequest"
Cohesion: 0.05
Nodes (31): TaskPatchMappings, TaskPatchRequest, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds (+23 more)

### Community 65 - "NuGet Packages"
Cohesion: 0.12
Nodes (17): coverlet.collector (6.0.2), Ical.Net (5.2.4), Microsoft.AspNetCore.Identity.EntityFrameworkCore (9.0.23), Microsoft.AspNetCore.Mvc.Testing (9.0.23), Microsoft.AspNetCore.OpenApi (9.0.22), Microsoft.EntityFrameworkCore.SqlServer (9.0.23), Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore (9.0.23), Microsoft.NET.Test.Sdk (17.12.0) (+9 more)

### Community 66 - "groups-layout.ts"
Cohesion: 0.15
Nodes (19): Block, cardBlock(), chainsOf(), join(), order(), root(), cleanWeight(), drawnParents() (+11 more)

### Community 67 - "Web app structure and first screens"
Cohesion: 0.11
Nodes (17): Anti-goals, API changes that may come later (not in this round, ask the owner first), Approaches, Decided by the owner, Folder structure, Folders, routing and state (my calls, not discussed with the owner), Goals, Group map behaviour (+9 more)

### Community 68 - "TaskWorkflow.ImportAsync"
Cohesion: 0.18
Nodes (8): ImportNoteRequest, Body, CreatedAt, Kind, ImportRequest, CreateMissing, Tasks, ImportWorkflowTests

### Community 69 - "Launch Settings"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 71 - "CommandCounter.ReaderExecutingAsync"
Cohesion: 0.12
Nodes (4): AccountEndpoints, CommandCounter, Count, SaveGate

### Community 72 - "WebAppHostingTests"
Cohesion: 0.11
Nodes (4): WebAppHostingTests, Accounts, Keyed, Open

### Community 73 - "TaskInput"
Cohesion: 0.07
Nodes (27): BulkCompleteRequest, Ids, Note, SetTaskBlockedByRequest, BlockedBy, TaskInput, Assignee, BlockedBy (+19 more)

### Community 74 - "CancellationToken"
Cohesion: 0.05
Nodes (18): ICurrentUser, Id, GroupRepository, GroupParentLink, IGroupRepository, IMilestoneRepository, MilestoneRepository, FakeGroupRepository (+10 more)

### Community 76 - "TaskWorkflow"
Cohesion: 0.07
Nodes (14): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, ValidationErrors (+6 more)

### Community 78 - "ImportNode"
Cohesion: 0.13
Nodes (14): ImportNode, Blockers, Children, GroupIds, Index, Key, MilestoneId, Parent (+6 more)

### Community 79 - "IReadOnlyCollection"
Cohesion: 0.04
Nodes (26): CompletionPage, ITaskRepository, ParentLink, TagCount, TaskDependencyView, Blocked, TaskFilter, TaskPage (+18 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 81 - "ApiKeyAuthentication.cs"
Cohesion: 0.06
Nodes (8): TaskTracker.Api.Hardening, AccountsExtensions, ApiKeyDefaults, RateLimitHardening, HttpCurrentUser, Id, NoCurrentUser, Id

### Community 88 - "JsonElement"
Cohesion: 0.08
Nodes (6): Program, ApiFixture, Clock, Commands, SaveGate, OperabilityApiTests

### Community 89 - "LinkDto"
Cohesion: 0.29
Nodes (5): LinkDto, Label, ThumbnailUrl, Url, LinkMappings

### Community 90 - "geometry.ts"
Cohesion: 0.08
Nodes (49): Task 1: Geometry, Task 2: Regions (where a card may go), depth(), area(), carve(), cellsIn(), contains(), hasArea() (+41 more)

### Community 91 - "Web: open, edit and move tasks"
Cohesion: 0.15
Nodes (12): Anti-goals, Approaches, Behaviour, Cards that show their content, Decided by the owner (2026-12-03), Goals, Intent and why, My calls (not discussed with the owner) (+4 more)

### Community 92 - "compilerOptions"
Cohesion: 0.14
Nodes (13): @tsconfig/svelte/tsconfig.json, compilerOptions, allowArbitraryExtensions, allowJs, checkJs, module, moduleDetection, noEmit (+5 more)

### Community 93 - "TaskCompletion"
Cohesion: 0.12
Nodes (12): Completions, CompletionListResponse, CompletionMappings, CompletionResponse, TaskCompletion, CompletedAt, DueDate, Id (+4 more)

### Community 97 - "CreateTaskRequest"
Cohesion: 0.17
Nodes (10): CopyNode, Index, Parent, Path, Place, Request, ShiftFailed, Source (+2 more)

### Community 98 - "IClassFixture"
Cohesion: 0.06
Nodes (14): AuthOffTests, Factory, CorsDefaultTests, Factory, FixedWindowRateLimitTests, Factory, RateLimitBeforeAuthTests, Factory (+6 more)

### Community 99 - "group-changes.svelte.ts"
Cohesion: 0.06
Nodes (61): Constraints, api, ChangedElsewhereError, createApi(), ifMatch(), throwOnAuthAndConflict, UnauthorizedError, stubApi() (+53 more)

### Community 101 - "submit.svelte.ts"
Cohesion: 0.08
Nodes (44): Task 2: API layer, Task 5: Form drafts and validation (pure), createGroup(), listGroups(), Seen, stubApi(), createMilestone(), listMilestones() (+36 more)

### Community 102 - "schema.d.ts"
Cohesion: 0.25
Nodes (7): RFC-7396, Task 1: Branch, folder skeleton, move Login, components, $defs, operations, paths, webhooks

### Community 105 - "NoteResponse"
Cohesion: 0.20
Nodes (7): NoteListResponse, NoteMappings, NoteResponse, NoteKind, Decision, Feedback, Log

### Community 112 - "StatusType"
Cohesion: 0.14
Nodes (10): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+2 more)

### Community 114 - "App.svelte"
Cohesion: 0.05
Nodes (50): Task 10: Add popovers and Filter popover, Task 3: View and filter logic (pure), Task 8: App shell, busy, email, error, { onsignedin }, password (+42 more)

### Community 118 - "README.md"
Cohesion: 0.40
Nodes (4): Folder guide, Opening, editing and moving tasks, TaskTracker.Web, The Group map

## Knowledge Gaps
- **330 isolated node(s):** `Title`, `TitleAndDescription`, `Asc`, `Desc`, `CreatedAt` (+325 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 966 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **34 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StatusType` connect `StatusType` to `ActionResult`, `TaskWorkflow`, `Task Workflow & Groups`, `Milestone`, `WaitingAndReviewApiTests`, `Bulk Complete API Tests`, `ImportTaskRequest`, `DTO Namespace Imports`, `TaskDtoTests`, `Task Service Recurrence Tests`, `TaskItem Entity`, `Move Position DTOs`, `HashSet`, `StatusMovesWorkflowTests`, `Theory`, `TaskPatchRequest`, `TaskWorkflow`, `IReadOnlyCollection`, `IEnumerable`, `submit.svelte.ts`?**
  _High betweenness centrality (0.242) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Title`, `TitleAndDescription`, `Asc` to the rest of the system?**
  _330 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `AddToGroupPopover.svelte` be split into smaller, more focused modules?**
  _Cohesion score 0.07053140096618357 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `submit.svelte.ts` to `StatusType`, `group-changes.svelte.ts`, `Dashboard.svelte`?**
  _High betweenness centrality (0.237) - this node is a cross-community bridge._
- **Should `ActionResult` be split into smaller, more focused modules?**
  _Cohesion score 0.06469201296787504 - nodes in this community are weakly interconnected._
- **Why does `Task 5: Form drafts and validation (pure)` connect `submit.svelte.ts` to `Dashboard.svelte`, `GroupRequest`, `Milestone`?**
  _High betweenness centrality (0.152) - this node is a cross-community bridge._