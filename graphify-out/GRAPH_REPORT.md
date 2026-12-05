# Graph Report - TaskTracker  (2026-12-05)

## Corpus Check
- 434 files · ~338,926 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 5 file(s) not represented in the graph (top: (none) 2, .http 1, .webmanifest 1)

## Summary
- 5232 nodes · 18651 edges · 140 communities (101 shown, 39 thin omitted)
- Extraction: 93% EXTRACTED · 7% INFERRED · 0% AMBIGUOUS · INFERRED: 1386 edges (avg confidence: 0.85)
- Token cost: 109,739 input · 0 output

## Graph Freshness
- Built from commit: `a7692c68`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- vitest
- ActionResult
- BoardColumn.svelte
- TaskItem
- Milestone API Tests
- Task Workflow & Groups
- FilterBar.svelte
- Task Copy Tests
- TaskNote
- TaskResponse
- HttpResponseMessage
- Rank & Ordering Tests
- FakeMilestoneRepository
- WaitingAndReviewApiTests
- ImportNames
- Bulk Complete API Tests
- Task Patch Tests
- ImportTaskRequest
- task-popover.svelte.ts
- DTO Namespace Imports
- GroupMap.svelte
- Rect
- README Concepts
- package.json
- Import API Tests
- Group
- map.svelte.ts
- data.svelte.ts
- TaskTracker.Api.Model
- Task Service Recurrence Tests
- TestSqlServer.CreateDatabaseAsync
- regions.ts
- Task
- TasksApiTests.Create
- TaskCard.svelte
- TaskWorkflow.MoveInListAsync
- TaskDbContext
- colors.ts
- viewport.ts
- pointer.svelte.test.ts
- GroupRequest
- groups-layout.ts
- StatusMovesWorkflowTests
- Test Infrastructure Imports
- TaskWorkflow.CopyAsync
- CreateDoneApiTests
- IClassFixture
- ProgressAndAssigneeRuleTests
- TaskTracker.Api.Data
- drag.ts
- touch-drag.ts
- GroupRepository.cs
- HardenedApiFactory
- CompletionsApiTests
- MilestoneWorkflowTests
- LocationApiTests
- lib/calendar.ts
- status-changes.svelte.ts
- Milestone
- IReadOnlyList
- IEnumerable
- Import Input Formatter
- Dashboard.svelte
- map.test.ts
- TaskPatchRequest
- NuGet Packages
- manage.svelte.ts
- Web app structure and first screens
- Links.svelte
- Launch Settings
- AccountSignInTests
- MilestoneRequest
- GroupWorkflowTests
- TaskInput
- RemindersApiTests
- TaskPatchDtoTests
- TaskWorkflow
- alerts.svelte.ts
- TaskWorkflow.CompleteManyAsync
- IReadOnlyCollection
- compilerOptions
- offline.ts
- HardenedApiFactory.InitializeAsync
- Copilot Instructions
- License
- DateTime
- AppPopover.svelte
- task-popover.svelte.ts
- HashSet
- LinkDto
- CurrentUser.cs
- Web: open, edit and move tasks
- compilerOptions
- ReminderRuleTests
- ShortcutTip.svelte
- card-content.ts
- HttpClient
- DateTime
- BatchOrder.Sort
- client.ts
- RecurrenceLimitTests
- TaskPersistenceTests
- schema.d.ts
- ApiFixture.cs
- microsoft_aspnetcore_mvc
- LinksApiTests
- sw.ts
- CLAUDE.md
- notify.ts
- createEditor
- theme.svelte.ts
- alerts.ts
- TaskCompletion
- ApiKeyAuthorizationHandler
- tsconfig.json
- README.md
- ConcurrencyApiTests
- ApiKeyAuthenticationHandler
- Web: the task window and quick add
- TimeProvider
- ErrorHandlingExtensions.AddApiErrorHandling
- TaskSort
- API V0.3.0: subtask counts, locations, calendar
- WebAppHosting
- Web: subtasks
- RateLimitOptions
- memory
- Review Focus
- HardenedApiFactory.ConfigureWebHost
- LinkDto
- RepeatFrom
- SearchScope
- Options
- reportTo
- TagResponse
- MilestoneWorkflow

## God Nodes (most connected - your core abstractions)
1. `TaskItem` - 185 edges
2. `TaskResponse` - 154 edges
3. `TasksApiTests` - 140 edges
4. `TaskTracker.Api.Model` - 105 edges
5. `TaskWorkflow` - 93 edges
6. `vitest` - 93 edges
7. `TaskTracker.Api.Dtos` - 86 edges
8. `FakeTaskRepository` - 82 edges
9. `Task` - 78 edges
10. `MilestonesApiTests` - 72 edges

## Surprising Connections (you probably didn't know these)
- `Task 1: Counting` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-subtasks.md → TaskTracker.Web/src/api/tasks.ts
- `Task 5: Form and patch (pure)` --references--> `rebase()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/task-edit.ts
- `Task 4: Status moves (pure)` --references--> `buttonsFor()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/status-moves.ts
- `Task 10: Board drag` --references--> `askWait()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/state/status-changes.svelte.ts
- `Constraints` --references--> `UnauthorizedError`  [INFERRED]
  docs/superpowers/specs/2026-11-30-web-app-structure-design.md → TaskTracker.Web/src/api/client.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (140 total, 39 thin omitted)

### Community 0 - "vitest"
Cohesion: 0.05
Nodes (49): vitest, busy, email, error, { onsignedin }, password, submit(), createFeedAddress() (+41 more)

### Community 1 - "ActionResult"
Cohesion: 0.10
Nodes (9): ApiControllerBase, GroupsController, MilestonesController, NotesController, TasksController, Now, BulkTasksResponse, CompletionRequest (+1 more)

### Community 2 - "BoardColumn.svelte"
Cohesion: 0.03
Nodes (110): Task 12: Board view, Task 9: The popovers, NewTask, Status, { status, size = 16 }, appendPage(), BOARD_STATUSES, BoardSort (+102 more)

### Community 3 - "TaskItem"
Cohesion: 0.03
Nodes (47): TaskMappings, UpdateTaskRequest, Status, WaitRequest, FollowUpDate, WaitingOn, ETags, HistoryModel (+39 more)

### Community 5 - "Task Workflow & Groups"
Cohesion: 0.11
Nodes (3): SetTaskGroupsRequest, GroupIds, TaskWorkflowTests

### Community 6 - "FilterBar.svelte"
Cohesion: 0.03
Nodes (95): Task 3: View and filter logic (pure), band, { priority }, addressOf(), dayIn(), DUE_NAMES, filterFromAddress(), idIn() (+87 more)

### Community 7 - "Task Copy Tests"
Cohesion: 0.06
Nodes (17): CopyTaskResponse, ImportResponse, CalendarWithAuthTests, Factory, CopyApiTests, CorsDefaultTests, Factory, FixedWindowRateLimitTests (+9 more)

### Community 8 - "TaskNote"
Cohesion: 0.21
Nodes (3): NoteListResponse, NoteResponse, NotesApiTests

### Community 9 - "TaskResponse"
Cohesion: 0.15
Nodes (3): TaskListResponse, TaskResponse, RankApiTests

### Community 12 - "FakeMilestoneRepository"
Cohesion: 0.10
Nodes (8): IMilestoneRepository, MilestoneRepository, FakeMilestoneRepository, All, GroupIds, Notes, Saves, Tasks

### Community 14 - "ImportNames"
Cohesion: 0.12
Nodes (7): GroupName, MilestoneName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 15 - "Bulk Complete API Tests"
Cohesion: 0.09
Nodes (5): AccountEndpoints, CommandCounter, Count, BulkCompleteApiTests, SaveGate

### Community 17 - "ImportTaskRequest"
Cohesion: 0.06
Nodes (38): ImportNoteRequest, Body, CreatedAt, Kind, ImportRequest, CreateMissing, Tasks, ImportTaskRequest (+30 more)

### Community 18 - "task-popover.svelte.ts"
Cohesion: 0.09
Nodes (16): SetTaskMilestoneRequest, MilestoneId, SaveGuard, ServiceProblem, Detail, Errors, Kind, Title (+8 more)

### Community 19 - "DTO Namespace Imports"
Cohesion: 0.07
Nodes (7): TaskTracker.Api.Dtos, MovePosition, First, Last, NoteMappings, ReachMilestoneRequest, MoveOpenTasksTo

### Community 20 - "GroupMap.svelte"
Cohesion: 0.04
Nodes (67): expired, {
    message,
    lasting = false,
    onundo,
    shortcut,
  }, FADE_MS, isTextEntry(), aboveLabelWidth(), boxLabelArea(), drawOrder(), groupCss() (+59 more)

### Community 21 - "Rect"
Cohesion: 0.13
Nodes (6): Rect, Taken, Camera, step(), reducedMotion(), wheel()

### Community 22 - "README Concepts"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.06
Nodes (35): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+27 more)

### Community 25 - "Group"
Cohesion: 0.05
Nodes (23): GroupMappings, Group, Archived, Color, Description, Id, Links, Name (+15 more)

### Community 26 - "map.svelte.ts"
Cohesion: 0.04
Nodes (97): Task 6: Hints and loading rules (pure), TaskQuery, combineQueries(), browserStorage(), coversExactly(), isRect(), loadLayout(), saveLayout() (+89 more)

### Community 27 - "data.svelte.ts"
Cohesion: 0.05
Nodes (46): Task 8: App shell, svelte, load(), onkeydown(), onsignedin(), empty, hasGroups, show (+38 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.12
Nodes (5): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Service, TaskTracker.Api.Repositories

### Community 31 - "regions.ts"
Cohesion: 0.13
Nodes (22): Task 3: Group layout, Block, cardBlock(), chainsOf(), join(), order(), root(), cleanWeight() (+14 more)

### Community 32 - "Task"
Cohesion: 0.05
Nodes (11): SetTaskAssigneeRequest, Assignee, Program, ApiFixture, Clock, Commands, SaveGate, AuthOffTests (+3 more)

### Community 34 - "TaskCard.svelte"
Cohesion: 0.04
Nodes (54): Global Constraints, Web Group map: Implementation Plan, Global Constraints, Review Focus, Task 1: Counting, Task 2: "2 of 5" on cards, Task 5: Records, Web subtasks Implementation Plan (+46 more)

### Community 35 - "TaskWorkflow.MoveInListAsync"
Cohesion: 0.14
Nodes (11): MoveTaskRequest, After, Before, Position, Ranks, ProblemKind, Conflict, NotFound (+3 more)

### Community 36 - "TaskDbContext"
Cohesion: 0.10
Nodes (12): TaskDbContext, CalendarFeeds, Completions, Dependencies, Milestones, Notes, TaskGroups, Tasks (+4 more)

### Community 37 - "colors.ts"
Cohesion: 0.08
Nodes (37): Task 4: Colours and marks (pure), Task 9: Shared components, colors, { groups, size = 16 }, names, chromaOf(), closestGroup(), colorDistance() (+29 more)

### Community 38 - "viewport.ts"
Cohesion: 0.08
Nodes (54): Task 8: Map view (rendering, pan, zoom, key, minimap), CARD_ZOOM, coastStep(), distance(), FIT_PADDING, FLIGHT_MS, flightAt(), focusRect() (+46 more)

### Community 39 - "pointer.svelte.test.ts"
Cohesion: 0.07
Nodes (25): PanSample, groupParents(), selectMany(), pointIn(), browser, Gesture, MapPointer, modified() (+17 more)

### Community 40 - "GroupRequest"
Cohesion: 0.23
Nodes (4): SetTaskLinksRequest, Links, Link, LinksRuleTests

### Community 41 - "groups-layout.ts"
Cohesion: 0.05
Nodes (69): Task 1: Geometry, Task 2: Regions (where a card may go), Task 4: Placing cards, Task 2: Tall cards on the map, depth(), area(), carve(), cellsIn() (+61 more)

### Community 42 - "StatusMovesWorkflowTests"
Cohesion: 0.09
Nodes (11): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+3 more)

### Community 44 - "TaskWorkflow.CopyAsync"
Cohesion: 0.08
Nodes (22): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, TaskDependency (+14 more)

### Community 46 - "IClassFixture"
Cohesion: 0.12
Nodes (3): AuthOnTests, CorsAllowListTests, ETagTests

### Community 47 - "ProgressAndAssigneeRuleTests"
Cohesion: 0.19
Nodes (5): CreateTaskRequest, CompletedAt, CreatedAt, Status, ProgressAndAssigneeRuleTests

### Community 49 - "drag.ts"
Cohesion: 0.09
Nodes (30): DRAG_THRESHOLD, dragNote(), DropPreview, dropText(), echoNotes(), EDGE_SPEED, EDGE_ZONE, edgeVelocity() (+22 more)

### Community 50 - "touch-drag.ts"
Cohesion: 0.08
Nodes (18): edgeScroll(), HOLD_MS, HOLD_SLOP, moved(), Point, at(), card, held() (+10 more)

### Community 52 - "HardenedApiFactory"
Cohesion: 0.12
Nodes (11): AuthEnvironmentVariableStyleTests, Factory, Factory, AllowedHostsTests, Factory, HardenedApiFactory, Logs, TimeZoneConfigurationTests (+3 more)

### Community 55 - "LocationApiTests"
Cohesion: 0.09
Nodes (3): CalendarApiTests, LocationApiTests, SubtaskCountApiTests

### Community 56 - "lib/calendar.ts"
Cohesion: 0.12
Nodes (18): CalendarEvent, details(), eventsOf(), feedAddress(), FeedDates, googleLink(), onlyOnThisNetwork(), OUTLOOK_HOSTS (+10 more)

### Community 57 - "status-changes.svelte.ts"
Cohesion: 0.04
Nodes (123): Task 3: Loading and writing, Task 4: The popover, Task 6: Status changes with undo, Task 7: The open task, addNote(), completeTask(), Completion, CopyOptions (+115 more)

### Community 58 - "Milestone"
Cohesion: 0.10
Nodes (11): Milestone, Description, GroupId, Id, Kind, Name, OwnerId, ReachedAt (+3 more)

### Community 59 - "IReadOnlyList"
Cohesion: 0.07
Nodes (22): NoteRequest, Body, Kind, NoteKind, Decision, Feedback, Log, TaskNote (+14 more)

### Community 61 - "Import Input Formatter"
Cohesion: 0.12
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "Dashboard.svelte"
Cohesion: 0.08
Nodes (43): Task 11: Dashboard view, Task 6: Dashboard and Board logic (pure), Task 7: Map state (layout, tasks, stats), listGroups(), Seen, stubApi(), countTasks(), OPEN_STATUSES (+35 more)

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
Nodes (91): Constraints, ifMatch(), deleteGroup(), getGroup(), updateGroup(), writing(), deleteMilestone(), getMilestone() (+83 more)

### Community 67 - "Web app structure and first screens"
Cohesion: 0.11
Nodes (17): Anti-goals, API changes that may come later (not in this round, ask the owner first), Approaches, Decided by the owner, Folder structure, Folders, routing and state (my calls, not discussed with the owner), Goals, Group map behaviour (+9 more)

### Community 68 - "Links.svelte"
Cohesion: 0.18
Nodes (12): add(), check(), clean(), draft, editing, label, links, problem (+4 more)

### Community 69 - "Launch Settings"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 71 - "MilestoneRequest"
Cohesion: 0.12
Nodes (12): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate (+4 more)

### Community 72 - "GroupWorkflowTests"
Cohesion: 0.12
Nodes (10): GroupRequest, Archived, Color, Description, Links, Name, ParentId, GroupTaskCount (+2 more)

### Community 73 - "TaskInput"
Cohesion: 0.06
Nodes (30): BulkCompleteRequest, Ids, Note, SetTaskBlockedByRequest, BlockedBy, TaskInput, Assignee, BlockedBy (+22 more)

### Community 76 - "TaskWorkflow"
Cohesion: 0.09
Nodes (19): ValidationErrors, IsEmpty, Messages, TaskWorkflow, ImportNode, Blockers, Children, GroupIds (+11 more)

### Community 77 - "alerts.svelte.ts"
Cohesion: 0.16
Nodes (14): checkReminders(), Deps, dueBetween(), Permission, permissionNow(), POLL_MS, readLast(), real (+6 more)

### Community 78 - "TaskWorkflow.CompleteManyAsync"
Cohesion: 0.18
Nodes (4): FinishOutcome, IOpenWork, Refusal, BulkCompleteWorkflowTests

### Community 79 - "IReadOnlyCollection"
Cohesion: 0.04
Nodes (21): TagsController, Groups, CompletionPage, ITaskRepository, TaskRank, TaskRepository, CurrentOwnerId, BatchOpenWork (+13 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 81 - "offline.ts"
Cohesion: 0.11
Nodes (19): after(), CACHED_HEADER, CacheLike, createData(), forget(), keep(), respond(), createPages() (+11 more)

### Community 82 - "HardenedApiFactory.InitializeAsync"
Cohesion: 0.22
Nodes (3): AccountTool, AppUser, AccountsTests

### Community 85 - "DateTime"
Cohesion: 0.15
Nodes (3): LastOccurrenceException, TaskService, Step

### Community 86 - "AppPopover.svelte"
Cohesion: 0.16
Nodes (14): focus(), on, sent, test(), switchOff(), switchOn(), alerts, switchAlertsOff() (+6 more)

### Community 87 - "task-popover.svelte.ts"
Cohesion: 0.05
Nodes (74): Task 10: Add popovers and Filter popover, Task 5: Form drafts and validation (pure), createGroup(), createMilestone(), NewMilestone, { size = 14 }, dayLabel(), DayPick (+66 more)

### Community 88 - "HashSet"
Cohesion: 0.06
Nodes (8): GroupMembership, GroupTree, GroupTaskCounts, ParentLink, TagCount, TaskFilter, TaskPage, TaskTree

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

### Community 93 - "ReminderRuleTests"
Cohesion: 0.16
Nodes (9): ReminderDto, MinutesBefore, Of, ReminderMappings, Reminder, ReminderAnchor, Due, Scheduled (+1 more)

### Community 94 - "ShortcutTip.svelte"
Cohesion: 0.22
Nodes (13): { combo }, Combo, comboOf(), KEY_NAMES, ShortcutGroup, SHORTCUTS, tipName(), hide() (+5 more)

### Community 95 - "card-content.ts"
Cohesion: 0.16
Nodes (10): CardContent, cardContent(), cardRows(), EXTRA_LINES, showsContent(), Source, link, groupWeights() (+2 more)

### Community 97 - "DateTime"
Cohesion: 0.06
Nodes (15): CalendarController, ServiceResultExtensions, CalendarFeedResponse, CalendarTokenResponse, HistoryRequest, CompletedAt, CreatedAt, CalendarRepository (+7 more)

### Community 99 - "client.ts"
Cohesion: 0.05
Nodes (70): Global Constraints, Review Focus, Task 13: Final check and graph, Task 2: API layer, Task 7: Shared state, Web app shell, popovers, Dashboard and Board: Implementation Plan, Review Focus, Task 10: Selecting and dragging in the view (+62 more)

### Community 101 - "TaskPersistenceTests"
Cohesion: 0.18
Nodes (4): TaskGroup, GroupId, TaskId, TaskPersistenceTests

### Community 102 - "schema.d.ts"
Cohesion: 0.06
Nodes (60): RFC-7396, Task 1: Branch, folder skeleton, move Login, ✓ Task 1: Form rules, components, $defs, operations, paths, webhooks (+52 more)

### Community 103 - "ApiFixture.cs"
Cohesion: 0.40
Nodes (4): Decided, Intent, My calls, Web: top bar, filters, dashboard and add forms

### Community 104 - "microsoft_aspnetcore_mvc"
Cohesion: 0.08
Nodes (5): TaskTracker.Api.Hardening, TaskTracker.Api.Controllers, TaskTracker.Api.Formatters, ApiKeyDefaults, RateLimitHardening

### Community 107 - "sw.ts"
Cohesion: 0.17
Nodes (10): DATA_CACHE, data, ExtendableEvent, FetchEvent, kept(), NotificationEvent, pages, shell (+2 more)

### Community 109 - "notify.ts"
Cohesion: 0.23
Nodes (4): Client, Clients, OPEN_TASK, openFor()

### Community 110 - "createEditor"
Cohesion: 0.29
Nodes (15): loadReference(), createEditor(), clear(), close(), copy(), discard(), gone(), keep() (+7 more)

### Community 111 - "theme.svelte.ts"
Cohesion: 0.22
Nodes (10): readStored(), writeStored(), setBoardSort(), apply(), chooseTheme(), Theme, theme, THEME_LABELS (+2 more)

### Community 112 - "alerts.ts"
Cohesion: 0.21
Nodes (12): Alert, alertsFor(), alertWindow(), bodyOf(), CATCH_UP_MS, gather(), MOST_AT_ONCE, pad() (+4 more)

### Community 113 - "TaskCompletion"
Cohesion: 0.14
Nodes (11): CompletionListResponse, CompletionMappings, CompletionResponse, TaskCompletion, CompletedAt, DueDate, Id, Note (+3 more)

### Community 118 - "README.md"
Cohesion: 0.40
Nodes (4): Folder guide, Opening, editing and moving tasks, TaskTracker.Web, The Group map

### Community 119 - "ConcurrencyApiTests"
Cohesion: 0.12
Nodes (4): DbErrors, GroupResponse, ConcurrencyApiTests, ListLogger

### Community 120 - "ApiKeyAuthenticationHandler"
Cohesion: 0.08
Nodes (9): AccountDefaults, AccountsExtensions, ApiKeyAuthenticationHandler, ApiKeyExtensions, ApiKeyStore, Count, Enabled, ConfigList (+1 more)

### Community 121 - "Web: the task window and quick add"
Cohesion: 0.25
Nodes (7): Anti-goals, Approaches, Goals, Intent and why, Non-goals, Rules the builder must keep, Web: the task window and quick add

### Community 122 - "TimeProvider"
Cohesion: 0.07
Nodes (18): TimeZoneHardening, ZonedTimeProvider, LocalTimeZone, TimestampFrequency, RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs, TestClock (+10 more)

### Community 124 - "TaskSort"
Cohesion: 0.17
Nodes (11): SortOrder, Asc, Desc, TaskSort, CreatedAt, DueDate, Priority, Rank (+3 more)

### Community 125 - "API V0.3.0: subtask counts, locations, calendar"
Cohesion: 0.18
Nodes (10): Anti-goals, API V0.3.0: subtask counts, locations, calendar, Approaches, Behaviour, Data, Goals, Intent and why, My calls (not discussed with the owner) (+2 more)

### Community 127 - "WebAppHosting"
Cohesion: 0.24
Nodes (3): TaskTracker.Api.Hosting, CorsHardening, WebAppHosting

### Community 128 - "Web: subtasks"
Cohesion: 0.22
Nodes (8): Anti-goals, Approaches, Behaviour, Goals, Intent and why, Non-goals, Web: subtasks, What is left to the builder

### Community 129 - "RateLimitOptions"
Cohesion: 0.29
Nodes (7): RateLimitOptions, Enabled, Mode, PermitLimit, QueueLimit, SegmentsPerWindow, WindowSeconds

### Community 131 - "Review Focus"
Cohesion: 0.18
Nodes (10): Global Constraints, Review Focus, Task 10: Board drag, Task 11: End to end, notes, review, Task 1: Card content, Task 3: API calls, Task 4: Status moves (pure), Task 5: Form and patch (pure) (+2 more)

### Community 133 - "LinkDto"
Cohesion: 0.29
Nodes (5): LinkDto, Label, ThumbnailUrl, Url, LinkMappings

### Community 134 - "RepeatFrom"
Cohesion: 0.67
Nodes (3): RepeatFrom, Completion, Schedule

### Community 135 - "SearchScope"
Cohesion: 0.50
Nodes (3): SearchScope, Title, TitleAndDescription

## Knowledge Gaps
- **350 isolated node(s):** `Now`, `Note`, `LocalTimeZone`, `RFC-7396`, `Status` (+345 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1346 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **39 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StatusType` connect `StatusMovesWorkflowTests` to `ActionResult`, `TaskItem`, `client.ts`, `Task Workflow & Groups`, `TaskWorkflow.MoveInListAsync`, `Rank & Ordering Tests`, `TaskWorkflow`, `TaskWorkflow.CopyAsync`, `CreateDoneApiTests`, `ProgressAndAssigneeRuleTests`, `Bulk Complete API Tests`, `WaitingAndReviewApiTests`, `task-popover.svelte.ts`, `DTO Namespace Imports`, `IClassFixture`, `MilestoneWorkflowTests`, `HashSet`, `Task Service Recurrence Tests`?**
  _High betweenness centrality (0.224) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Now`, `Note`, `LocalTimeZone` to the rest of the system?**
  _350 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `vitest` be split into smaller, more focused modules?**
  _Cohesion score 0.050580997949419004 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `client.ts` to `vitest`, `status-changes.svelte.ts`, `StatusMovesWorkflowTests`, `manage.svelte.ts`?**
  _High betweenness centrality (0.222) - this node is a cross-community bridge._
- **Should `ActionResult` be split into smaller, more focused modules?**
  _Cohesion score 0.09787765293383272 - nodes in this community are weakly interconnected._
- **Why does `Task 5: Form drafts and validation (pure)` connect `task-popover.svelte.ts` to `GroupWorkflowTests`, `manage.svelte.ts`, `client.ts`, `MilestoneRequest`?**
  _High betweenness centrality (0.219) - this node is a cross-community bridge._