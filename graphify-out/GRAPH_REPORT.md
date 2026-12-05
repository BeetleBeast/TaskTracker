# Graph Report - TaskTracker  (2026-12-05)

## Corpus Check
- 415 files · ~328,032 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 5051 nodes · 18246 edges · 138 communities (96 shown, 42 thin omitted)
- Extraction: 93% EXTRACTED · 7% INFERRED · 0% AMBIGUOUS · INFERRED: 1361 edges (avg confidence: 0.85)
- Token cost: 109,739 input · 0 output

## Graph Freshness
- Built from commit: `f425dc24`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- health.svelte.ts
- ActionResult
- BoardColumn.svelte
- TaskItem
- Milestone API Tests
- Task Workflow & Groups
- vitest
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
- HttpClient
- README Concepts
- package.json
- Import API Tests
- Group
- map.svelte.ts
- SearchBox.svelte
- TaskTracker.Api.Model
- Task Service Recurrence Tests
- TestSqlServer.CreateDatabaseAsync
- regions.ts
- Task
- TasksApiTests.Create
- lib/groups.ts
- HashSet
- Func
- colors.ts
- viewport.ts
- pointer.svelte.test.ts
- GroupRequest
- groups-layout.ts
- StatusMovesWorkflowTests
- Test Infrastructure Imports
- CopyTaskRequest
- CreateDoneApiTests
- IClassFixture
- ProgressAndAssigneeRuleTests
- TaskTracker.Api.Data
- drag.ts
- AccountSignInTests
- GroupRepository.cs
- HardenedApiFactory
- CompletionsApiTests
- MilestoneWorkflowTests
- LocationApiTests
- CalendarPopover.svelte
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
- TaskWorkflow.ImportAsync
- MilestoneRequest
- HardenedApiFactory.InitializeAsync
- TaskInput
- RemindersApiTests
- ImportNoteRequest
- ImportNode
- microsoft_aspnetcore_mvc
- StatusType
- IReadOnlyCollection
- compilerOptions
- TaskPatchDtoTests
- CalendarApiTests
- Copilot Instructions
- License
- DateTime
- vitest
- App.svelte
- card-content.ts
- LinkDto
- CurrentUser.cs
- Web: open, edit and move tasks
- compilerOptions
- ReminderRuleTests
- ShortcutTip.svelte
- GroupRect.svelte
- TaskCard.svelte
- DateTime
- BatchOrder.Sort
- group-changes.svelte.ts
- RecurrenceLimitTests
- NoteWorkflow.AddAsync
- schema.d.ts
- ApiFixture.cs
- ApiKeyAuthentication.cs
- LinksApiTests
- CopyNode
- TaskWorkflow.CopyAsync
- CLAUDE.md
- TaskWorkflow.FinishInMemoryAsync
- IConfiguration
- TaskMappings
- HardeningExtensions.UseApiHardening
- BlockedByField.svelte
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
- SetTaskGroupsRequest
- WebAppHosting
- Web: subtasks
- RateLimitOptions
- reportTo
- ETags.Version
- RateLimitBeforeAuthTests
- RepeatFrom
- SearchScope
- RateLimitOffTests
- SlidingWindowRateLimitTests

## God Nodes (most connected - your core abstractions)
1. `TaskItem` - 185 edges
2. `TaskResponse` - 154 edges
3. `TasksApiTests` - 140 edges
4. `TaskTracker.Api.Model` - 105 edges
5. `TaskWorkflow` - 93 edges
6. `TaskTracker.Api.Dtos` - 86 edges
7. `vitest` - 83 edges
8. `FakeTaskRepository` - 82 edges
9. `Task` - 74 edges
10. `MilestonesApiTests` - 72 edges

## Surprising Connections (you probably didn't know these)
- `Task 5: Form and patch (pure)` --references--> `rebase()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/task-edit.ts
- `Task 1: Counting` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-subtasks.md → TaskTracker.Web/src/api/tasks.ts
- `Task 4: Status moves (pure)` --references--> `buttonsFor()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/status-moves.ts
- `Task 2: "2 of 5" on cards` --references--> `progressLabel()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-subtasks.md → TaskTracker.Web/src/lib/subtasks.ts
- `Task 9: The popovers` --references--> `TaskForm`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/task-edit.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (138 total, 42 thin omitted)

### Community 0 - "health.svelte.ts"
Cohesion: 0.14
Nodes (13): busy, email, error, { onsignedin }, password, submit(), diagnose(), Problem (+5 more)

### Community 1 - "ActionResult"
Cohesion: 0.08
Nodes (13): ApiControllerBase, CalendarController, GroupsController, MilestonesController, NotesController, ServiceResultExtensions, TagsController, TasksController (+5 more)

### Community 2 - "BoardColumn.svelte"
Cohesion: 0.03
Nodes (91): Task 9: The popovers, Status, Task, { status, size = 16 }, draggedTasks(), dropTarget(), loaded, moveChoices() (+83 more)

### Community 3 - "TaskItem"
Cohesion: 0.03
Nodes (44): TaskDbContext, Completions, Dependencies, Groups, Milestones, Notes, TaskGroups, Tasks (+36 more)

### Community 5 - "Task Workflow & Groups"
Cohesion: 0.06
Nodes (16): MovePosition, First, Last, MoveTaskRequest, After, Before, Position, Ranks (+8 more)

### Community 6 - "vitest"
Cohesion: 0.04
Nodes (39): groups, task, BoardSort, readStored(), memory(), writeStored(), {
    title,
    onclose,
    children,
    size = 'narrow',
  }, titleId (+31 more)

### Community 7 - "Task Copy Tests"
Cohesion: 0.10
Nodes (6): CompletionListResponse, CompletionMappings, CompletionResponse, CopyTaskResponse, ImportResponse, CopyApiTests

### Community 8 - "TaskNote"
Cohesion: 0.13
Nodes (5): NoteListResponse, NoteResponse, AuthOffTests, CorsDefaultTests, NotesApiTests

### Community 9 - "TaskResponse"
Cohesion: 0.15
Nodes (3): TaskListResponse, TaskResponse, RankApiTests

### Community 11 - "Rank & Ordering Tests"
Cohesion: 0.08
Nodes (11): CreateTaskRequest, CompletedAt, CreatedAt, Status, UpdateTaskRequest, Status, HistoryModel, CompletedAt (+3 more)

### Community 12 - "FakeMilestoneRepository"
Cohesion: 0.08
Nodes (10): IMilestoneRepository, MilestoneRepository, MilestoneWorkflow, Now, FakeMilestoneRepository, All, GroupIds, Notes (+2 more)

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
Nodes (20): SetTaskMilestoneRequest, MilestoneId, ServiceProblem, Detail, Errors, Kind, Title, ServiceResult (+12 more)

### Community 19 - "DTO Namespace Imports"
Cohesion: 0.08
Nodes (3): TaskTracker.Api.Dtos, ReachMilestoneRequest, MoveOpenTasksTo

### Community 20 - "GroupMap.svelte"
Cohesion: 0.05
Nodes (44): expired, {
    message,
    lasting = false,
    onundo,
    shortcut,
  }, isTextEntry(), ARROW_KEYS, mapShortcut(), selectionBounds(), Shortcut, free (+36 more)

### Community 22 - "README Concepts"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.07
Nodes (34): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+26 more)

### Community 25 - "Group"
Cohesion: 0.04
Nodes (32): GroupMappings, GroupRequest, Archived, Color, Description, Links, Name, ParentId (+24 more)

### Community 26 - "map.svelte.ts"
Cohesion: 0.04
Nodes (93): Task 8: Map view (rendering, pan, zoom, key, minimap), drawnParents(), browserStorage(), coversExactly(), isRect(), loadLayout(), saveLayout(), structureKey() (+85 more)

### Community 27 - "SearchBox.svelte"
Cohesion: 0.10
Nodes (26): matchGroups(), notFoundText(), offMapReason(), quoted(), resultHint(), Searched, task, buttons() (+18 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.11
Nodes (5): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Service, TaskTracker.Api.Repositories

### Community 31 - "regions.ts"
Cohesion: 0.08
Nodes (35): Review Focus, Task 12: Final check and notes, Task 3: Group layout, Task 4: Placing cards, Task 5: Viewport maths, Block, cardBlock(), chainsOf() (+27 more)

### Community 32 - "Task"
Cohesion: 0.05
Nodes (9): Program, ApiFixture, Clock, Commands, SaveGate, OperabilityApiTests, ProgressAndAssigneeApiTests, RecurrenceLimitApiTests (+1 more)

### Community 34 - "lib/groups.ts"
Cohesion: 0.09
Nodes (26): Global Constraints, Web Group map: Implementation Plan, Milestone, archived, groups, chosenGroupNames(), chosenMilestoneName(), GroupRow (+18 more)

### Community 35 - "HashSet"
Cohesion: 0.13
Nodes (6): HistoryRequest, CompletedAt, CreatedAt, GroupLink, GroupMembership, GroupTree

### Community 36 - "Func"
Cohesion: 0.10
Nodes (4): DbErrors, ListLoggerProvider, ListLogger, WebRootFilter

### Community 37 - "colors.ts"
Cohesion: 0.08
Nodes (37): Task 4: Colours and marks (pure), Task 9: Shared components, colors, { groups, size = 16 }, names, chromaOf(), closestGroup(), colorDistance() (+29 more)

### Community 38 - "viewport.ts"
Cohesion: 0.05
Nodes (61): CARD_ZOOM, coastStep(), distance(), FIT_PADDING, FLIGHT_MS, flightAt(), focusRect(), gesture() (+53 more)

### Community 39 - "pointer.svelte.test.ts"
Cohesion: 0.08
Nodes (20): screenToWorld(), groupParents(), pointIn(), zoomTarget(), MapPointer, modified(), PointerHost, at() (+12 more)

### Community 40 - "GroupRequest"
Cohesion: 0.18
Nodes (8): LinkDto, Label, ThumbnailUrl, Url, SetTaskLinksRequest, Links, Link, LinksRuleTests

### Community 41 - "groups-layout.ts"
Cohesion: 0.05
Nodes (72): Task 1: Geometry, Task 2: Regions (where a card may go), aboveLabelWidth(), boxLabelArea(), drawOrder(), depth(), groupCss(), labelArea() (+64 more)

### Community 42 - "StatusMovesWorkflowTests"
Cohesion: 0.14
Nodes (4): WaitRequest, FollowUpDate, WaitingOn, StatusMovesWorkflowTests

### Community 44 - "CopyTaskRequest"
Cohesion: 0.17
Nodes (11): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, TaskDependency (+3 more)

### Community 46 - "IClassFixture"
Cohesion: 0.09
Nodes (6): AuthOnTests, CalendarWithAuthTests, Factory, CorsAllowListTests, ETagTests, FixedWindowRateLimitTests

### Community 47 - "ProgressAndAssigneeRuleTests"
Cohesion: 0.21
Nodes (3): SetTaskAssigneeRequest, Assignee, ProgressAndAssigneeRuleTests

### Community 48 - "TaskTracker.Api.Data"
Cohesion: 0.07
Nodes (4): TaskTracker.Api.Infrastructure, TaskTracker.Api.Data, GroupTaskCounts, SaveGuard

### Community 49 - "drag.ts"
Cohesion: 0.09
Nodes (29): DRAG_THRESHOLD, dragNote(), DropPreview, dropText(), echoNotes(), EDGE_SPEED, EDGE_ZONE, edgeVelocity() (+21 more)

### Community 52 - "HardenedApiFactory"
Cohesion: 0.09
Nodes (14): AuthEnvironmentVariableStyleTests, Factory, Factory, AllowedHostsTests, Factory, Factory, HardenedApiFactory, Logs (+6 more)

### Community 56 - "CalendarPopover.svelte"
Cohesion: 0.13
Nodes (21): createFeedAddress(), deleteFeed(), getFeedStatus(), FeedDates, address, ask(), confirming, copied (+13 more)

### Community 57 - "status-changes.svelte.ts"
Cohesion: 0.03
Nodes (138): Task 2: API layer, Task 7: Shared state, Task 7: Map state (layout, tasks, stats), Task 3: Loading and writing, Task 4: The popover, Task 6: Status changes with undo, Task 7: The open task, Constraints (+130 more)

### Community 58 - "Milestone"
Cohesion: 0.11
Nodes (11): Milestone, Description, GroupId, Id, Kind, Name, OwnerId, ReachedAt (+3 more)

### Community 59 - "IReadOnlyList"
Cohesion: 0.09
Nodes (14): NoteMappings, TaskNote, Body, CreatedAt, Id, Kind, TaskId, INoteRepository (+6 more)

### Community 61 - "Import Input Formatter"
Cohesion: 0.17
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "Dashboard.svelte"
Cohesion: 0.03
Nodes (104): Global Constraints, Review Focus, Task 11: Dashboard view, Task 12: Board view, Task 13: Final check and graph, Task 3: View and filter logic (pure), Task 6: Dashboard and Board logic (pure), Web app shell, popovers, Dashboard and Board: Implementation Plan (+96 more)

### Community 63 - "map.test.ts"
Cohesion: 0.14
Nodes (21): gate(), group(), groupOf(), instantApi(), isCount(), isSample(), json(), laidOut() (+13 more)

### Community 64 - "TaskPatchRequest"
Cohesion: 0.07
Nodes (26): TaskPatchRequest, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, Latitude (+18 more)

### Community 65 - "NuGet Packages"
Cohesion: 0.12
Nodes (15): coverlet.collector (6.0.2), Ical.Net (5.2.4), Microsoft.AspNetCore.Identity.EntityFrameworkCore (9.0.23), Microsoft.AspNetCore.Mvc.Testing (9.0.23), Microsoft.AspNetCore.OpenApi (9.0.22), Microsoft.EntityFrameworkCore.SqlServer (9.0.23), Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore (9.0.23), Microsoft.NET.Test.Sdk (17.12.0) (+7 more)

### Community 66 - "manage.svelte.ts"
Cohesion: 0.02
Nodes (159): Task 10: Add popovers and Filter popover, Task 5: Form drafts and validation (pure), createGroup(), deleteGroup(), getGroup(), listGroups(), Seen, stubApi() (+151 more)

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

### Community 71 - "MilestoneRequest"
Cohesion: 0.12
Nodes (12): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate (+4 more)

### Community 72 - "HardenedApiFactory.InitializeAsync"
Cohesion: 0.22
Nodes (3): AccountTool, AppUser, AccountsTests

### Community 73 - "TaskInput"
Cohesion: 0.07
Nodes (25): TaskInput, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, Latitude (+17 more)

### Community 75 - "ImportNoteRequest"
Cohesion: 0.40
Nodes (4): ImportNoteRequest, Body, CreatedAt, Kind

### Community 76 - "ImportNode"
Cohesion: 0.13
Nodes (14): ImportNode, Blockers, Children, GroupIds, Index, Key, MilestoneId, Parent (+6 more)

### Community 78 - "StatusType"
Cohesion: 0.15
Nodes (10): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+2 more)

### Community 79 - "IReadOnlyCollection"
Cohesion: 0.04
Nodes (28): CompletionPage, ITaskRepository, ParentLink, TagCount, TaskDependencyView, Blocked, SubtaskCount, SubtasksDone (+20 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 85 - "DateTime"
Cohesion: 0.15
Nodes (3): LastOccurrenceException, TaskService, Step

### Community 86 - "vitest"
Cohesion: 0.09
Nodes (30): Task 10: Board drag, vitest, show(), tick(), show(), clearSelection(), select(), selected (+22 more)

### Community 87 - "App.svelte"
Cohesion: 0.12
Nodes (29): Task 8: App shell, load(), onkeydown(), onsignedin(), changedFields(), rebaseForm(), app, { retry = true } (+21 more)

### Community 88 - "card-content.ts"
Cohesion: 0.16
Nodes (11): Task 2: Tall cards on the map, CardContent, cardContent(), cardRows(), EXTRA_LINES, showsContent(), Source, link (+3 more)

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

### Community 95 - "GroupRect.svelte"
Cohesion: 0.13
Nodes (13): FADE_MS, GroupStats, colors, {
    group,
    rect,
    stats,
    lod,
    labelArea = rect,
    aboveWidth = labelArea.w,
    hidden = 0,
    target = false,
    boxArea = rect,
    onzoom,
  }, highlighted, milestone, name, overview (+5 more)

### Community 96 - "TaskCard.svelte"
Cohesion: 0.05
Nodes (42): Global Constraints, Review Focus, Task 1: Counting, Task 2: "2 of 5" on cards, Task 5: Records, Web subtasks Implementation Plan, Global Constraints, Review Focus (+34 more)

### Community 97 - "DateTime"
Cohesion: 0.07
Nodes (14): CalendarFeeds, CalendarFeedResponse, CalendarTokenResponse, CalendarFeed, CreatedAt, Id, TokenHash, CalendarRepository (+6 more)

### Community 99 - "group-changes.svelte.ts"
Cohesion: 0.06
Nodes (67): Task 10: Selecting and dragging in the view, Task 11: Removing, keyboard, search, cached layout, Task 9: Selecting and adding to groups (rules and state), addGroupIds(), applyAddGroups(), BULK_CAP, changedGroups(), DropInterruptedError (+59 more)

### Community 100 - "RecurrenceLimitTests"
Cohesion: 0.19
Nodes (6): RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs, RecurrenceLimitTests, FixedClock, LocalTimeZone

### Community 101 - "NoteWorkflow.AddAsync"
Cohesion: 0.20
Nodes (9): NoteRequest, Body, Kind, NoteKind, Decision, Feedback, Log, NoteWorkflow (+1 more)

### Community 102 - "schema.d.ts"
Cohesion: 0.06
Nodes (59): RFC-7396, Task 1: Branch, folder skeleton, move Login, ✓ Task 1: Form rules, svelte, components, $defs, operations, paths (+51 more)

### Community 103 - "ApiFixture.cs"
Cohesion: 0.40
Nodes (4): Decided, Intent, My calls, Web: top bar, filters, dashboard and add forms

### Community 104 - "ApiKeyAuthentication.cs"
Cohesion: 0.07
Nodes (3): TaskTracker.Api.Hardening, ApiKeyDefaults, RateLimitHardening

### Community 106 - "CopyNode"
Cohesion: 0.14
Nodes (10): CopyNode, Index, Parent, Path, Place, Request, ShiftFailed, Source (+2 more)

### Community 109 - "TaskWorkflow.FinishInMemoryAsync"
Cohesion: 0.12
Nodes (11): TaskCompletion, CompletedAt, DueDate, Id, Note, ScheduledDate, Skipped, TaskId (+3 more)

### Community 110 - "IConfiguration"
Cohesion: 0.22
Nodes (3): AccountsExtensions, ConfigList, HardeningExtensions

### Community 113 - "BlockedByField.svelte"
Cohesion: 0.25
Nodes (8): add(), choices, {
    ids = $bindable(),
    selfId = null,
    disabled = false,
  }, onkeydown(), query, results, searched, titles

### Community 118 - "README.md"
Cohesion: 0.40
Nodes (4): Folder guide, Opening, editing and moving tasks, TaskTracker.Web, The Group map

### Community 120 - "ApiKeyAuthenticationHandler"
Cohesion: 0.10
Nodes (6): AccountDefaults, ApiKeyAuthenticationHandler, ApiKeyExtensions, ApiKeyStore, Count, Enabled

### Community 121 - "Web: the task window and quick add"
Cohesion: 0.25
Nodes (7): Anti-goals, Approaches, Goals, Intent and why, Non-goals, Rules the builder must keep, Web: the task window and quick add

### Community 122 - "TimeProvider"
Cohesion: 0.10
Nodes (13): TimeZoneHardening, ZonedTimeProvider, LocalTimeZone, TimestampFrequency, TestClock, LocalTimeZone, Now, FixedClock (+5 more)

### Community 124 - "TaskSort"
Cohesion: 0.17
Nodes (11): SortOrder, Asc, Desc, TaskSort, CreatedAt, DueDate, Priority, Rank (+3 more)

### Community 125 - "API V0.3.0: subtask counts, locations, calendar"
Cohesion: 0.18
Nodes (10): Anti-goals, API V0.3.0: subtask counts, locations, calendar, Approaches, Behaviour, Data, Goals, Intent and why, My calls (not discussed with the owner) (+2 more)

### Community 126 - "SetTaskGroupsRequest"
Cohesion: 0.25
Nodes (7): BulkCompleteRequest, Ids, Note, SetTaskBlockedByRequest, BlockedBy, SetTaskGroupsRequest, GroupIds

### Community 128 - "Web: subtasks"
Cohesion: 0.22
Nodes (8): Anti-goals, Approaches, Behaviour, Goals, Intent and why, Non-goals, Web: subtasks, What is left to the builder

### Community 129 - "RateLimitOptions"
Cohesion: 0.29
Nodes (7): RateLimitOptions, Enabled, Mode, PermitLimit, QueueLimit, SegmentsPerWindow, WindowSeconds

### Community 134 - "RepeatFrom"
Cohesion: 0.67
Nodes (3): RepeatFrom, Completion, Schedule

### Community 135 - "SearchScope"
Cohesion: 0.50
Nodes (3): SearchScope, Title, TitleAndDescription

## Knowledge Gaps
- **350 isolated node(s):** `Now`, `Note`, `RFC-7396`, `Status`, `CompletedAt` (+345 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1286 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **42 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StatusType` connect `StatusType` to `ActionResult`, `Task Workflow & Groups`, `StatusMovesWorkflowTests`, `Rank & Ordering Tests`, `CopyTaskRequest`, `CreateDoneApiTests`, `IClassFixture`, `IReadOnlyCollection`, `Bulk Complete API Tests`, `WaitingAndReviewApiTests`, `task-popover.svelte.ts`, `DTO Namespace Imports`, `MilestoneWorkflowTests`, `status-changes.svelte.ts`, `Task Service Recurrence Tests`?**
  _High betweenness centrality (0.244) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Now`, `Note`, `RFC-7396` to the rest of the system?**
  _350 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `health.svelte.ts` be split into smaller, more focused modules?**
  _Cohesion score 0.1383399209486166 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `status-changes.svelte.ts` to `StatusType`, `Dashboard.svelte`?**
  _High betweenness centrality (0.237) - this node is a cross-community bridge._
- **Should `ActionResult` be split into smaller, more focused modules?**
  _Cohesion score 0.08033504664001523 - nodes in this community are weakly interconnected._
- **Why does `Task 5: Form drafts and validation (pure)` connect `manage.svelte.ts` to `Group`, `Dashboard.svelte`, `MilestoneRequest`?**
  _High betweenness centrality (0.199) - this node is a cross-community bridge._