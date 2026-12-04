# Graph Report - TaskTracker  (2026-12-04)

## Corpus Check
- 385 files · ~309,163 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 4833 nodes · 17563 edges · 144 communities (101 shown, 43 thin omitted)
- Extraction: 92% EXTRACTED · 8% INFERRED · 0% AMBIGUOUS · INFERRED: 1342 edges (avg confidence: 0.85)
- Token cost: 109,739 input · 0 output

## Graph Freshness
- Built from commit: `81732eae`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Dashboard.svelte
- ActionResult
- types.ts
- TaskWorkflow
- Milestone API Tests
- Task Workflow & Groups
- Review Focus
- Task Copy Tests
- NotesApiTests
- TaskDbContext
- HttpResponseMessage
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
- RankApiTests
- README Concepts
- package.json
- Import API Tests
- FakeGroupRepository
- map.svelte.ts
- TasksApiTests
- TaskTracker.Api.Model
- Task Service Recurrence Tests
- TestSqlServer.CreateDatabaseAsync
- CompletionsApiTests
- TaskItem
- TasksApiTests.Create
- Move Position DTOs
- HashSet
- FakeMilestoneRepository
- colors.ts
- viewport.ts
- pointer.svelte.ts
- LinksRuleTests
- groups-layout.ts
- StatusMovesWorkflowTests
- Test Infrastructure Imports
- TaskWorkflow.CopyAsync
- GroupRequest
- Theory
- Progress & Assignee Rules
- SearchBox.svelte
- IClassFixture
- TaskCard.svelte
- ApiKeyExtensions.AddApiKeyAuth
- HardenedApiFactory
- ApiKeyAuthenticationHandler
- TimeProvider
- vitest
- Fact
- status-changes.svelte.ts
- TaskMappings.ToResponse
- AddToGroupPopover.svelte
- ListLoggerProvider
- Import Input Formatter
- filter.svelte.ts
- map.test.ts
- TaskPatchRequest
- NuGet Packages
- manage.svelte.ts
- Web app structure and first screens
- Milestone
- Launch Settings
- WebAppHosting
- GroupWorkflowTests
- loader.ts
- TaskInput
- MilestoneRequest
- ValidationErrors
- Group
- createEditor
- IReadOnlyCollection
- compilerOptions
- microsoft_aspnetcore_mvc
- ReminderRuleTests
- Copilot Instructions
- License
- DateTime
- IEnumerable
- TaskMappings
- TaskGroup
- LinkDto
- vitest
- Web: open, edit and move tasks
- compilerOptions
- TaskFilter
- ShortcutTip.svelte
- BatchOrder.Sort
- card-content.ts
- CalendarRepository
- Task 9: Selecting and adding to groups (rules and state)
- group-changes.svelte.ts
- RecurrenceLimitTests
- submit.svelte.ts
- schema.d.ts
- ApiFixture.cs
- TaskTracker.Api.Data
- ErrorHandlingExtensions.AddApiErrorHandling
- CopyNode
- GroupTaskCounts.cs
- CLAUDE.md
- TaskPatchDtoTests
- CalendarApiTests
- TaskService.cs
- StatusType
- JsonSerializerOptions
- board.ts
- tsconfig.json
- README.md
- ConcurrencyApiTests
- ApiKeyAuthorizationHandler
- Web: the task window and quick add
- TimeProvider
- GroupRequest
- TaskSort
- API V0.3.0: subtask counts, locations, calendar
- RateLimitOptions
- TaskCompletion
- Web: subtasks
- CurrentUser.cs
- TagResponse
- HardeningExtensions.UseApiHardening
- GroupWithCount
- MilestoneWorkflow.DeleteAsync
- RepeatFrom
- SearchScope
- priority.ts
- GroupWorkflow
- Dropdown.svelte
- CalendarDates
- HealthExtensions
- WaitRequest
- memory
- Options

## God Nodes (most connected - your core abstractions)
1. `TaskItem` - 185 edges
2. `TaskResponse` - 154 edges
3. `TasksApiTests` - 140 edges
4. `TaskTracker.Api.Model` - 105 edges
5. `TaskWorkflow` - 93 edges
6. `TaskTracker.Api.Dtos` - 86 edges
7. `FakeTaskRepository` - 82 edges
8. `MilestonesApiTests` - 72 edges
9. `vitest` - 68 edges
10. `CopyApiTests` - 67 edges

## Surprising Connections (you probably didn't know these)
- `Task 1: Counting` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-subtasks.md → TaskTracker.Web/src/api/tasks.ts
- `Task 5: Form and patch (pure)` --references--> `rebase()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-task-editing.md → TaskTracker.Web/src/lib/task-edit.ts
- `Task 2: "2 of 5" on cards` --references--> `progressLabel()`  [INFERRED]
  docs/superpowers/plans/2026-12-03-web-subtasks.md → TaskTracker.Web/src/lib/subtasks.ts
- `Task 3: View and filter logic (pure)` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/api/tasks.ts
- `Task 6: Dashboard and Board logic (pure)` --references--> `TaskQuery`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Web/src/api/tasks.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (144 total, 43 thin omitted)

### Community 0 - "Dashboard.svelte"
Cohesion: 0.04
Nodes (81): Task 11: Dashboard view, Task 3: View and filter logic (pure), countTasks(), listTasks(), OPEN_STATUSES, empty, hasGroups, show (+73 more)

### Community 1 - "ActionResult"
Cohesion: 0.09
Nodes (10): ApiControllerBase, CalendarController, GroupsController, MilestonesController, TasksController, Now, BulkTasksResponse, CompletionRequest (+2 more)

### Community 2 - "types.ts"
Cohesion: 0.03
Nodes (76): Global Constraints, Review Focus, Task 11: End to end, notes, review, Task 1: Card content, Task 3: API calls, Task 4: Status moves (pure), Task 5: Form and patch (pure), Task 8: Cards (+68 more)

### Community 3 - "TaskWorkflow"
Cohesion: 0.04
Nodes (34): Completions, TaskItem, Assignee, CompletionCount, Dependencies, Description, DueDate, FollowUpDate (+26 more)

### Community 5 - "Task Workflow & Groups"
Cohesion: 0.10
Nodes (4): SetTaskGroupsRequest, GroupIds, BulkCompleteWorkflowTests, TaskWorkflowTests

### Community 6 - "Review Focus"
Cohesion: 0.29
Nodes (6): Global Constraints, Review Focus, Task 1: Counting, Task 2: "2 of 5" on cards, Task 5: Records, Web subtasks Implementation Plan

### Community 8 - "NotesApiTests"
Cohesion: 0.21
Nodes (3): NoteListResponse, NoteResponse, NotesApiTests

### Community 9 - "TaskDbContext"
Cohesion: 0.11
Nodes (26): DRAG_THRESHOLD, dragNote(), DropPreview, dropText(), echoNotes(), EDGE_SPEED, EDGE_ZONE, edgeVelocity() (+18 more)

### Community 11 - "Rank & Ordering Tests"
Cohesion: 0.12
Nodes (3): UpdateTaskRequest, Status, TaskDtoTests

### Community 14 - "ImportNames"
Cohesion: 0.12
Nodes (6): GroupName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 15 - "Bulk Complete API Tests"
Cohesion: 0.09
Nodes (5): AccountEndpoints, CommandCounter, Count, BulkCompleteApiTests, SaveGate

### Community 17 - "ImportTaskRequest"
Cohesion: 0.05
Nodes (39): ImportNoteRequest, Body, CreatedAt, Kind, ImportRequest, CreateMissing, Tasks, ImportTaskRequest (+31 more)

### Community 18 - "task-popover.svelte.ts"
Cohesion: 0.07
Nodes (21): CompletionListResponse, ImportResponse, SetTaskMilestoneRequest, MilestoneId, ServiceProblem, Detail, Errors, Kind (+13 more)

### Community 19 - "DTO Namespace Imports"
Cohesion: 0.08
Nodes (3): TaskTracker.Api.Dtos, ReachMilestoneRequest, MoveOpenTasksTo

### Community 20 - "GroupMap.svelte"
Cohesion: 0.04
Nodes (55): expired, {
    message,
    lasting = false,
    onundo,
    shortcut,
  }, aboveLabelWidth(), drawOrder(), labelArea(), milestoneText(), overlapAreas(), Parents (+47 more)

### Community 21 - "RankApiTests"
Cohesion: 0.10
Nodes (8): TaskListResponse, CalendarWithAuthTests, Factory, RankApiTests, FixedWindowRateLimitTests, Factory, RateLimitBeforeAuthTests, SlidingWindowRateLimitTests

### Community 22 - "README Concepts"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.07
Nodes (34): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+26 more)

### Community 25 - "FakeGroupRepository"
Cohesion: 0.11
Nodes (7): GroupRepository, IGroupRepository, FakeGroupRepository, All, MilestoneCounts, Saves, TaskCounts

### Community 26 - "map.svelte.ts"
Cohesion: 0.05
Nodes (70): toTaskQuery(), browserStorage(), coversExactly(), isRect(), loadLayout(), saveLayout(), structureKey(), broken (+62 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.11
Nodes (5): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Service, TaskTracker.Api.Repositories

### Community 31 - "CompletionsApiTests"
Cohesion: 0.08
Nodes (13): TaskDbContext, CalendarFeeds, Dependencies, Groups, Milestones, Notes, TaskGroups, Tasks (+5 more)

### Community 34 - "Move Position DTOs"
Cohesion: 0.13
Nodes (13): MovePosition, First, Last, MoveTaskRequest, After, Before, Position, ProblemKind (+5 more)

### Community 35 - "HashSet"
Cohesion: 0.11
Nodes (7): HistoryRequest, CompletedAt, CreatedAt, GroupLink, GroupMembership, GroupTree, GroupTaskCounts

### Community 36 - "FakeMilestoneRepository"
Cohesion: 0.09
Nodes (8): IMilestoneRepository, MilestoneRepository, FakeMilestoneRepository, All, GroupIds, Notes, Saves, Tasks

### Community 37 - "colors.ts"
Cohesion: 0.07
Nodes (38): Task 4: Colours and marks (pure), Task 9: Shared components, Global Constraints, Web Group map: Implementation Plan, colors, { groups, size = 16 }, names, chromaOf() (+30 more)

### Community 38 - "viewport.ts"
Cohesion: 0.07
Nodes (48): Task 8: Map view (rendering, pan, zoom, key, minimap), distance(), FIT_PADDING, FLIGHT_MS, flightAt(), focusRect(), gesture(), keyViewport() (+40 more)

### Community 39 - "pointer.svelte.ts"
Cohesion: 0.06
Nodes (31): loadedText(), groupParents(), clearOnEscape(), clearSelection(), select(), selected, selectMany(), selectOnClick() (+23 more)

### Community 40 - "LinksRuleTests"
Cohesion: 0.19
Nodes (8): LinkDto, Label, ThumbnailUrl, Url, SetTaskLinksRequest, Links, Link, LinksRuleTests

### Community 41 - "groups-layout.ts"
Cohesion: 0.13
Nodes (22): Block, cardBlock(), chainsOf(), join(), order(), root(), cleanWeight(), drawnParents() (+14 more)

### Community 44 - "TaskWorkflow.CopyAsync"
Cohesion: 0.12
Nodes (12): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, TaskDependency (+4 more)

### Community 45 - "GroupRequest"
Cohesion: 0.08
Nodes (29): groupOptions(), GroupRow, groupsOf(), groupTree(), visit(), isInGroup(), milestoneOptions(), NamedGroup (+21 more)

### Community 46 - "Theory"
Cohesion: 0.11
Nodes (3): AuthOnTests, CorsAllowListTests, ETagTests

### Community 47 - "Progress & Assignee Rules"
Cohesion: 0.19
Nodes (5): CreateTaskRequest, CompletedAt, CreatedAt, Status, ProgressAndAssigneeRuleTests

### Community 48 - "SearchBox.svelte"
Cohesion: 0.10
Nodes (26): matchGroups(), notFoundText(), offMapReason(), quoted(), resultHint(), Searched, task, buttons() (+18 more)

### Community 49 - "IClassFixture"
Cohesion: 0.15
Nodes (3): AuthOffTests, CorsDefaultTests, RemindersApiTests

### Community 50 - "TaskCard.svelte"
Cohesion: 0.17
Nodes (13): Link, add(), check(), clean(), draft, editing, label, links (+5 more)

### Community 51 - "ApiKeyExtensions.AddApiKeyAuth"
Cohesion: 0.14
Nodes (4): AccountDefaults, AccountsExtensions, ApiKeyExtensions, ConfigList

### Community 52 - "HardenedApiFactory"
Cohesion: 0.05
Nodes (22): AccountTool, AppUser, AccountSignInTests, AccountsTests, AuthEnvironmentVariableStyleTests, Factory, Factory, AllowedHostsTests (+14 more)

### Community 53 - "ApiKeyAuthenticationHandler"
Cohesion: 0.13
Nodes (4): ApiKeyAuthenticationHandler, ApiKeyStore, Count, Enabled

### Community 54 - "TimeProvider"
Cohesion: 0.09
Nodes (43): Task 1: Geometry, Task 2: Regions (where a card may go), depth(), area(), carve(), cellsIn(), contains(), hasArea() (+35 more)

### Community 55 - "vitest"
Cohesion: 0.04
Nodes (54): Task 8: App shell, svelte, vitest, busy, email, error, { onsignedin }, password (+46 more)

### Community 56 - "Fact"
Cohesion: 0.04
Nodes (10): SetTaskAssigneeRequest, Assignee, Program, ApiFixture, Clock, Commands, SaveGate, OperabilityApiTests (+2 more)

### Community 57 - "status-changes.svelte.ts"
Cohesion: 0.04
Nodes (111): Task 2: API layer, Task 3: Loading and writing, Task 4: The popover, Task 10: Board drag, Task 6: Status changes with undo, Task 7: The open task, ifMatch(), addNote() (+103 more)

### Community 58 - "TaskMappings.ToResponse"
Cohesion: 0.13
Nodes (9): ReminderDto, MinutesBefore, Of, ReminderMappings, Reminder, ReminderAnchor, Due, Scheduled (+1 more)

### Community 59 - "AddToGroupPopover.svelte"
Cohesion: 0.06
Nodes (26): NotesController, ServiceResultExtensions, NoteRequest, Body, Kind, NoteMappings, NoteKind, Decision (+18 more)

### Community 60 - "ListLoggerProvider"
Cohesion: 0.12
Nodes (3): DbErrors, ListLoggerProvider, ListLogger

### Community 61 - "Import Input Formatter"
Cohesion: 0.13
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "filter.svelte.ts"
Cohesion: 0.14
Nodes (11): clearPart(), filter, resetFilter(), Found, map, filtering(), Seek, SeekHost (+3 more)

### Community 63 - "map.test.ts"
Cohesion: 0.13
Nodes (22): MAX_GROUP_PAGES, gate(), group(), groupOf(), instantApi(), isCount(), isSample(), json() (+14 more)

### Community 64 - "TaskPatchRequest"
Cohesion: 0.07
Nodes (26): TaskPatchRequest, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, Latitude (+18 more)

### Community 65 - "NuGet Packages"
Cohesion: 0.12
Nodes (15): coverlet.collector (6.0.2), Ical.Net (5.2.4), Microsoft.AspNetCore.Identity.EntityFrameworkCore (9.0.23), Microsoft.AspNetCore.Mvc.Testing (9.0.23), Microsoft.AspNetCore.OpenApi (9.0.22), Microsoft.EntityFrameworkCore.SqlServer (9.0.23), Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore (9.0.23), Microsoft.NET.Test.Sdk (17.12.0) (+7 more)

### Community 66 - "manage.svelte.ts"
Cohesion: 0.04
Nodes (86): deleteGroup(), getGroup(), listGroups(), Seen, updateGroup(), writing(), deleteMilestone(), getMilestone() (+78 more)

### Community 67 - "Web app structure and first screens"
Cohesion: 0.11
Nodes (17): Anti-goals, API changes that may come later (not in this round, ask the owner first), Approaches, Decided by the owner, Folder structure, Folders, routing and state (my calls, not discussed with the owner), Goals, Group map behaviour (+9 more)

### Community 68 - "Milestone"
Cohesion: 0.11
Nodes (11): Milestone, Description, GroupId, Id, Kind, Name, OwnerId, ReachedAt (+3 more)

### Community 69 - "Launch Settings"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 72 - "loader.ts"
Cohesion: 0.10
Nodes (28): Task 6: Hints and loading rules (pure), Task 7: Map state (layout, tasks, stats), TaskQuery, combineQueries(), cardsInRect(), applyPage(), Cursor, EVICT_ABOVE (+20 more)

### Community 73 - "TaskInput"
Cohesion: 0.06
Nodes (30): BulkCompleteRequest, Ids, Note, SetTaskBlockedByRequest, BlockedBy, TaskInput, Assignee, BlockedBy (+22 more)

### Community 75 - "MilestoneRequest"
Cohesion: 0.12
Nodes (12): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate (+4 more)

### Community 76 - "ValidationErrors"
Cohesion: 0.08
Nodes (17): ValidationErrors, IsEmpty, Messages, ImportNode, Blockers, Children, GroupIds, Index (+9 more)

### Community 77 - "Group"
Cohesion: 0.11
Nodes (10): Group, Archived, Color, Description, Id, Links, Name, OwnerId (+2 more)

### Community 78 - "createEditor"
Cohesion: 0.23
Nodes (18): onkeydown(), addAnother(), loadReference(), createEditor(), clear(), close(), copy(), discard() (+10 more)

### Community 79 - "IReadOnlyCollection"
Cohesion: 0.04
Nodes (28): TagsController, CompletionPage, ITaskRepository, MilestoneName, ParentLink, TagCount, TaskDependencyView, Blocked (+20 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 85 - "DateTime"
Cohesion: 0.12
Nodes (5): CalendarFeedResponse, CalendarTokenResponse, LastOccurrenceException, TaskService, Step

### Community 87 - "TaskMappings"
Cohesion: 0.18
Nodes (5): TaskMappings, HistoryModel, CompletedAt, CreatedAt, UpdatedAt

### Community 88 - "TaskGroup"
Cohesion: 0.40
Nodes (3): TaskGroup, GroupId, TaskId

### Community 89 - "LinkDto"
Cohesion: 0.22
Nodes (8): Global Constraints, Review Focus, ✓ Task 2: Centred popovers and the wide window, ✓ Task 3: Quick add, ✓ Task 4: Notes, links, history, ✓ Task 5: The remaining fields, ✓ Task 6: Delete and duplicate, then check, Web task window Implementation Plan

### Community 90 - "vitest"
Cohesion: 0.09
Nodes (25): Task 4: Placing cards, landingSlots(), Rect, LayoutGroup, CARD, oldestFirst(), Overflow, PlaceTask (+17 more)

### Community 91 - "Web: open, edit and move tasks"
Cohesion: 0.15
Nodes (12): Anti-goals, Approaches, Behaviour, Cards that show their content, Decided by the owner (2026-12-03), Goals, Intent and why, My calls (not discussed with the owner) (+4 more)

### Community 92 - "compilerOptions"
Cohesion: 0.14
Nodes (13): @tsconfig/svelte/tsconfig.json, compilerOptions, allowArbitraryExtensions, allowJs, checkJs, module, moduleDetection, noEmit (+5 more)

### Community 94 - "ShortcutTip.svelte"
Cohesion: 0.22
Nodes (13): { combo }, Combo, comboOf(), KEY_NAMES, ShortcutGroup, SHORTCUTS, tipName(), hide() (+5 more)

### Community 96 - "card-content.ts"
Cohesion: 0.15
Nodes (12): Task 2: Tall cards on the map, CardContent, cardContent(), cardRows(), EXTRA_LINES, showsContent(), Source, link (+4 more)

### Community 98 - "Task 9: Selecting and adding to groups (rules and state)"
Cohesion: 0.18
Nodes (15): Review Focus, Task 10: Selecting and dragging in the view, Task 11: Removing, keyboard, search, cached layout, Task 12: Final check and notes, Task 3: Group layout, Task 5: Viewport maths, Task 9: Selecting and adding to groups (rules and state), addGroupIds() (+7 more)

### Community 99 - "group-changes.svelte.ts"
Cohesion: 0.06
Nodes (56): Constraints, api, ChangedElsewhereError, createApi(), throwOnAuthAndConflict, UnauthorizedError, stubApi(), stubApi() (+48 more)

### Community 100 - "RecurrenceLimitTests"
Cohesion: 0.25
Nodes (3): RecurrenceLimitTests, FixedClock, LocalTimeZone

### Community 101 - "submit.svelte.ts"
Cohesion: 0.06
Nodes (61): Task 10: Add popovers and Filter popover, Task 5: Form drafts and validation (pure), createGroup(), createMilestone(), NewGroup, NewMilestone, { size = 14 }, emptyGroupDraft() (+53 more)

### Community 102 - "schema.d.ts"
Cohesion: 0.07
Nodes (50): RFC-7396, Task 1: Branch, folder skeleton, move Login, ✓ Task 1: Form rules, components, $defs, operations, paths, webhooks (+42 more)

### Community 103 - "ApiFixture.cs"
Cohesion: 0.40
Nodes (4): Decided, Intent, My calls, Web: top bar, filters, dashboard and add forms

### Community 104 - "TaskTracker.Api.Data"
Cohesion: 0.07
Nodes (5): TaskTracker.Api.Hardening, TaskTracker.Api.Infrastructure, TaskTracker.Api.Data, ApiKeyDefaults, SaveGuard

### Community 106 - "CopyNode"
Cohesion: 0.15
Nodes (10): CopyNode, Index, Parent, Path, Place, Request, ShiftFailed, Source (+2 more)

### Community 112 - "StatusType"
Cohesion: 0.14
Nodes (10): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+2 more)

### Community 114 - "board.ts"
Cohesion: 0.14
Nodes (20): Global Constraints, Review Focus, Task 12: Board view, Task 13: Final check and graph, Task 6: Dashboard and Board logic (pure), Task 7: Shared state, Web app shell, popovers, Dashboard and Board: Implementation Plan, appendPage() (+12 more)

### Community 118 - "README.md"
Cohesion: 0.40
Nodes (4): Folder guide, Opening, editing and moving tasks, TaskTracker.Web, The Group map

### Community 121 - "Web: the task window and quick add"
Cohesion: 0.25
Nodes (7): Anti-goals, Approaches, Goals, Intent and why, Non-goals, Rules the builder must keep, Web: the task window and quick add

### Community 122 - "TimeProvider"
Cohesion: 0.08
Nodes (16): ZonedTimeProvider, LocalTimeZone, TimestampFrequency, RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs, TestClock, LocalTimeZone (+8 more)

### Community 123 - "GroupRequest"
Cohesion: 0.15
Nodes (9): GroupMappings, GroupRequest, Archived, Color, Description, Links, Name, ParentId (+1 more)

### Community 124 - "TaskSort"
Cohesion: 0.17
Nodes (11): SortOrder, Asc, Desc, TaskSort, CreatedAt, DueDate, Priority, Rank (+3 more)

### Community 125 - "API V0.3.0: subtask counts, locations, calendar"
Cohesion: 0.18
Nodes (10): Anti-goals, API V0.3.0: subtask counts, locations, calendar, Approaches, Behaviour, Data, Goals, Intent and why, My calls (not discussed with the owner) (+2 more)

### Community 126 - "RateLimitOptions"
Cohesion: 0.29
Nodes (7): RateLimitOptions, Enabled, Mode, PermitLimit, QueueLimit, SegmentsPerWindow, WindowSeconds

### Community 127 - "TaskCompletion"
Cohesion: 0.15
Nodes (10): CompletionMappings, CompletionResponse, TaskCompletion, CompletedAt, DueDate, Id, Note, ScheduledDate (+2 more)

### Community 128 - "Web: subtasks"
Cohesion: 0.22
Nodes (8): Anti-goals, Approaches, Behaviour, Goals, Intent and why, Non-goals, Web: subtasks, What is left to the builder

### Community 129 - "CurrentUser.cs"
Cohesion: 0.22
Nodes (6): HttpCurrentUser, Id, ICurrentUser, Id, NoCurrentUser, Id

### Community 131 - "HardeningExtensions.UseApiHardening"
Cohesion: 0.33
Nodes (3): CorsHardening, HardeningExtensions, TimeZoneHardening

### Community 132 - "GroupWithCount"
Cohesion: 0.27
Nodes (3): GroupMilestones, GroupWithCount, Milestones

### Community 134 - "RepeatFrom"
Cohesion: 0.67
Nodes (3): RepeatFrom, Completion, Schedule

### Community 135 - "SearchScope"
Cohesion: 0.50
Nodes (3): SearchScope, Title, TitleAndDescription

### Community 136 - "priority.ts"
Cohesion: 0.36
Nodes (8): band, { priority }, PRIORITY_BAND_LABELS, PRIORITY_BANDS, PriorityBand, priorityBand(), priorityFilterLabel(), priorityLabel()

### Community 138 - "Dropdown.svelte"
Cohesion: 0.24
Nodes (8): close(), {
    label,
    children,
    class: className = '',
    title,
    disabled = false,
    filled = false,
  }, onkeydown(), open, panel, panelId, place, toggle()

### Community 139 - "CalendarDates"
Cohesion: 0.29
Nodes (5): CalendarDates, Both, Due, Scheduled, CalendarFile

### Community 141 - "WaitRequest"
Cohesion: 0.40
Nodes (3): WaitRequest, FollowUpDate, WaitingOn

## Knowledge Gaps
- **350 isolated node(s):** `net9.0`, `Ical.Net (5.2.4)`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore (9.0.23)`, `Microsoft.AspNetCore.OpenApi (9.0.22)`, `Microsoft.EntityFrameworkCore.SqlServer (9.0.23)` (+345 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 1213 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **43 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StatusType` connect `StatusType` to `ActionResult`, `Move Position DTOs`, `Task Workflow & Groups`, `StatusMovesWorkflowTests`, `Rank & Ordering Tests`, `ValidationErrors`, `TaskWorkflow.CopyAsync`, `Theory`, `Progress & Assignee Rules`, `IReadOnlyCollection`, `Bulk Complete API Tests`, `task-popover.svelte.ts`, `DTO Namespace Imports`, `MilestoneWorkflowTests`, `WaitingAndReviewApiTests`, `status-changes.svelte.ts`, `Task Service Recurrence Tests`?**
  _High betweenness centrality (0.213) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `net9.0`, `Ical.Net (5.2.4)`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore (9.0.23)` to the rest of the system?**
  _350 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Dashboard.svelte` be split into smaller, more focused modules?**
  _Cohesion score 0.040378006872852236 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `status-changes.svelte.ts` to `StatusType`, `board.ts`, `group-changes.svelte.ts`?**
  _High betweenness centrality (0.211) - this node is a cross-community bridge._
- **Should `ActionResult` be split into smaller, more focused modules?**
  _Cohesion score 0.09429824561403509 - nodes in this community are weakly interconnected._
- **Why does `Task 5: Form drafts and validation (pure)` connect `submit.svelte.ts` to `MilestoneRequest`, `board.ts`, `GroupRequest`?**
  _High betweenness centrality (0.206) - this node is a cross-community bridge._