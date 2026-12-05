# Graph Report - TaskTracker  (2026-12-05)

## Corpus Check
- 434 files · ~338,358 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 5 file(s) not represented in the graph (top: (none) 2, .http 1, .webmanifest 1)

## Summary
- 5228 nodes · 18634 edges · 143 communities (99 shown, 44 thin omitted)
- Extraction: 93% EXTRACTED · 7% INFERRED · 0% AMBIGUOUS · INFERRED: 1387 edges (avg confidence: 0.85)
- Token cost: 109,739 input · 0 output

## Graph Freshness
- Built from commit: `2b8a59d8`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- health.svelte.ts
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
- CancellationToken
- map.svelte.ts
- data.svelte.ts
- TaskTracker.Api.Model
- Task Service Recurrence Tests
- TestSqlServer.CreateDatabaseAsync
- regions.ts
- Task
- TasksApiTests.Create
- AddTaskPopover.svelte
- Group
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
- TaskWorkflow.ImportAsync
- MilestoneRequest
- GroupWorkflowTests
- TaskInput
- RemindersApiTests
- ImportNoteRequest
- ImportNode
- microsoft_aspnetcore_mvc
- StatusType
- IReadOnlyCollection
- compilerOptions
- offline.ts
- CalendarApiTests
- Copilot Instructions
- License
- DateTime
- vitest
- task-popover.svelte.ts
- TaskFilter
- LinkDto
- CurrentUser.cs
- Web: open, edit and move tasks
- compilerOptions
- ReminderRuleTests
- ShortcutTip.svelte
- GroupRect.svelte
- touchBoard
- DateTime
- BatchOrder.Sort
- client.ts
- RecurrenceLimitTests
- TaskPersistenceTests
- schema.d.ts
- ApiFixture.cs
- ApiKeyAuthentication.cs
- LinksApiTests
- sw.ts
- CLAUDE.md
- notify.ts
- IConfiguration
- TaskMappings
- HardeningExtensions.UseApiHardening
- CompletionListResponse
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
- GroupRequest
- WebAppHosting
- Web: subtasks
- RateLimitOptions
- memory
- TaskGroup
- IClassFixture
- RepeatFrom
- SearchScope
- Options
- CacheLike
- DataEnv
- MilestoneWorkflow
- Factory
- GroupTaskCounts.cs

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
- `Task 5: Form and patch (pure)` --references--> `rebase()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/task-edit.ts
- `Task 7: Map state (layout, tasks, stats)` --references--> `createApi()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-group-map.md → TaskTracker.Web/src/api/client.ts
- `Task 3: View and filter logic (pure)` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/api/tasks.ts
- `Task 6: Dashboard and Board logic (pure)` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/api/tasks.ts
- `Task 6: Hints and loading rules (pure)` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-group-map.md → TaskTracker.Web/src/api/tasks.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (143 total, 44 thin omitted)

### Community 0 - "health.svelte.ts"
Cohesion: 0.11
Nodes (18): busy, email, error, { onsignedin }, password, submit(), diagnose(), Problem (+10 more)

### Community 1 - "ActionResult"
Cohesion: 0.08
Nodes (12): ApiControllerBase, CalendarController, GroupsController, MilestonesController, NotesController, ServiceResultExtensions, TasksController, Now (+4 more)

### Community 2 - "BoardColumn.svelte"
Cohesion: 0.02
Nodes (132): Global Constraints, Review Focus, Task 1: Counting, Task 2: "2 of 5" on cards, Task 5: Records, Web subtasks Implementation Plan, Global Constraints, Review Focus (+124 more)

### Community 3 - "TaskItem"
Cohesion: 0.03
Nodes (50): CalendarFeedResponse, CalendarTokenResponse, HistoryRequest, CompletedAt, CreatedAt, TaskCompletion, CompletedAt, DueDate (+42 more)

### Community 5 - "Task Workflow & Groups"
Cohesion: 0.06
Nodes (17): MovePosition, First, Last, MoveTaskRequest, After, Before, Position, SetTaskGroupsRequest (+9 more)

### Community 6 - "FilterBar.svelte"
Cohesion: 0.05
Nodes (62): Task 3: View and filter logic (pure), { size = 14 }, addressOf(), dayIn(), DUE_NAMES, filterFromAddress(), idIn(), queryOf() (+54 more)

### Community 7 - "Task Copy Tests"
Cohesion: 0.11
Nodes (3): CopyTaskResponse, ImportResponse, CopyApiTests

### Community 8 - "TaskNote"
Cohesion: 0.21
Nodes (3): NoteListResponse, NoteResponse, NotesApiTests

### Community 9 - "TaskResponse"
Cohesion: 0.15
Nodes (3): TaskListResponse, TaskResponse, RankApiTests

### Community 11 - "Rank & Ordering Tests"
Cohesion: 0.10
Nodes (7): UpdateTaskRequest, Status, HistoryModel, CompletedAt, CreatedAt, UpdatedAt, TaskDtoTests

### Community 12 - "FakeMilestoneRepository"
Cohesion: 0.10
Nodes (8): IMilestoneRepository, MilestoneRepository, FakeMilestoneRepository, All, GroupIds, Notes, Saves, Tasks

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
Cohesion: 0.07
Nodes (21): SetTaskMilestoneRequest, MilestoneId, GroupWorkflow, ServiceProblem, Detail, Errors, Kind, Title (+13 more)

### Community 19 - "DTO Namespace Imports"
Cohesion: 0.08
Nodes (3): TaskTracker.Api.Dtos, ReachMilestoneRequest, MoveOpenTasksTo

### Community 20 - "GroupMap.svelte"
Cohesion: 0.05
Nodes (47): expired, {
    message,
    lasting = false,
    onundo,
    shortcut,
  }, isTextEntry(), ARROW_KEYS, mapShortcut(), selectionBounds(), Shortcut, free (+39 more)

### Community 21 - "Rect"
Cohesion: 0.12
Nodes (7): Task 3: Group layout, Rect, Taken, Camera, step(), reducedMotion(), wheel()

### Community 22 - "README Concepts"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.06
Nodes (35): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+27 more)

### Community 25 - "CancellationToken"
Cohesion: 0.04
Nodes (17): ETags, GroupLink, GroupMembership, GroupTree, GroupRepository, GroupTaskCount, GroupMilestones, GroupParentLink (+9 more)

### Community 26 - "map.svelte.ts"
Cohesion: 0.04
Nodes (87): combineQueries(), browserStorage(), coversExactly(), isRect(), loadLayout(), saveLayout(), structureKey(), broken (+79 more)

### Community 27 - "data.svelte.ts"
Cohesion: 0.03
Nodes (77): Task 8: App shell, svelte, listMilestones(), load(), onsignedin(), groups, task, matchGroups() (+69 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.09
Nodes (8): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Infrastructure, TaskTracker.Api.Service, TaskTracker.Api.Repositories, TaskTracker.Tests, TestWebRoot

### Community 31 - "regions.ts"
Cohesion: 0.09
Nodes (33): Task 4: Placing cards, Block, cardBlock(), chainsOf(), join(), order(), root(), cleanWeight() (+25 more)

### Community 32 - "Task"
Cohesion: 0.04
Nodes (10): SetTaskAssigneeRequest, Assignee, Program, ApiFixture, Clock, Commands, SaveGate, OperabilityApiTests (+2 more)

### Community 34 - "AddTaskPopover.svelte"
Cohesion: 0.04
Nodes (62): Global Constraints, Web Group map: Implementation Plan, band, { priority }, archived, groups, dayLabel(), DayPick (+54 more)

### Community 35 - "Group"
Cohesion: 0.11
Nodes (11): GroupMappings, Group, Archived, Color, Description, Id, Links, Name (+3 more)

### Community 36 - "TaskDbContext"
Cohesion: 0.08
Nodes (8): TaskDbContext, Completions, Dependencies, Groups, Milestones, Notes, TaskGroups, Tasks

### Community 37 - "colors.ts"
Cohesion: 0.08
Nodes (37): Task 4: Colours and marks (pure), Task 9: Shared components, colors, { groups, size = 16 }, names, chromaOf(), closestGroup(), colorDistance() (+29 more)

### Community 38 - "viewport.ts"
Cohesion: 0.07
Nodes (56): Task 8: Map view (rendering, pan, zoom, key, minimap), CARD_ZOOM, coastStep(), distance(), FIT_PADDING, FLIGHT_MS, flightAt(), focusRect() (+48 more)

### Community 39 - "pointer.svelte.test.ts"
Cohesion: 0.08
Nodes (19): PanSample, pointIn(), MapPointer, modified(), PointerHost, rested(), at(), captured (+11 more)

### Community 40 - "GroupRequest"
Cohesion: 0.18
Nodes (8): LinkDto, Label, ThumbnailUrl, Url, SetTaskLinksRequest, Links, Link, LinksRuleTests

### Community 41 - "groups-layout.ts"
Cohesion: 0.04
Nodes (75): Task 1: Geometry, Task 2: Regions (where a card may go), aboveLabelWidth(), boxLabelArea(), drawOrder(), depth(), labelArea(), milestoneText() (+67 more)

### Community 42 - "StatusMovesWorkflowTests"
Cohesion: 0.15
Nodes (4): WaitRequest, FollowUpDate, WaitingOn, StatusMovesWorkflowTests

### Community 44 - "TaskWorkflow.CopyAsync"
Cohesion: 0.07
Nodes (23): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, TaskDependency (+15 more)

### Community 46 - "IClassFixture"
Cohesion: 0.11
Nodes (3): AuthOnTests, CorsAllowListTests, ETagTests

### Community 47 - "ProgressAndAssigneeRuleTests"
Cohesion: 0.18
Nodes (5): CreateTaskRequest, CompletedAt, CreatedAt, Status, ProgressAndAssigneeRuleTests

### Community 49 - "drag.ts"
Cohesion: 0.07
Nodes (37): Task 2: Tall cards on the map, CardContent, cardContent(), cardRows(), EXTRA_LINES, showsContent(), Source, link (+29 more)

### Community 50 - "touch-drag.ts"
Cohesion: 0.14
Nodes (9): HOLD_MS, HOLD_SLOP, moved(), Point, at(), card, held(), TouchDrag (+1 more)

### Community 52 - "HardenedApiFactory"
Cohesion: 0.05
Nodes (22): AccountTool, AppUser, AccountSignInTests, AccountsTests, AuthEnvironmentVariableStyleTests, Factory, Factory, AllowedHostsTests (+14 more)

### Community 56 - "lib/calendar.ts"
Cohesion: 0.12
Nodes (18): CalendarEvent, details(), eventsOf(), feedAddress(), FeedDates, googleLink(), onlyOnThisNetwork(), OUTLOOK_HOSTS (+10 more)

### Community 57 - "status-changes.svelte.ts"
Cohesion: 0.04
Nodes (111): Task 10: Selecting and dragging in the view, Task 3: Loading and writing, Task 4: The popover, Task 6: Status changes with undo, Task 7: The open task, addNote(), completeTask(), Completion (+103 more)

### Community 58 - "Milestone"
Cohesion: 0.10
Nodes (11): Milestone, Description, GroupId, Id, Kind, Name, OwnerId, ReachedAt (+3 more)

### Community 59 - "IReadOnlyList"
Cohesion: 0.07
Nodes (23): NoteRequest, Body, Kind, NoteMappings, NoteKind, Decision, Feedback, Log (+15 more)

### Community 61 - "Import Input Formatter"
Cohesion: 0.17
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "Dashboard.svelte"
Cohesion: 0.05
Nodes (65): Global Constraints, Review Focus, Task 11: Dashboard view, Task 12: Board view, Task 13: Final check and graph, Task 6: Dashboard and Board logic (pure), Web app shell, popovers, Dashboard and Board: Implementation Plan, Task 7: Map state (layout, tasks, stats) (+57 more)

### Community 63 - "map.test.ts"
Cohesion: 0.14
Nodes (20): gate(), group(), groupOf(), instantApi(), isCount(), isSample(), json(), laidOut() (+12 more)

### Community 64 - "TaskPatchRequest"
Cohesion: 0.06
Nodes (28): TaskPatchMappings, TaskPatchRequest, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds (+20 more)

### Community 65 - "NuGet Packages"
Cohesion: 0.12
Nodes (15): coverlet.collector (6.0.2), Ical.Net (5.2.4), Microsoft.AspNetCore.Identity.EntityFrameworkCore (9.0.23), Microsoft.AspNetCore.Mvc.Testing (9.0.23), Microsoft.AspNetCore.OpenApi (9.0.22), Microsoft.EntityFrameworkCore.SqlServer (9.0.23), Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore (9.0.23), Microsoft.NET.Test.Sdk (17.12.0) (+7 more)

### Community 66 - "manage.svelte.ts"
Cohesion: 0.05
Nodes (76): updateGroup(), updateMilestone(), Group, Milestone, changedFields(), counted(), groupBlockers(), GroupForm (+68 more)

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

### Community 73 - "TaskInput"
Cohesion: 0.07
Nodes (25): TaskInput, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, Latitude (+17 more)

### Community 75 - "ImportNoteRequest"
Cohesion: 0.40
Nodes (4): ImportNoteRequest, Body, CreatedAt, Kind

### Community 76 - "ImportNode"
Cohesion: 0.09
Nodes (16): StatusMove, StatusMoves, ImportNode, Blockers, Children, GroupIds, Index, Key (+8 more)

### Community 78 - "StatusType"
Cohesion: 0.16
Nodes (8): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting

### Community 79 - "IReadOnlyCollection"
Cohesion: 0.04
Nodes (28): TagsController, SetTaskBlockedByRequest, BlockedBy, CompletionPage, ITaskRepository, ParentLink, TagCount, TaskDependencyView (+20 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 81 - "offline.ts"
Cohesion: 0.19
Nodes (16): after(), CACHED_HEADER, createData(), forget(), keep(), respond(), createPages(), Route (+8 more)

### Community 85 - "DateTime"
Cohesion: 0.21
Nodes (4): RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs, TaskService

### Community 86 - "vitest"
Cohesion: 0.05
Nodes (51): vitest, Alert, alertsFor(), alertWindow(), bodyOf(), CATCH_UP_MS, gather(), MOST_AT_ONCE (+43 more)

### Community 87 - "task-popover.svelte.ts"
Cohesion: 0.05
Nodes (77): Task 10: Add popovers and Filter popover, Task 5: Form drafts and validation (pure), createMilestone(), NewGroup, NewMilestone, emptyGroupDraft(), emptyMilestoneDraft(), emptyTaskDraft() (+69 more)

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
Cohesion: 0.12
Nodes (15): Task 6: Hints and loading rules (pure), FADE_MS, Lod, GroupStats, colors, {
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
  }, highlighted, milestone (+7 more)

### Community 96 - "touchBoard"
Cohesion: 0.14
Nodes (10): edgeScroll(), under(), Point, Finger, finger, touchBoard(), ontouchstart(), over() (+2 more)

### Community 97 - "DateTime"
Cohesion: 0.10
Nodes (12): CalendarFeeds, CalendarFeed, CreatedAt, Id, TokenHash, CalendarRepository, ICalendarRepository, CalendarDates (+4 more)

### Community 99 - "client.ts"
Cohesion: 0.04
Nodes (99): Task 2: API layer, Task 7: Shared state, Review Focus, Task 11: Removing, keyboard, search, cached layout, Task 12: Final check and notes, Task 5: Viewport maths, Task 9: Selecting and adding to groups (rules and state), Constraints (+91 more)

### Community 100 - "RecurrenceLimitTests"
Cohesion: 0.26
Nodes (3): RecurrenceLimitTests, FixedClock, LocalTimeZone

### Community 102 - "schema.d.ts"
Cohesion: 0.06
Nodes (62): RFC-7396, Task 1: Branch, folder skeleton, move Login, ✓ Task 1: Form rules, components, $defs, operations, paths, webhooks (+54 more)

### Community 103 - "ApiFixture.cs"
Cohesion: 0.40
Nodes (4): Decided, Intent, My calls, Web: top bar, filters, dashboard and add forms

### Community 104 - "ApiKeyAuthentication.cs"
Cohesion: 0.06
Nodes (3): TaskTracker.Api.Hardening, ApiKeyDefaults, RateLimitHardening

### Community 107 - "sw.ts"
Cohesion: 0.17
Nodes (10): DATA_CACHE, data, ExtendableEvent, FetchEvent, kept(), NotificationEvent, pages, shell (+2 more)

### Community 109 - "notify.ts"
Cohesion: 0.23
Nodes (4): Client, Clients, OPEN_TASK, openFor()

### Community 110 - "IConfiguration"
Cohesion: 0.22
Nodes (3): AccountsExtensions, ConfigList, HardeningExtensions

### Community 113 - "CompletionListResponse"
Cohesion: 0.38
Nodes (3): CompletionListResponse, CompletionMappings, CompletionResponse

### Community 114 - "ApiKeyAuthorizationHandler"
Cohesion: 0.15
Nodes (4): AccountDefaults, ApiKeyAuthorizationHandler, ApiKeyExtensions, ApiKeyRequirement

### Community 118 - "README.md"
Cohesion: 0.40
Nodes (4): Folder guide, Opening, editing and moving tasks, TaskTracker.Web, The Group map

### Community 119 - "ConcurrencyApiTests"
Cohesion: 0.10
Nodes (6): DbErrors, GroupResponse, ConcurrencyApiTests, ListLoggerProvider, ListLogger, WebRootFilter

### Community 120 - "ApiKeyAuthenticationHandler"
Cohesion: 0.14
Nodes (4): ApiKeyAuthenticationHandler, ApiKeyStore, Count, Enabled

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

### Community 126 - "GroupRequest"
Cohesion: 0.14
Nodes (10): BulkCompleteRequest, Ids, Note, GroupRequest, Archived, Color, Description, Links (+2 more)

### Community 128 - "Web: subtasks"
Cohesion: 0.22
Nodes (8): Anti-goals, Approaches, Behaviour, Goals, Intent and why, Non-goals, Web: subtasks, What is left to the builder

### Community 129 - "RateLimitOptions"
Cohesion: 0.29
Nodes (7): RateLimitOptions, Enabled, Mode, PermitLimit, QueueLimit, SegmentsPerWindow, WindowSeconds

### Community 131 - "TaskGroup"
Cohesion: 0.40
Nodes (3): TaskGroup, GroupId, TaskId

### Community 133 - "IClassFixture"
Cohesion: 0.09
Nodes (8): AuthOffTests, CalendarWithAuthTests, CorsDefaultTests, FixedWindowRateLimitTests, RateLimitBeforeAuthTests, RateLimitOffTests, SlidingWindowRateLimitTests, RecurrenceLimitApiTests

### Community 134 - "RepeatFrom"
Cohesion: 0.67
Nodes (3): RepeatFrom, Completion, Schedule

### Community 135 - "SearchScope"
Cohesion: 0.50
Nodes (3): SearchScope, Title, TitleAndDescription

## Knowledge Gaps
- **350 isolated node(s):** `Now`, `Note`, `MaxOccurrencesScanned`, `ScanTimeBudgetMs`, `LocalTimeZone` (+345 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1346 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **44 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StatusType` connect `StatusType` to `ActionResult`, `client.ts`, `Task Workflow & Groups`, `StatusMovesWorkflowTests`, `Rank & Ordering Tests`, `ImportNode`, `TaskWorkflow.CopyAsync`, `CreateDoneApiTests`, `ProgressAndAssigneeRuleTests`, `IReadOnlyCollection`, `Bulk Complete API Tests`, `task-popover.svelte.ts`, `DTO Namespace Imports`, `IClassFixture`, `WaitingAndReviewApiTests`, `MilestoneWorkflowTests`, `InvalidOperationException`?**
  _High betweenness centrality (0.231) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Now`, `Note`, `MaxOccurrencesScanned` to the rest of the system?**
  _350 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `health.svelte.ts` be split into smaller, more focused modules?**
  _Cohesion score 0.11330049261083744 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `client.ts` to `StatusType`, `Dashboard.svelte`?**
  _High betweenness centrality (0.231) - this node is a cross-community bridge._
- **Should `ActionResult` be split into smaller, more focused modules?**
  _Cohesion score 0.08250825082508251 - nodes in this community are weakly interconnected._
- **Why does `Task 5: Form drafts and validation (pure)` connect `task-popover.svelte.ts` to `GroupRequest`, `Dashboard.svelte`, `MilestoneRequest`?**
  _High betweenness centrality (0.211) - this node is a cross-community bridge._