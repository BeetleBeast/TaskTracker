# Graph Report - TaskTracker  (2026-12-03)

## Corpus Check
- 323 files · ~272,860 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 4215 nodes · 15885 edges · 115 communities (81 shown, 34 thin omitted)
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
- task-popover.svelte.ts
- DTO Namespace Imports
- Dashboard.svelte
- TaskDtoTests
- README Concepts
- package.json
- Import API Tests
- Group Request DTO
- map.svelte.ts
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
- FakeNoteRepository
- HardenedApiFactory
- ApiKeyAuthenticationHandler
- TimeProvider
- GroupMap.svelte
- ProgressAndAssigneeApiTests
- status-changes.svelte.ts
- TaskMappings.ToResponse
- AddToGroupPopover.svelte
- ApiFixture
- Import Input Formatter
- RecurrenceLimitTests
- map.test.ts
- TaskPatchRequest
- NuGet Packages
- groups-layout.ts
- Web app structure and first screens
- TaskWorkflow.ImportAsync
- Launch Settings
- HardeningExtensions.UseApiHardening
- AccountEndpoints.MapAccountApi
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
- vitest
- Web: open, edit and move tasks
- compilerOptions
- CompletionListResponse
- Review Focus
- BatchOrder.Sort
- RateLimitOptions
- CreateTaskRequest
- IClassFixture
- group-changes.svelte.ts
- microsoft_aspnetcore_mvc
- submit.svelte.ts
- schema.d.ts
- ApiKeyAuthorizationHandler
- ErrorHandlingExtensions.AddApiErrorHandling
- RepeatFrom
- GroupTaskCounts.cs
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
- `Task 4: Status moves (pure)` --references--> `buttonsFor()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/status-moves.ts
- `Task 5: Form and patch (pure)` --references--> `rebase()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/task-edit.ts
- `Task 6: Dashboard and Board logic (pure)` --references--> `appendPage()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/lib/board.ts
- `Task 6: Dashboard and Board logic (pure)` --references--> `nextOffset()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/lib/board.ts
- `Task 6: Dashboard and Board logic (pure)` --references--> `columnQuery()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/lib/board.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (115 total, 34 thin omitted)

### Community 0 - "AddToGroupPopover.svelte"
Cohesion: 0.09
Nodes (21): Task 6: Hints and loading rules (pure), TaskQuery, combineQueries(), emptyFilter, Filter, isFilterActive(), SEARCH_DEBOUNCE_MS, searchDebounce() (+13 more)

### Community 1 - "ActionResult"
Cohesion: 0.06
Nodes (30): ApiControllerBase, GroupsController, MilestonesController, NotesController, ServiceResultExtensions, TagsController, TasksController, Now (+22 more)

### Community 2 - "types.ts"
Cohesion: 0.05
Nodes (53): Task 12: Board view, Task 10: Board drag, Task 9: The popovers, OPEN_STATUSES, Status, { status, size = 16 }, appendPage(), BOARD_STATUSES (+45 more)

### Community 3 - "TaskWorkflow"
Cohesion: 0.11
Nodes (10): SetTaskMilestoneRequest, MilestoneId, GroupWorkflow, MilestoneWorkflow, Now, ServiceResult, Problem, Succeeded (+2 more)

### Community 5 - "Task Workflow & Groups"
Cohesion: 0.11
Nodes (4): SetTaskGroupsRequest, GroupIds, BulkCompleteWorkflowTests, TaskWorkflowTests

### Community 6 - "Milestone"
Cohesion: 0.05
Nodes (25): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate (+17 more)

### Community 7 - "Task Copy Tests"
Cohesion: 0.11
Nodes (3): CopyTaskResponse, ImportResponse, CopyApiTests

### Community 8 - "NotesApiTests"
Cohesion: 0.10
Nodes (12): NoteRequest, Body, Kind, NoteListResponse, NoteResponse, NoteKind, Decision, Feedback (+4 more)

### Community 9 - "TaskDbContext"
Cohesion: 0.07
Nodes (21): TaskDbContext, Completions, Dependencies, Groups, Milestones, TaskGroups, Tasks, TaskCompletion (+13 more)

### Community 12 - "Group"
Cohesion: 0.10
Nodes (11): GroupMappings, Group, Archived, Color, Description, Id, Links, Name (+3 more)

### Community 14 - "ImportNames"
Cohesion: 0.12
Nodes (7): GroupName, MilestoneName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 15 - "Bulk Complete API Tests"
Cohesion: 0.10
Nodes (4): CommandCounter, Count, BulkCompleteApiTests, SaveGate

### Community 17 - "ImportTaskRequest"
Cohesion: 0.08
Nodes (26): ImportTaskRequest, Assignee, BlockedBy, CompletedAt, CreatedAt, Description, DueDate, FollowUpDate (+18 more)

### Community 18 - "task-popover.svelte.ts"
Cohesion: 0.14
Nodes (27): Task 6: Status changes with undo, getTask(), formOf(), patchOf(), rebase(), same(), tagsOf(), TaskForm (+19 more)

### Community 19 - "DTO Namespace Imports"
Cohesion: 0.07
Nodes (4): TaskTracker.Api.Dtos, MovePosition, First, Last

### Community 20 - "Dashboard.svelte"
Cohesion: 0.10
Nodes (27): Global Constraints, Review Focus, Task 11: Dashboard view, Task 13: Final check and graph, Task 6: Dashboard and Board logic (pure), Web app shell, popovers, Dashboard and Board: Implementation Plan, listGroups(), Seen (+19 more)

### Community 21 - "TaskDtoTests"
Cohesion: 0.08
Nodes (9): CreateTaskRequest, CompletedAt, CreatedAt, Status, HistoryModel, CompletedAt, CreatedAt, UpdatedAt (+1 more)

### Community 22 - "README Concepts"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.07
Nodes (34): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+26 more)

### Community 26 - "map.svelte.ts"
Cohesion: 0.04
Nodes (98): Task 11: Removing, keyboard, search, cached layout, Task 7: Map state (layout, tasks, stats), Task 8: Map view (rendering, pan, zoom, key, minimap), countTasks(), listTasks(), cardRows(), toTaskQuery(), browserStorage() (+90 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.11
Nodes (8): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Service, TaskTracker.Api.Repositories, TaskTracker.Tests, BatchOrder, TestWebRoot

### Community 32 - "TaskItem"
Cohesion: 0.05
Nodes (31): TaskItem, Assignee, CompletionCount, Dependencies, Description, DueDate, FollowUpDate, History (+23 more)

### Community 34 - "Move Position DTOs"
Cohesion: 0.15
Nodes (6): MoveTaskRequest, After, Before, Position, Ranks, RankWorkflowTests

### Community 35 - "HashSet"
Cohesion: 0.11
Nodes (6): HistoryRequest, CompletedAt, CreatedAt, GroupMembership, GroupTree, TaskTree

### Community 36 - "Group Response & Concurrency Tests"
Cohesion: 0.09
Nodes (5): DbErrors, GroupResponse, ConcurrencyApiTests, ListLogger, LinksApiTests

### Community 37 - "colors.ts"
Cohesion: 0.08
Nodes (35): Task 4: Colours and marks (pure), Task 9: Shared components, Global Constraints, Web Group map: Implementation Plan, Group, colors, { groups, size = 16 }, names (+27 more)

### Community 38 - "viewport.ts"
Cohesion: 0.06
Nodes (53): distance(), FIT_PADDING, FLIGHT_MS, flightAt(), focusRect(), gesture(), keyViewport(), middle() (+45 more)

### Community 39 - "pointer.svelte.ts"
Cohesion: 0.07
Nodes (28): groupParents(), clearOnEscape(), clearSelection(), select(), selected, selectMany(), selectOnClick(), toggle() (+20 more)

### Community 40 - "LinksRuleTests"
Cohesion: 0.23
Nodes (4): SetTaskLinksRequest, Links, Link, LinksRuleTests

### Community 42 - "StatusMovesWorkflowTests"
Cohesion: 0.14
Nodes (4): WaitRequest, FollowUpDate, WaitingOn, StatusMovesWorkflowTests

### Community 43 - "Test Infrastructure Imports"
Cohesion: 0.12
Nodes (3): TaskTracker.Api.Infrastructure, TaskTracker.Api.Data, SaveGuard

### Community 44 - "TaskWorkflow.CopyAsync"
Cohesion: 0.16
Nodes (8): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, CopyWorkflowTests

### Community 45 - "GroupRequest"
Cohesion: 0.20
Nodes (7): GroupRequest, Archived, Color, Description, Links, Name, ParentId

### Community 46 - "Theory"
Cohesion: 0.11
Nodes (4): AuthOnTests, Factory, CorsAllowListTests, ETagTests

### Community 47 - "Progress & Assignee Rules"
Cohesion: 0.19
Nodes (3): SetTaskAssigneeRequest, Assignee, ProgressAndAssigneeRuleTests

### Community 48 - "SearchBox.svelte"
Cohesion: 0.13
Nodes (18): buttons(), close(), current, list, oninputkeydown(), onlistkeydown(), onMap, open (+10 more)

### Community 49 - "drag.ts"
Cohesion: 0.10
Nodes (29): DRAG_THRESHOLD, dragNote(), DropPreview, dropText(), echoNotes(), EDGE_SPEED, EDGE_ZONE, edgeVelocity() (+21 more)

### Community 50 - "TaskCard.svelte"
Cohesion: 0.07
Nodes (30): chipTitle, completable, dimmed, due, extra, interactive, onclick(), onkeydown() (+22 more)

### Community 51 - "FakeNoteRepository"
Cohesion: 0.09
Nodes (15): Notes, NoteMappings, TaskNote, Body, CreatedAt, Id, Kind, TaskId (+7 more)

### Community 52 - "HardenedApiFactory"
Cohesion: 0.13
Nodes (9): AccountTool, AppUser, AccountsTests, AuthEnvironmentVariableStyleTests, AllowedHostsTests, Factory, HardenedApiFactory, Logs (+1 more)

### Community 53 - "ApiKeyAuthenticationHandler"
Cohesion: 0.09
Nodes (7): AccountDefaults, ApiKeyAuthenticationHandler, ApiKeyExtensions, ApiKeyStore, Count, Enabled, ConfigList

### Community 54 - "TimeProvider"
Cohesion: 0.10
Nodes (13): TimeZoneHardening, ZonedTimeProvider, LocalTimeZone, TimestampFrequency, TestClock, LocalTimeZone, Now, FixedClock (+5 more)

### Community 55 - "GroupMap.svelte"
Cohesion: 0.04
Nodes (54): Task 2: Tall cards on the map, onkeydown(), expired, {
    message,
    lasting = false,
    onundo,
    shortcut,
  }, CardContent, cardContent(), EXTRA_LINES, showsContent() (+46 more)

### Community 57 - "status-changes.svelte.ts"
Cohesion: 0.08
Nodes (41): Task 2: API layer, Task 7: The open task, ifMatch(), completeTask(), createTask(), patchTask(), reopenTask(), setTaskGroups() (+33 more)

### Community 58 - "TaskMappings.ToResponse"
Cohesion: 0.17
Nodes (8): ReminderDto, MinutesBefore, Of, ReminderMappings, Reminder, ReminderAnchor, Due, Scheduled

### Community 59 - "AddToGroupPopover.svelte"
Cohesion: 0.14
Nodes (15): matchGroups(), notFoundText(), offMapReason(), quoted(), resultHint(), Searched, task, add() (+7 more)

### Community 60 - "ApiFixture"
Cohesion: 0.13
Nodes (7): Program, ApiFixture, Clock, Commands, SaveGate, ListLoggerProvider, WebRootFilter

### Community 61 - "Import Input Formatter"
Cohesion: 0.13
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "RecurrenceLimitTests"
Cohesion: 0.22
Nodes (4): LastOccurrenceException, RecurrenceLimitTests, FixedClock, LocalTimeZone

### Community 63 - "map.test.ts"
Cohesion: 0.14
Nodes (21): gate(), group(), groupOf(), instantApi(), isCount(), isSample(), json(), laidOut() (+13 more)

### Community 64 - "TaskPatchRequest"
Cohesion: 0.07
Nodes (27): TaskPatchMappings, TaskPatchRequest, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds (+19 more)

### Community 65 - "NuGet Packages"
Cohesion: 0.12
Nodes (17): coverlet.collector (6.0.2), Ical.Net (5.2.4), Microsoft.AspNetCore.Identity.EntityFrameworkCore (9.0.23), Microsoft.AspNetCore.Mvc.Testing (9.0.23), Microsoft.AspNetCore.OpenApi (9.0.22), Microsoft.EntityFrameworkCore.SqlServer (9.0.23), Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore (9.0.23), Microsoft.NET.Test.Sdk (17.12.0) (+9 more)

### Community 66 - "groups-layout.ts"
Cohesion: 0.09
Nodes (34): Review Focus, Task 12: Final check and notes, Task 3: Group layout, Task 4: Placing cards, Task 5: Viewport maths, Block, cardBlock(), chainsOf() (+26 more)

### Community 67 - "Web app structure and first screens"
Cohesion: 0.11
Nodes (17): Anti-goals, API changes that may come later (not in this round, ask the owner first), Approaches, Decided by the owner, Folder structure, Folders, routing and state (my calls, not discussed with the owner), Goals, Group map behaviour (+9 more)

### Community 68 - "TaskWorkflow.ImportAsync"
Cohesion: 0.18
Nodes (8): ImportNoteRequest, Body, CreatedAt, Kind, ImportRequest, CreateMissing, Tasks, ImportWorkflowTests

### Community 69 - "Launch Settings"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 70 - "HardeningExtensions.UseApiHardening"
Cohesion: 0.24
Nodes (3): TaskTracker.Api.Hosting, CorsHardening, WebAppHosting

### Community 72 - "WebAppHostingTests"
Cohesion: 0.11
Nodes (4): WebAppHostingTests, Accounts, Keyed, Open

### Community 73 - "TaskInput"
Cohesion: 0.07
Nodes (27): BulkCompleteRequest, Ids, Note, SetTaskBlockedByRequest, BlockedBy, TaskInput, Assignee, BlockedBy (+19 more)

### Community 74 - "CancellationToken"
Cohesion: 0.04
Nodes (22): ICurrentUser, Id, GroupLink, GroupRepository, GroupMilestones, GroupParentLink, GroupWithCount, Milestones (+14 more)

### Community 76 - "TaskWorkflow"
Cohesion: 0.07
Nodes (21): ProblemKind, Conflict, NotFound, PreconditionFailed, Validation, ServiceProblem, Detail, Errors (+13 more)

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
Cohesion: 0.05
Nodes (8): TaskTracker.Api.Hardening, TaskTracker.Api.Formatters, ApiKeyDefaults, RateLimitHardening, HttpCurrentUser, Id, NoCurrentUser, Id

### Community 89 - "LinkDto"
Cohesion: 0.29
Nodes (5): LinkDto, Label, ThumbnailUrl, Url, LinkMappings

### Community 90 - "vitest"
Cohesion: 0.05
Nodes (70): Task 1: Geometry, Task 2: Regions (where a card may go), vitest, aboveLabelWidth(), drawOrder(), depth(), labelArea(), milestoneText() (+62 more)

### Community 91 - "Web: open, edit and move tasks"
Cohesion: 0.15
Nodes (12): Anti-goals, Approaches, Behaviour, Cards that show their content, Decided by the owner (2026-12-03), Goals, Intent and why, My calls (not discussed with the owner) (+4 more)

### Community 92 - "compilerOptions"
Cohesion: 0.14
Nodes (13): @tsconfig/svelte/tsconfig.json, compilerOptions, allowArbitraryExtensions, allowJs, checkJs, module, moduleDetection, noEmit (+5 more)

### Community 93 - "CompletionListResponse"
Cohesion: 0.33
Nodes (3): CompletionListResponse, CompletionMappings, CompletionResponse

### Community 94 - "Review Focus"
Cohesion: 0.20
Nodes (9): Global Constraints, Review Focus, Task 11: End to end, notes, review, Task 1: Card content, Task 3: API calls, Task 4: Status moves (pure), Task 5: Form and patch (pure), Task 8: Cards (+1 more)

### Community 96 - "RateLimitOptions"
Cohesion: 0.08
Nodes (13): AccountsExtensions, HardeningExtensions, RateLimitOptions, Enabled, Mode, PermitLimit, QueueLimit, SegmentsPerWindow (+5 more)

### Community 97 - "CreateTaskRequest"
Cohesion: 0.17
Nodes (10): CopyNode, Index, Parent, Path, Place, Request, ShiftFailed, Source (+2 more)

### Community 98 - "IClassFixture"
Cohesion: 0.06
Nodes (14): AuthOffTests, Factory, CorsDefaultTests, Factory, FixedWindowRateLimitTests, Factory, RateLimitBeforeAuthTests, Factory (+6 more)

### Community 99 - "group-changes.svelte.ts"
Cohesion: 0.07
Nodes (62): Task 7: Shared state, Task 10: Selecting and dragging in the view, Task 9: Selecting and adding to groups (rules and state), Constraints, api, ChangedElsewhereError, createApi(), throwOnAuthAndConflict (+54 more)

### Community 101 - "submit.svelte.ts"
Cohesion: 0.08
Nodes (51): Task 10: Add popovers and Filter popover, Task 5: Form drafts and validation (pure), createGroup(), createMilestone(), listMilestones(), Milestone, NewGroup, NewMilestone (+43 more)

### Community 102 - "schema.d.ts"
Cohesion: 0.25
Nodes (7): RFC-7396, Task 1: Branch, folder skeleton, move Login, components, $defs, operations, paths, webhooks

### Community 106 - "RepeatFrom"
Cohesion: 0.67
Nodes (3): RepeatFrom, Completion, Schedule

### Community 112 - "StatusType"
Cohesion: 0.14
Nodes (10): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+2 more)

### Community 114 - "App.svelte"
Cohesion: 0.06
Nodes (37): Task 3: View and filter logic (pure), Task 8: App shell, svelte, busy, email, error, { onsignedin }, password (+29 more)

### Community 118 - "README.md"
Cohesion: 0.40
Nodes (4): Folder guide, Opening, editing and moving tasks, TaskTracker.Web, The Group map

## Knowledge Gaps
- **330 isolated node(s):** `Now`, `Note`, `MoveOpenTasksTo`, `Title`, `TitleAndDescription` (+325 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 966 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **34 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StatusType` connect `StatusType` to `ActionResult`, `TaskWorkflow`, `Task Workflow & Groups`, `Milestone`, `Dependency Tests`, `WaitingAndReviewApiTests`, `Bulk Complete API Tests`, `ImportTaskRequest`, `DTO Namespace Imports`, `TaskDtoTests`, `Task Service Recurrence Tests`, `TaskItem`, `Move Position DTOs`, `HashSet`, `StatusMovesWorkflowTests`, `TaskWorkflow.CopyAsync`, `Theory`, `status-changes.svelte.ts`, `TaskPatchRequest`, `TaskWorkflow`, `IReadOnlyCollection`, `IEnumerable`?**
  _High betweenness centrality (0.238) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Now`, `Note`, `MoveOpenTasksTo` to the rest of the system?**
  _330 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `AddToGroupPopover.svelte` be split into smaller, more focused modules?**
  _Cohesion score 0.08771929824561403 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `status-changes.svelte.ts` to `StatusType`, `group-changes.svelte.ts`, `Dashboard.svelte`?**
  _High betweenness centrality (0.221) - this node is a cross-community bridge._
- **Should `ActionResult` be split into smaller, more focused modules?**
  _Cohesion score 0.05513784461152882 - nodes in this community are weakly interconnected._
- **Why does `Task 5: Form drafts and validation (pure)` connect `submit.svelte.ts` to `Dashboard.svelte`, `GroupRequest`, `Milestone`?**
  _High betweenness centrality (0.140) - this node is a cross-community bridge._