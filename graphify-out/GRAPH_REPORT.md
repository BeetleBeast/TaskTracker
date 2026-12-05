# Graph Report - TaskTracker  (2026-12-05)

## Corpus Check
- 402 files · ~318,471 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 4947 nodes · 17934 edges · 127 communities (94 shown, 33 thin omitted)
- Extraction: 92% EXTRACTED · 8% INFERRED · 0% AMBIGUOUS · INFERRED: 1352 edges (avg confidence: 0.85)
- Token cost: 109,739 input · 0 output

## Graph Freshness
- Built from commit: `1479dd17`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- data.svelte.ts
- ActionResult
- BoardColumn.svelte
- TaskItem
- Milestone API Tests
- Task Workflow & Groups
- vitest
- Task Copy Tests
- NotesApiTests
- geometry.ts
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
- FakeGroupRepository
- map.svelte.ts
- HttpResponseMessage
- TaskTracker.Api.Model
- Task Service Recurrence Tests
- TestSqlServer.CreateDatabaseAsync
- Theory
- Task
- TasksApiTests.Create
- MilestoneWorkflowTests
- HashSet
- Func
- colors.ts
- viewport.ts
- pointer.svelte.test.ts
- GroupRequest
- groups-layout.ts
- StatusMovesWorkflowTests
- Test Infrastructure Imports
- TaskWorkflow.CopyAsync
- CreateDoneApiTests
- Factory
- Fact
- Dashboard.svelte
- drag.ts
- AccountSignInTests
- IConfiguration
- HardenedApiFactory
- CompletionsApiTests
- Rect
- IClassFixture
- GroupWorkflowTests
- status-changes.svelte.ts
- TaskMappings.ToResponse
- AddToGroupPopover.svelte
- IEnumerable
- Import Input Formatter
- types.ts
- map.test.ts
- TaskPatchRequest
- NuGet Packages
- manage.svelte.ts
- Web app structure and first screens
- Links.svelte
- Launch Settings
- TaskWorkflow.ImportAsync
- TaskPersistenceTests
- HardenedApiFactory.InitializeAsync
- TaskInput
- TaskTracker.Api.Data
- ImportNoteRequest
- ImportNode
- Group
- StatusType
- IReadOnlyCollection
- compilerOptions
- TaskPatchDtoTests
- RemindersApiTests
- Copilot Instructions
- License
- DateTime
- LinksApiTests
- createEditor
- keys.ts
- LinkDto
- CurrentUser.cs
- Web: open, edit and move tasks
- compilerOptions
- ReminderRuleTests
- ShortcutTip.svelte
- NoteResponse
- TaskCard.svelte
- DateTime
- BatchOrder.Sort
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
- TaskMappings
- reportTo
- Options
- tsconfig.json
- README.md
- ConcurrencyApiTests
- ApiKeyAuthorizationHandler
- Web: the task window and quick add
- TimeProvider
- TaskSort
- API V0.3.0: subtask counts, locations, calendar
- RateLimitOptions
- Web: subtasks
- HardeningExtensions.UseApiHardening
- RepeatFrom
- SearchScope

## God Nodes (most connected - your core abstractions)
1. `TaskItem` - 185 edges
2. `TaskResponse` - 154 edges
3. `TasksApiTests` - 140 edges
4. `TaskTracker.Api.Model` - 105 edges
5. `TaskWorkflow` - 93 edges
6. `TaskTracker.Api.Dtos` - 86 edges
7. `FakeTaskRepository` - 82 edges
8. `vitest` - 76 edges
9. `MilestonesApiTests` - 72 edges
10. `Task` - 70 edges

## Surprising Connections (you probably didn't know these)
- `Task 1: Counting` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-subtasks.md → TaskTracker.Web/src/api/tasks.ts
- `Task 5: Form and patch (pure)` --references--> `rebase()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/task-edit.ts
- `Task 4: Status moves (pure)` --references--> `buttonsFor()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/status-moves.ts
- `Task 2: "2 of 5" on cards` --references--> `progressLabel()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-subtasks.md → TaskTracker.Web/src/lib/subtasks.ts
- `Task 3: View and filter logic (pure)` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/api/tasks.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (127 total, 33 thin omitted)

### Community 0 - "data.svelte.ts"
Cohesion: 0.04
Nodes (55): Task 8: App shell, busy, email, error, { onsignedin }, password, submit(), createApi() (+47 more)

### Community 1 - "ActionResult"
Cohesion: 0.08
Nodes (12): ApiControllerBase, CalendarController, GroupsController, MilestonesController, ServiceResultExtensions, TagsController, TasksController, Now (+4 more)

### Community 2 - "BoardColumn.svelte"
Cohesion: 0.03
Nodes (91): Task 12: Board view, Task 10: Board drag, onkeydown(), appendPage(), BOARD_STATUSES, BoardSort, Column, columnPager() (+83 more)

### Community 3 - "TaskItem"
Cohesion: 0.03
Nodes (40): TaskDbContext, Completions, Dependencies, Groups, Milestones, Notes, TaskGroups, Tasks (+32 more)

### Community 5 - "Task Workflow & Groups"
Cohesion: 0.06
Nodes (17): MovePosition, First, Last, MoveTaskRequest, After, Before, Position, SetTaskGroupsRequest (+9 more)

### Community 6 - "vitest"
Cohesion: 0.04
Nodes (45): svelte, groups, task, readStored(), memory(), writeStored(), app, {
    title,
    onclose,
    children,
    size = 'narrow',
  } (+37 more)

### Community 7 - "Task Copy Tests"
Cohesion: 0.11
Nodes (3): CopyTaskResponse, ImportResponse, CopyApiTests

### Community 9 - "geometry.ts"
Cohesion: 0.08
Nodes (38): Task 2: Regions (where a card may go), minimapPoint(), aboveLabelWidth(), drawOrder(), groupCss(), labelArea(), milestoneText(), overlapAreas() (+30 more)

### Community 10 - "TaskResponse"
Cohesion: 0.15
Nodes (3): TaskListResponse, TaskResponse, RankApiTests

### Community 11 - "Rank & Ordering Tests"
Cohesion: 0.08
Nodes (11): CreateTaskRequest, CompletedAt, CreatedAt, Status, UpdateTaskRequest, Status, HistoryModel, CompletedAt (+3 more)

### Community 12 - "MilestoneWorkflowTests"
Cohesion: 0.05
Nodes (31): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate (+23 more)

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
Cohesion: 0.06
Nodes (22): MilestoneWorkflow, Now, ServiceProblem, Detail, Errors, Kind, Title, ServiceResult (+14 more)

### Community 19 - "DTO Namespace Imports"
Cohesion: 0.08
Nodes (6): TaskTracker.Api.Dtos, CalendarFeedResponse, NoPathSeparatorAttribute, ReachMilestoneRequest, MoveOpenTasksTo, TagResponse

### Community 20 - "GroupMap.svelte"
Cohesion: 0.04
Nodes (54): expired, {
    message,
    lasting = false,
    onundo,
    shortcut,
  }, archived, groups, searchDebounce(), chosenGroupNames(), chosenMilestoneName(), groupOptions() (+46 more)

### Community 22 - "README Concepts"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.07
Nodes (34): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+26 more)

### Community 25 - "FakeGroupRepository"
Cohesion: 0.10
Nodes (8): GroupRepository, GroupParentLink, IGroupRepository, FakeGroupRepository, All, MilestoneCounts, Saves, TaskCounts

### Community 26 - "map.svelte.ts"
Cohesion: 0.04
Nodes (97): Task 6: Hints and loading rules (pure), TaskQuery, cardRows(), combineQueries(), toTaskQuery(), hintsFromTasks(), browserStorage(), coversExactly() (+89 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.10
Nodes (6): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Controllers, TaskTracker.Api.Model, TaskTracker.Api.Service, TaskTracker.Api.Repositories

### Community 31 - "Theory"
Cohesion: 0.11
Nodes (3): AuthOnTests, CorsAllowListTests, ETagTests

### Community 32 - "Task"
Cohesion: 0.08
Nodes (7): Program, ApiFixture, Clock, Commands, SaveGate, OperabilityApiTests, ProgressAndAssigneeApiTests

### Community 35 - "HashSet"
Cohesion: 0.13
Nodes (6): HistoryRequest, CompletedAt, CreatedAt, GroupLink, GroupMembership, GroupTree

### Community 36 - "Func"
Cohesion: 0.10
Nodes (4): DbErrors, ListLoggerProvider, ListLogger, WebRootFilter

### Community 37 - "colors.ts"
Cohesion: 0.08
Nodes (36): Task 4: Colours and marks (pure), Task 9: Shared components, Global Constraints, Web Group map: Implementation Plan, chromaOf(), closestGroup(), colorDistance(), FALLBACK_ARCS (+28 more)

### Community 38 - "viewport.ts"
Cohesion: 0.08
Nodes (39): Task 8: Map view (rendering, pan, zoom, key, minimap), distance(), FIT_PADDING, FLIGHT_MS, flightAt(), focusRect(), gesture(), keyViewport() (+31 more)

### Community 39 - "pointer.svelte.test.ts"
Cohesion: 0.07
Nodes (23): hasDrawnGroup(), add(), onsubmit(), groupParents(), clearSelection(), selectMany(), pointIn(), onsurfacepointerdown() (+15 more)

### Community 40 - "GroupRequest"
Cohesion: 0.10
Nodes (12): GroupMappings, GroupRequest, Archived, Color, Description, Links, Name, ParentId (+4 more)

### Community 41 - "groups-layout.ts"
Cohesion: 0.07
Nodes (50): Task 4: Placing cards, depth(), contains(), Block, cardBlock(), chainsOf(), join(), order() (+42 more)

### Community 42 - "StatusMovesWorkflowTests"
Cohesion: 0.14
Nodes (4): WaitRequest, FollowUpDate, WaitingOn, StatusMovesWorkflowTests

### Community 44 - "TaskWorkflow.CopyAsync"
Cohesion: 0.11
Nodes (13): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, TaskDependency (+5 more)

### Community 46 - "Factory"
Cohesion: 0.07
Nodes (12): CalendarWithAuthTests, Factory, FixedWindowRateLimitTests, Factory, RateLimitBeforeAuthTests, Factory, RateLimitOffTests, Factory (+4 more)

### Community 47 - "Fact"
Cohesion: 0.05
Nodes (5): SetTaskAssigneeRequest, Assignee, AuthOffTests, ProgressAndAssigneeRuleTests, WebAppHostingTests

### Community 48 - "Dashboard.svelte"
Cohesion: 0.04
Nodes (74): Task 3: View and filter logic (pure), listTasks(), addressOf(), TileKey, parseView(), View, viewHash(), VIEWS (+66 more)

### Community 49 - "drag.ts"
Cohesion: 0.11
Nodes (27): DRAG_THRESHOLD, dragNote(), DropPreview, dropText(), echoNotes(), EDGE_SPEED, EDGE_ZONE, edgeVelocity() (+19 more)

### Community 51 - "IConfiguration"
Cohesion: 0.11
Nodes (4): AccountsExtensions, ConfigList, TimeZoneHardening, HealthExtensions

### Community 52 - "HardenedApiFactory"
Cohesion: 0.11
Nodes (12): AuthEnvironmentVariableStyleTests, Factory, Factory, AllowedHostsTests, Factory, Factory, HardenedApiFactory, Logs (+4 more)

### Community 54 - "Rect"
Cohesion: 0.08
Nodes (29): Task 2: Tall cards on the map, Rect, cardsInRect(), groupsAt(), CARD, cardBox(), oldestFirst(), Overflow (+21 more)

### Community 55 - "IClassFixture"
Cohesion: 0.08
Nodes (4): CalendarApiTests, CorsDefaultTests, LocationApiTests, SubtaskCountApiTests

### Community 57 - "status-changes.svelte.ts"
Cohesion: 0.03
Nodes (134): Task 2: API layer, Task 7: Shared state, Global Constraints, Review Focus, Task 1: Counting, Task 2: "2 of 5" on cards, Task 3: Loading and writing, Task 4: The popover (+126 more)

### Community 58 - "TaskMappings.ToResponse"
Cohesion: 0.17
Nodes (8): ReminderDto, MinutesBefore, Of, ReminderMappings, Reminder, ReminderAnchor, Due, Scheduled

### Community 59 - "AddToGroupPopover.svelte"
Cohesion: 0.06
Nodes (16): NotesController, TaskNote, Body, CreatedAt, Id, Kind, TaskId, INoteRepository (+8 more)

### Community 61 - "Import Input Formatter"
Cohesion: 0.13
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "types.ts"
Cohesion: 0.04
Nodes (79): Task 11: Dashboard view, Task 6: Dashboard and Board logic (pure), Task 7: Map state (layout, tasks, stats), Task 9: The popovers, vitest, countTasks(), OPEN_STATUSES, Status (+71 more)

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
Nodes (86): deleteGroup(), getGroup(), updateGroup(), writing(), deleteMilestone(), getMilestone(), reachMilestone(), updateMilestone() (+78 more)

### Community 67 - "Web app structure and first screens"
Cohesion: 0.11
Nodes (17): Anti-goals, API changes that may come later (not in this round, ask the owner first), Approaches, Decided by the owner, Folder structure, Folders, routing and state (my calls, not discussed with the owner), Goals, Group map behaviour (+9 more)

### Community 68 - "Links.svelte"
Cohesion: 0.18
Nodes (12): add(), check(), clean(), draft, editing, label, links, problem (+4 more)

### Community 69 - "Launch Settings"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 70 - "TaskWorkflow.ImportAsync"
Cohesion: 0.28
Nodes (5): ImportRequest, CreateMissing, Tasks, ImportOutcome, ImportWorkflowTests

### Community 71 - "TaskPersistenceTests"
Cohesion: 0.18
Nodes (4): TaskGroup, GroupId, TaskId, TaskPersistenceTests

### Community 72 - "HardenedApiFactory.InitializeAsync"
Cohesion: 0.22
Nodes (3): AccountTool, AppUser, AccountsTests

### Community 73 - "TaskInput"
Cohesion: 0.06
Nodes (28): BulkCompleteRequest, Ids, Note, TaskInput, Assignee, BlockedBy, Description, DueDate (+20 more)

### Community 74 - "TaskTracker.Api.Data"
Cohesion: 0.06
Nodes (4): TaskTracker.Api.Infrastructure, TaskTracker.Api.Data, GroupTaskCounts, SaveGuard

### Community 75 - "ImportNoteRequest"
Cohesion: 0.29
Nodes (4): ImportNoteRequest, Body, CreatedAt, Kind

### Community 76 - "ImportNode"
Cohesion: 0.13
Nodes (14): ImportNode, Blockers, Children, GroupIds, Index, Key, MilestoneId, Parent (+6 more)

### Community 77 - "Group"
Cohesion: 0.11
Nodes (10): Group, Archived, Color, Description, Id, Links, Name, OwnerId (+2 more)

### Community 78 - "StatusType"
Cohesion: 0.14
Nodes (10): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+2 more)

### Community 79 - "IReadOnlyCollection"
Cohesion: 0.03
Nodes (30): SetTaskBlockedByRequest, BlockedBy, CompletionPage, ITaskRepository, ParentLink, TagCount, TaskDependencyView, Blocked (+22 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 85 - "DateTime"
Cohesion: 0.14
Nodes (3): LastOccurrenceException, TaskService, Step

### Community 87 - "createEditor"
Cohesion: 0.26
Nodes (15): createEditor(), clear(), close(), copy(), discard(), gone(), keep(), keepFocus() (+7 more)

### Community 88 - "keys.ts"
Cohesion: 0.19
Nodes (10): Task 1: Geometry, minimapBounds(), union(), ARROW_KEYS, mapShortcut(), selectionBounds(), Shortcut, free (+2 more)

### Community 89 - "LinkDto"
Cohesion: 0.22
Nodes (8): Global Constraints, Review Focus, ✓ Task 2: Centred popovers and the wide window, ✓ Task 3: Quick add, ✓ Task 4: Notes, links, history, ✓ Task 5: The remaining fields, ✓ Task 6: Delete and duplicate, then check, Web task window Implementation Plan

### Community 90 - "CurrentUser.cs"
Cohesion: 0.22
Nodes (6): HttpCurrentUser, Id, ICurrentUser, Id, NoCurrentUser, Id

### Community 91 - "Web: open, edit and move tasks"
Cohesion: 0.15
Nodes (12): Anti-goals, Approaches, Behaviour, Cards that show their content, Decided by the owner (2026-12-03), Goals, Intent and why, My calls (not discussed with the owner) (+4 more)

### Community 92 - "compilerOptions"
Cohesion: 0.14
Nodes (13): @tsconfig/svelte/tsconfig.json, compilerOptions, allowArbitraryExtensions, allowJs, checkJs, module, moduleDetection, noEmit (+5 more)

### Community 94 - "ShortcutTip.svelte"
Cohesion: 0.22
Nodes (13): { combo }, Combo, comboOf(), KEY_NAMES, ShortcutGroup, SHORTCUTS, tipName(), hide() (+5 more)

### Community 95 - "NoteResponse"
Cohesion: 0.15
Nodes (10): NoteRequest, Body, Kind, NoteListResponse, NoteMappings, NoteResponse, NoteKind, Decision (+2 more)

### Community 96 - "TaskCard.svelte"
Cohesion: 0.06
Nodes (37): Global Constraints, Review Focus, Task 11: End to end, notes, review, Task 1: Card content, Task 3: API calls, Task 4: Status moves (pure), Task 5: Form and patch (pure), Task 8: Cards (+29 more)

### Community 97 - "DateTime"
Cohesion: 0.05
Nodes (27): CalendarFeeds, CalendarTokenResponse, CompletionListResponse, CompletionMappings, CompletionResponse, SetTaskMilestoneRequest, MilestoneId, CalendarFeed (+19 more)

### Community 99 - "group-changes.svelte.ts"
Cohesion: 0.07
Nodes (53): Review Focus, Task 10: Selecting and dragging in the view, Task 11: Removing, keyboard, search, cached layout, Task 12: Final check and notes, Task 3: Group layout, Task 5: Viewport maths, Task 9: Selecting and adding to groups (rules and state), addGroupIds() (+45 more)

### Community 100 - "RecurrenceLimitTests"
Cohesion: 0.26
Nodes (3): RecurrenceLimitTests, FixedClock, LocalTimeZone

### Community 101 - "submit.svelte.ts"
Cohesion: 0.05
Nodes (71): Global Constraints, Review Focus, Task 10: Add popovers and Filter popover, Task 13: Final check and graph, Task 5: Form drafts and validation (pure), Web app shell, popovers, Dashboard and Board: Implementation Plan, createGroup(), createMilestone() (+63 more)

### Community 102 - "schema.d.ts"
Cohesion: 0.07
Nodes (51): RFC-7396, Task 1: Branch, folder skeleton, move Login, ✓ Task 1: Form rules, components, $defs, operations, paths, webhooks (+43 more)

### Community 103 - "ApiFixture.cs"
Cohesion: 0.40
Nodes (4): Decided, Intent, My calls, Web: top bar, filters, dashboard and add forms

### Community 104 - "ApiKeyAuthentication.cs"
Cohesion: 0.07
Nodes (4): TaskTracker.Api.Hardening, TaskTracker.Api.Formatters, ApiKeyDefaults, RateLimitHardening

### Community 106 - "CopyNode"
Cohesion: 0.15
Nodes (10): CopyNode, Index, Parent, Path, Place, Request, ShiftFailed, Source (+2 more)

### Community 118 - "README.md"
Cohesion: 0.40
Nodes (4): Folder guide, Opening, editing and moving tasks, TaskTracker.Web, The Group map

### Community 119 - "ConcurrencyApiTests"
Cohesion: 0.11
Nodes (10): GroupResponse, LinkDto, Label, ThumbnailUrl, Url, SetTaskLinksRequest, Links, Link (+2 more)

### Community 120 - "ApiKeyAuthorizationHandler"
Cohesion: 0.08
Nodes (8): AccountDefaults, ApiKeyAuthenticationHandler, ApiKeyAuthorizationHandler, ApiKeyExtensions, ApiKeyRequirement, ApiKeyStore, Count, Enabled

### Community 121 - "Web: the task window and quick add"
Cohesion: 0.25
Nodes (7): Anti-goals, Approaches, Goals, Intent and why, Non-goals, Rules the builder must keep, Web: the task window and quick add

### Community 122 - "TimeProvider"
Cohesion: 0.08
Nodes (15): ZonedTimeProvider, LocalTimeZone, TimestampFrequency, RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs, TestClock, LocalTimeZone (+7 more)

### Community 124 - "TaskSort"
Cohesion: 0.17
Nodes (11): SortOrder, Asc, Desc, TaskSort, CreatedAt, DueDate, Priority, Rank (+3 more)

### Community 125 - "API V0.3.0: subtask counts, locations, calendar"
Cohesion: 0.18
Nodes (10): Anti-goals, API V0.3.0: subtask counts, locations, calendar, Approaches, Behaviour, Data, Goals, Intent and why, My calls (not discussed with the owner) (+2 more)

### Community 126 - "RateLimitOptions"
Cohesion: 0.29
Nodes (7): RateLimitOptions, Enabled, Mode, PermitLimit, QueueLimit, SegmentsPerWindow, WindowSeconds

### Community 128 - "Web: subtasks"
Cohesion: 0.22
Nodes (8): Anti-goals, Approaches, Behaviour, Goals, Intent and why, Non-goals, Web: subtasks, What is left to the builder

### Community 131 - "HardeningExtensions.UseApiHardening"
Cohesion: 0.18
Nodes (5): TaskTracker.Api.Hosting, AccountEndpoints, CorsHardening, HardeningExtensions, WebAppHosting

### Community 134 - "RepeatFrom"
Cohesion: 0.50
Nodes (3): RepeatFrom, Completion, Schedule

### Community 135 - "SearchScope"
Cohesion: 0.50
Nodes (3): SearchScope, Title, TitleAndDescription

## Knowledge Gaps
- **350 isolated node(s):** `Now`, `Note`, `LocalTimeZone`, `RFC-7396`, `Index` (+345 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1256 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **33 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StatusType` connect `StatusType` to `ActionResult`, `MilestoneWorkflowTests`, `Task Workflow & Groups`, `StatusMovesWorkflowTests`, `Rank & Ordering Tests`, `TaskWorkflow.CopyAsync`, `WaitingAndReviewApiTests`, `IReadOnlyCollection`, `Bulk Complete API Tests`, `task-popover.svelte.ts`, `status-changes.svelte.ts`, `Task Service Recurrence Tests`, `Theory`?**
  _High betweenness centrality (0.224) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Now`, `Note`, `LocalTimeZone` to the rest of the system?**
  _350 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `data.svelte.ts` be split into smaller, more focused modules?**
  _Cohesion score 0.04240766073871409 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `status-changes.svelte.ts` to `data.svelte.ts`, `submit.svelte.ts`, `StatusType`?**
  _High betweenness centrality (0.221) - this node is a cross-community bridge._
- **Should `ActionResult` be split into smaller, more focused modules?**
  _Cohesion score 0.08257425742574258 - nodes in this community are weakly interconnected._
- **Why does `Task 5: Form drafts and validation (pure)` connect `submit.svelte.ts` to `GroupRequest`, `manage.svelte.ts`, `MilestoneWorkflowTests`?**
  _High betweenness centrality (0.204) - this node is a cross-community bridge._