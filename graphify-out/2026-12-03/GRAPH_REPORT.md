# Graph Report - TaskTracker  (2026-12-02)

## Corpus Check
- 244 files · ~202,404 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 3412 nodes · 13437 edges · 113 communities (64 shown, 49 thin omitted)
- Extraction: 91% EXTRACTED · 9% INFERRED · 0% AMBIGUOUS · INFERRED: 1179 edges (avg confidence: 0.84)
- Token cost: 109,739 input · 0 output

## Graph Freshness
- Built from commit: `45e8dfbf`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- TaskRepository
- ActionResult
- Dashboard.svelte
- ServiceProblem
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
- ServiceResult
- DTO Namespace Imports
- FakeMilestoneRepository
- TaskDtoTests
- README Concepts
- package.json
- Import API Tests
- Group Request DTO
- TasksApiTests.NewName
- TasksApiTests.Get
- TaskTracker.Api.Model
- Task Service Recurrence Tests
- TestSqlServer.CreateDatabaseAsync
- Auth-Off Tests
- TaskItem Entity
- Task Copy Request
- Move Position DTOs
- HashSet
- Group Response & Concurrency Tests
- colors.ts
- forms.ts
- WebAppHostingTests
- LinksRuleTests
- AccountSignInTests
- StatusMovesWorkflowTests
- TaskWorkflow
- GroupRequest
- Auth-On Tests
- Progress & Assignee Rules
- HardeningExtensions.UseApiHardening
- Milestone
- TaskCard.svelte
- NoteWorkflow.AddAsync
- Auth Env & Allowed Hosts Tests
- Authentication Handlers
- TimeProvider
- ReminderRuleTests
- Task
- ApiKeyAuthentication.cs
- Status Types
- TaskTracker.Api.Data
- JsonSerializerOptions
- Import Input Formatter
- ApiKeyExtensions.AddApiKeyAuth
- Recurrence Limit Tests
- NuGet Packages
- JsonElement
- Web app structure and first screens
- Rate Limiting & Health
- Launch Settings
- LinksApiTests
- UpdateTaskRequest
- ApiKeyExtensions.AddApiKeyAuth
- TaskInput
- CancellationToken
- HttpClient
- Func
- Error Handling
- UpdateTaskRequest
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
- Review Focus
- ControllerBase
- compilerOptions
- WebAppHosting
- WaitingAndReviewApiTests.The_status_filter_finds_Waiting_and_InReview_tasks
- BatchOrder.Sort
- HealthExtensions
- CreateTaskRequest
- AccountEndpoints.MapAccountApi
- types.ts
- MilestoneWorkflow
- submit.svelte.ts
- schema.d.ts
- CompletionListResponse
- WebAppHostingTests.cs
- ETags.Version
- CLAUDE.md
- MilestoneRequest
- TopBar.svelte
- tsconfig.json
- README.md

## God Nodes (most connected - your core abstractions)
1. `TaskItem` - 182 edges
2. `TaskResponse` - 154 edges
3. `TasksApiTests` - 140 edges
4. `TaskTracker.Api.Model` - 101 edges
5. `TaskWorkflow` - 101 edges
6. `FakeTaskRepository` - 82 edges
7. `TaskTracker.Api.Dtos` - 81 edges
8. `MilestonesApiTests` - 72 edges
9. `StatusType` - 69 edges
10. `CopyApiTests` - 67 edges

## Surprising Connections (you probably didn't know these)
- `Task 10: Selecting and dragging in the view` --references--> `handleApiError()`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-group-map.md → TaskTracker.Web/src/state/session.svelte.ts
- `Task 5: Form drafts and validation (pure)` --references--> `GroupRequest`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Api/Dtos/GroupRequest.cs
- `Task 5: Form drafts and validation (pure)` --references--> `MilestoneRequest`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Api/Dtos/MilestoneRequest.cs
- `Task 2: API layer` --references--> `StatusType`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-app-shell-and-views.md → TaskTracker.Api/Model/StatusType.cs
- `Task 9: Selecting and adding to groups (rules and state)` --references--> `UnauthorizedError`  [INFERRED]
  docs/superpowers/plans/2026-11-30-web-group-map.md → TaskTracker.Web/src/api/client.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (113 total, 49 thin omitted)

### Community 0 - "TaskRepository"
Cohesion: 0.07
Nodes (19): SearchScope, Title, TitleAndDescription, SortOrder, Asc, Desc, TaskSort, CreatedAt (+11 more)

### Community 1 - "ActionResult"
Cohesion: 0.11
Nodes (9): ApiControllerBase, GroupsController, MilestonesController, TasksController, Now, BulkTasksResponse, CompletionRequest, Note (+1 more)

### Community 2 - "Dashboard.svelte"
Cohesion: 0.09
Nodes (33): BOARD_STATUSES, emptyFilter, Filter, isFilterActive(), SEARCH_DEBOUNCE_MS, toTaskQuery(), filter, clearSelection() (+25 more)

### Community 3 - "ServiceProblem"
Cohesion: 0.07
Nodes (17): ProblemKind, Conflict, NotFound, PreconditionFailed, Validation, ServiceProblem, Detail, Errors (+9 more)

### Community 5 - "Task Workflow & Groups"
Cohesion: 0.11
Nodes (3): SetTaskGroupsRequest, GroupIds, TaskWorkflowTests

### Community 8 - "NotesApiTests"
Cohesion: 0.21
Nodes (3): NoteListResponse, NoteResponse, NotesApiTests

### Community 9 - "TaskDbContext"
Cohesion: 0.07
Nodes (21): TaskDbContext, Completions, Dependencies, Groups, Milestones, TaskGroups, Tasks, TaskCompletion (+13 more)

### Community 12 - "Group"
Cohesion: 0.13
Nodes (10): Group, Archived, Color, Description, Id, Links, Name, OwnerId (+2 more)

### Community 14 - "ImportNames"
Cohesion: 0.12
Nodes (6): GroupName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 15 - "Bulk Complete API Tests"
Cohesion: 0.10
Nodes (4): CommandCounter, Count, BulkCompleteApiTests, SaveGate

### Community 17 - "ImportTaskRequest"
Cohesion: 0.06
Nodes (38): ImportNoteRequest, Body, CreatedAt, Kind, ImportRequest, CreateMissing, Tasks, ImportTaskRequest (+30 more)

### Community 18 - "ServiceResult"
Cohesion: 0.13
Nodes (11): HistoryRequest, CompletedAt, CreatedAt, SetTaskMilestoneRequest, MilestoneId, SaveGuard, ServiceResult, Problem (+3 more)

### Community 19 - "DTO Namespace Imports"
Cohesion: 0.07
Nodes (6): TaskTracker.Api.Dtos, MovePosition, First, Last, ReachMilestoneRequest, MoveOpenTasksTo

### Community 20 - "FakeMilestoneRepository"
Cohesion: 0.10
Nodes (7): IMilestoneRepository, FakeMilestoneRepository, All, GroupIds, Notes, Saves, Tasks

### Community 22 - "README Concepts"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.07
Nodes (34): openapi-fetch, openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite (+26 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.12
Nodes (7): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Service, TaskTracker.Api.Repositories, TaskTracker.Tests, BatchOrder

### Community 31 - "Auth-Off Tests"
Cohesion: 0.06
Nodes (15): AuthOffTests, Factory, CompletionsApiTests, CorsDefaultTests, Factory, FixedWindowRateLimitTests, Factory, RateLimitBeforeAuthTests (+7 more)

### Community 32 - "TaskItem Entity"
Cohesion: 0.04
Nodes (33): TaskItem, Assignee, CompletionCount, Dependencies, Description, DueDate, FollowUpDate, History (+25 more)

### Community 33 - "Task Copy Request"
Cohesion: 0.15
Nodes (10): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, SetTaskBlockedByRequest (+2 more)

### Community 34 - "Move Position DTOs"
Cohesion: 0.18
Nodes (6): MoveTaskRequest, After, Before, Position, Ranks, RankWorkflowTests

### Community 35 - "HashSet"
Cohesion: 0.11
Nodes (6): CompletionListResponse, ImportResponse, GroupMembership, GroupTree, GroupTaskCounts, TaskTree

### Community 37 - "colors.ts"
Cohesion: 0.11
Nodes (30): Task 4: Colours and marks (pure), Task 9: Shared components, Task 8: Map view (rendering, pan, zoom, key, minimap), Group, colors, { groups, size = 16 }, names, chromaOf() (+22 more)

### Community 38 - "forms.ts"
Cohesion: 0.17
Nodes (21): Task 5: Form drafts and validation (pure), NewGroup, NewMilestone, emptyGroupDraft(), emptyMilestoneDraft(), emptyTaskDraft(), GroupDraft, groupRequest() (+13 more)

### Community 39 - "WebAppHostingTests"
Cohesion: 0.11
Nodes (4): WebAppHostingTests, Accounts, Keyed, Open

### Community 40 - "LinksRuleTests"
Cohesion: 0.23
Nodes (4): SetTaskLinksRequest, Links, Link, LinksRuleTests

### Community 42 - "StatusMovesWorkflowTests"
Cohesion: 0.07
Nodes (27): TaskPatchRequest, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, LinkedTaskId (+19 more)

### Community 44 - "TaskWorkflow"
Cohesion: 0.06
Nodes (22): RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs, LastOccurrenceException, TaskService, Step, TaskWorkflow, ImportNode (+14 more)

### Community 45 - "GroupRequest"
Cohesion: 0.14
Nodes (9): GroupMappings, GroupRequest, Archived, Color, Description, Links, Name, ParentId (+1 more)

### Community 46 - "Auth-On Tests"
Cohesion: 0.12
Nodes (3): AuthOnTests, CorsAllowListTests, ETagTests

### Community 47 - "Progress & Assignee Rules"
Cohesion: 0.19
Nodes (3): SetTaskAssigneeRequest, Assignee, ProgressAndAssigneeRuleTests

### Community 49 - "Milestone"
Cohesion: 0.10
Nodes (12): Milestone, Description, GroupId, Id, Kind, Name, OwnerId, ReachedAt (+4 more)

### Community 50 - "TaskCard.svelte"
Cohesion: 0.11
Nodes (16): chipTitle, dimmed, due, overdue, {
    task,
    groups,
    size = 'compact',
    selected = false,
    onselect,
  }, groupOptions(), isInGroup(), milestoneOptions() (+8 more)

### Community 51 - "NoteWorkflow.AddAsync"
Cohesion: 0.06
Nodes (25): NotesController, Notes, NoteRequest, Body, Kind, NoteMappings, NoteKind, Decision (+17 more)

### Community 52 - "Auth Env & Allowed Hosts Tests"
Cohesion: 0.12
Nodes (10): AccountTool, AppUser, AccountsTests, AuthEnvironmentVariableStyleTests, Factory, AllowedHostsTests, Factory, HardenedApiFactory (+2 more)

### Community 53 - "Authentication Handlers"
Cohesion: 0.14
Nodes (4): ApiKeyAuthenticationHandler, ApiKeyStore, Count, Enabled

### Community 54 - "TimeProvider"
Cohesion: 0.07
Nodes (18): TimeZoneHardening, ZonedTimeProvider, LocalTimeZone, TimestampFrequency, Program, ApiFixture, Clock, Commands (+10 more)

### Community 55 - "ReminderRuleTests"
Cohesion: 0.15
Nodes (8): ReminderDto, MinutesBefore, Of, ReminderMappings, Reminder, ReminderAnchor, Due, Scheduled

### Community 58 - "Status Types"
Cohesion: 0.13
Nodes (10): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+2 more)

### Community 59 - "TaskTracker.Api.Data"
Cohesion: 0.08
Nodes (3): TaskTracker.Api.Hardening, TaskTracker.Api.Infrastructure, TaskTracker.Api.Data

### Community 61 - "Import Input Formatter"
Cohesion: 0.17
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "ApiKeyExtensions.AddApiKeyAuth"
Cohesion: 0.15
Nodes (4): AccountDefaults, ApiKeyAuthorizationHandler, ApiKeyExtensions, ApiKeyRequirement

### Community 64 - "Recurrence Limit Tests"
Cohesion: 0.25
Nodes (3): RecurrenceLimitTests, FixedClock, LocalTimeZone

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

### Community 72 - "ApiKeyExtensions.AddApiKeyAuth"
Cohesion: 0.22
Nodes (3): AccountsExtensions, ConfigList, HardeningExtensions

### Community 73 - "TaskInput"
Cohesion: 0.09
Nodes (22): TaskInput, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, LinkedTaskId (+14 more)

### Community 74 - "CancellationToken"
Cohesion: 0.06
Nodes (11): GroupLink, GroupRepository, GroupParentLink, GroupWithCount, Milestones, IGroupRepository, FakeGroupRepository, All (+3 more)

### Community 78 - "UpdateTaskRequest"
Cohesion: 0.15
Nodes (6): UpdateTaskRequest, Status, HistoryModel, CompletedAt, CreatedAt, UpdatedAt

### Community 79 - "IReadOnlyCollection"
Cohesion: 0.04
Nodes (24): BulkCompleteRequest, Ids, Note, GroupMilestones, CompletionPage, ITaskRepository, MilestoneName, TagCount (+16 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 81 - "ApiKeyAuthentication.cs"
Cohesion: 0.11
Nodes (7): ApiKeyDefaults, HttpCurrentUser, Id, ICurrentUser, Id, NoCurrentUser, Id

### Community 86 - "IEnumerable"
Cohesion: 0.15
Nodes (6): LinkDto, Label, ThumbnailUrl, Url, LinkMappings, NoPathSeparatorAttribute

### Community 90 - "Review Focus"
Cohesion: 0.18
Nodes (10): Global Constraints, Review Focus, Task 10: Selecting and dragging in the view, Task 12: Final check and notes, Task 1: Geometry, Task 2: Regions (where a card may go), Task 3: Group layout, Task 4: Placing cards (+2 more)

### Community 91 - "ControllerBase"
Cohesion: 0.28
Nodes (3): ServiceResultExtensions, TagsController, BoomController

### Community 92 - "compilerOptions"
Cohesion: 0.14
Nodes (13): @tsconfig/svelte/tsconfig.json, compilerOptions, allowArbitraryExtensions, allowJs, checkJs, module, moduleDetection, noEmit (+5 more)

### Community 97 - "CreateTaskRequest"
Cohesion: 0.09
Nodes (14): CreateTaskRequest, CompletedAt, CreatedAt, Status, CopyNode, Index, Parent, Path (+6 more)

### Community 99 - "types.ts"
Cohesion: 0.09
Nodes (41): Task 11: Dashboard view, Task 12: Board view, Task 6: Dashboard and Board logic (pure), Task 11: Removing, keyboard, search, cached layout, Task 6: Hints and loading rules (pure), Task 7: Map state (layout, tasks, stats), Task 9: Selecting and adding to groups (rules and state), vitest (+33 more)

### Community 101 - "submit.svelte.ts"
Cohesion: 0.07
Nodes (46): Task 10: Add popovers and Filter popover, Task 2: API layer, Task 7: Shared state, Constraints, api, ChangedElsewhereError, createApi(), ifMatch() (+38 more)

### Community 102 - "schema.d.ts"
Cohesion: 0.15
Nodes (11): RFC-7396, Global Constraints, Review Focus, Task 13: Final check and graph, Task 1: Branch, folder skeleton, move Login, Web app shell, popovers, Dashboard and Board: Implementation Plan, components, $defs (+3 more)

### Community 110 - "MilestoneRequest"
Cohesion: 0.11
Nodes (12): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate (+4 more)

### Community 114 - "TopBar.svelte"
Cohesion: 0.08
Nodes (29): Task 3: View and filter logic (pure), Task 8: App shell, svelte, busy, email, error, { onsignedin }, password (+21 more)

## Knowledge Gaps
- **330 isolated node(s):** `Now`, `Ids`, `Note`, `Note`, `Title` (+325 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 702 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **49 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `StatusType` connect `Status Types` to `TaskRepository`, `ActionResult`, `ServiceProblem`, `Task Workflow & Groups`, `Milestone Mappings`, `Dependency Tests`, `WaitingAndReviewApiTests`, `Bulk Complete API Tests`, `ImportTaskRequest`, `ServiceResult`, `DTO Namespace Imports`, `TaskDtoTests`, `Task Service Recurrence Tests`, `TaskItem Entity`, `Task Copy Request`, `Move Position DTOs`, `HashSet`, `StatusMovesWorkflowTests`, `Auth-On Tests`, `UpdateTaskRequest`, `IReadOnlyCollection`, `IEnumerable`, `CreateTaskRequest`, `submit.svelte.ts`?**
  _High betweenness centrality (0.116) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Now`, `Ids`, `Note` to the rest of the system?**
  _330 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `TaskRepository` be split into smaller, more focused modules?**
  _Cohesion score 0.06666666666666667 - nodes in this community are weakly interconnected._
- **Why does `Task 2: API layer` connect `submit.svelte.ts` to `Status Types`, `schema.d.ts`?**
  _High betweenness centrality (0.102) - this node is a cross-community bridge._
- **Should `ActionResult` be split into smaller, more focused modules?**
  _Cohesion score 0.11187607573149742 - nodes in this community are weakly interconnected._
- **Why does `Task 5: Form drafts and validation (pure)` connect `forms.ts` to `MilestoneRequest`, `GroupRequest`, `schema.d.ts`?**
  _High betweenness centrality (0.091) - this node is a cross-community bridge._