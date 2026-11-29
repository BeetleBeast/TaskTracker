# Graph Report - TaskTracker  (2026-11-29)

## Corpus Check
- 188 files · ~174,396 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 3086 nodes · 12534 edges · 119 communities (76 shown, 43 thin omitted)
- Extraction: 91% EXTRACTED · 9% INFERRED · 0% AMBIGUOUS · INFERRED: 1078 edges (avg confidence: 0.83)
- Token cost: 109,739 input · 0 output

## Graph Freshness
- Built from commit: `5cd4efb0`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- ITaskRepository.cs
- TaskResponse
- ValidationErrors
- Milestone API Tests
- Task Workflow & Groups
- Milestone Mappings
- Task Copy Tests
- NotesApiTests
- CompletionsApiTests
- Dependency Tests
- Rank & Ordering Tests
- Group
- WaitingAndReviewApiTests
- ImportNames
- Bulk Complete API Tests
- Task Patch Tests
- Import Request DTOs
- ServiceResult
- DTO Namespace Imports
- Milestone
- HashSet
- README Concepts
- package.json
- Import API Tests
- Group Request DTO
- TasksApiTests.NewName
- TaskTracker.Api.Model
- Task Service Recurrence Tests
- TestSqlServer.CreateDatabaseAsync
- Auth-Off Tests
- TaskItem Entity
- Task Copy Request
- Move Position DTOs
- HashSet
- Group Response & Concurrency Tests
- GroupWithCount
- MilestonesController.GetAll
- TaskMilestoneWorkflowTests
- LinksRuleTests
- AccountSignInTests
- TaskPatchRequest
- Test Infrastructure Imports
- DateTime
- GroupRequest
- Auth-On Tests
- Progress & Assignee Rules
- HardeningExtensions.UseApiHardening
- Hardening & Formatter Imports
- GroupWorkflow
- Notes Controller & Repository
- Auth Env & Allowed Hosts Tests
- Authentication Handlers
- TestClock
- ReminderRuleTests
- Task
- ApiKeyAuthentication.cs
- Status Types
- IReadOnlyList
- TaskDbContext
- Import Input Formatter
- ApiKeyAuthorizationHandler
- Recurrence Limit Tests
- NuGet Packages
- JsonElement
- Func
- Rate Limiting & Health
- Launch Settings
- SetTaskBlockedByRequest
- UpdateTaskRequest
- ApiKeyExtensions.AddApiKeyAuth
- TaskInput
- FakeGroupRepository
- HttpClient
- ILogger
- Error Handling
- Batch Order Sorting
- IReadOnlyCollection
- compilerOptions
- HistoryRequest
- ApiFixture
- Copilot Instructions
- License
- TaskPersistenceTests
- IEnumerable
- TaskMappings
- ZonedTimeProvider
- RemindersApiTests
- GroupsController.GetById
- compilerOptions
- NoteWorkflow.AddAsync
- WebAppHostingTests
- TaskCompletion
- HealthExtensions
- CopyNode
- ReminderRuleTests
- App.svelte
- client.ts
- schema.d.ts
- CompletionListResponse
- scripts
- Login.svelte
- openapi-fetch
- ServiceResult
- CLAUDE.md
- NoteKind
- MilestoneRequest
- ProblemKind
- RepeatFrom
- SearchScope
- SortOrder
- tsconfig.json
- TestWebRoot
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
9. `StatusType` - 68 edges
10. `CopyApiTests` - 67 edges

## Surprising Connections (you probably didn't know these)
- `FakeGroupRepository` --references--> `Group`  [EXTRACTED]
  TaskTracker.Tests/Fakes/FakeGroupRepository.cs → TaskTracker.Api/Model/Group.cs
- `FakeTaskRepository` --references--> `Group`  [EXTRACTED]
  TaskTracker.Tests/Fakes/FakeTaskRepository.cs → TaskTracker.Api/Model/Group.cs
- `FakeTaskRepository` --references--> `Milestone`  [EXTRACTED]
  TaskTracker.Tests/Fakes/FakeTaskRepository.cs → TaskTracker.Api/Model/Milestone.cs
- `TaskWorkflowTests` --references--> `StatusType`  [EXTRACTED]
  TaskTracker.Tests/TaskWorkflowTests.cs → TaskTracker.Api/Model/StatusType.cs
- `FakeTaskRepository` --references--> `TaskCompletion`  [EXTRACTED]
  TaskTracker.Tests/Fakes/FakeTaskRepository.cs → TaskTracker.Api/Model/TaskCompletion.cs

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (119 total, 43 thin omitted)

### Community 0 - "ITaskRepository.cs"
Cohesion: 0.10
Nodes (11): TaskSort, CreatedAt, DueDate, Priority, Rank, ScheduledDate, Title, UpdatedAt (+3 more)

### Community 1 - "TaskResponse"
Cohesion: 0.24
Nodes (3): TasksController, Now, TaskResponse

### Community 3 - "ValidationErrors"
Cohesion: 0.09
Nodes (10): ServiceProblem, Detail, Errors, Kind, Title, ValidationErrors, IsEmpty, Messages (+2 more)

### Community 5 - "Task Workflow & Groups"
Cohesion: 0.09
Nodes (4): SetTaskGroupsRequest, GroupIds, BulkCompleteWorkflowTests, TaskWorkflowTests

### Community 6 - "Milestone Mappings"
Cohesion: 0.14
Nodes (3): MilestoneWorkflow, Now, MilestoneWorkflowTests

### Community 8 - "NotesApiTests"
Cohesion: 0.18
Nodes (4): NoteListResponse, NoteMappings, NoteResponse, NotesApiTests

### Community 12 - "Group"
Cohesion: 0.11
Nodes (10): Group, Archived, Color, Description, Id, Links, Name, OwnerId (+2 more)

### Community 13 - "WaitingAndReviewApiTests"
Cohesion: 0.06
Nodes (11): CreateTaskRequest, CompletedAt, CreatedAt, Status, HistoryModel, CompletedAt, CreatedAt, UpdatedAt (+3 more)

### Community 14 - "ImportNames"
Cohesion: 0.13
Nodes (6): GroupName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 15 - "Bulk Complete API Tests"
Cohesion: 0.09
Nodes (5): AccountEndpoints, CommandCounter, Count, BulkCompleteApiTests, SaveGate

### Community 17 - "Import Request DTOs"
Cohesion: 0.05
Nodes (49): ImportNoteRequest, Body, CreatedAt, Kind, ImportRequest, CreateMissing, Tasks, ImportTaskRequest (+41 more)

### Community 18 - "ServiceResult"
Cohesion: 0.23
Nodes (4): ServiceResult, Problem, Succeeded, Value

### Community 19 - "DTO Namespace Imports"
Cohesion: 0.09
Nodes (7): TaskTracker.Api.Dtos, CompletionRequest, Note, NoPathSeparatorAttribute, ReachMilestoneRequest, MoveOpenTasksTo, TagResponse

### Community 20 - "Milestone"
Cohesion: 0.06
Nodes (19): Milestone, Description, GroupId, Id, Kind, Name, OwnerId, ReachedAt (+11 more)

### Community 22 - "README Concepts"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.12
Nodes (21): openapi-typescript, svelte-check, @sveltejs/vite-plugin-svelte, @tsconfig/svelte, @types/node, typescript, vite, vitest (+13 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.09
Nodes (7): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Infrastructure, TaskTracker.Api.Service, TaskTracker.Api.Repositories, BatchOrder

### Community 31 - "Auth-Off Tests"
Cohesion: 0.06
Nodes (14): AuthOffTests, Factory, CorsDefaultTests, Factory, FixedWindowRateLimitTests, Factory, RateLimitBeforeAuthTests, Factory (+6 more)

### Community 32 - "TaskItem Entity"
Cohesion: 0.05
Nodes (31): TaskItem, Assignee, CompletionCount, Dependencies, Description, DueDate, FollowUpDate, History (+23 more)

### Community 33 - "Task Copy Request"
Cohesion: 0.18
Nodes (8): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, CopyWorkflowTests

### Community 34 - "Move Position DTOs"
Cohesion: 0.14
Nodes (9): MovePosition, First, Last, MoveTaskRequest, After, Before, Position, Ranks (+1 more)

### Community 35 - "HashSet"
Cohesion: 0.19
Nodes (4): GroupLink, GroupMembership, GroupTree, GroupRepository

### Community 36 - "Group Response & Concurrency Tests"
Cohesion: 0.14
Nodes (3): GroupResponse, ConcurrencyApiTests, LinksApiTests

### Community 37 - "GroupWithCount"
Cohesion: 0.28
Nodes (3): GroupMilestones, GroupWithCount, Milestones

### Community 38 - "MilestonesController.GetAll"
Cohesion: 0.14
Nodes (3): ServiceResultExtensions, TagsController, BoomController

### Community 39 - "TaskMilestoneWorkflowTests"
Cohesion: 0.27
Nodes (3): SetTaskMilestoneRequest, MilestoneId, TaskMilestoneWorkflowTests

### Community 40 - "LinksRuleTests"
Cohesion: 0.19
Nodes (8): LinkDto, Label, ThumbnailUrl, Url, SetTaskLinksRequest, Links, Link, LinksRuleTests

### Community 42 - "TaskPatchRequest"
Cohesion: 0.06
Nodes (27): TaskPatchRequest, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, LinkedTaskId (+19 more)

### Community 43 - "Test Infrastructure Imports"
Cohesion: 0.13
Nodes (3): TaskTracker.Tests, TaskTracker.Api.Data, SaveGuard

### Community 44 - "DateTime"
Cohesion: 0.12
Nodes (6): RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs, LastOccurrenceException, TaskService, Step

### Community 45 - "GroupRequest"
Cohesion: 0.13
Nodes (10): GroupMappings, GroupRequest, Archived, Color, Description, Links, Name, ParentId (+2 more)

### Community 46 - "Auth-On Tests"
Cohesion: 0.13
Nodes (4): AuthOnTests, Factory, CorsAllowListTests, Factory

### Community 47 - "Progress & Assignee Rules"
Cohesion: 0.17
Nodes (3): SetTaskAssigneeRequest, Assignee, ProgressAndAssigneeRuleTests

### Community 48 - "HardeningExtensions.UseApiHardening"
Cohesion: 0.21
Nodes (4): CorsHardening, HardeningExtensions, RateLimitHardening, TimeZoneHardening

### Community 51 - "Notes Controller & Repository"
Cohesion: 0.07
Nodes (15): NotesController, Notes, TaskNote, Body, CreatedAt, Id, Kind, TaskId (+7 more)

### Community 52 - "Auth Env & Allowed Hosts Tests"
Cohesion: 0.20
Nodes (6): AccountsTests, AuthEnvironmentVariableStyleTests, AllowedHostsTests, HardenedApiFactory, Logs, TimeZoneConfigurationTests

### Community 53 - "Authentication Handlers"
Cohesion: 0.13
Nodes (4): ApiKeyAuthenticationHandler, ApiKeyStore, Count, Enabled

### Community 54 - "TestClock"
Cohesion: 0.11
Nodes (9): TestClock, LocalTimeZone, Now, FixedClock, LocalTimeZone, FixedClock, LocalTimeZone, FixedClock (+1 more)

### Community 55 - "ReminderRuleTests"
Cohesion: 0.14
Nodes (8): ReminderDto, MinutesBefore, Of, ReminderMappings, Reminder, ReminderAnchor, Due, Scheduled

### Community 57 - "ApiKeyAuthentication.cs"
Cohesion: 0.09
Nodes (8): TaskTracker.Api.Hardening, ApiKeyDefaults, HttpCurrentUser, Id, ICurrentUser, Id, NoCurrentUser, Id

### Community 58 - "Status Types"
Cohesion: 0.15
Nodes (11): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+3 more)

### Community 59 - "IReadOnlyList"
Cohesion: 0.14
Nodes (4): BulkTasksResponse, ImportResponse, TaskDependencyView, Blocked

### Community 60 - "TaskDbContext"
Cohesion: 0.08
Nodes (14): TaskDbContext, Dependencies, Groups, Milestones, TaskGroups, Tasks, AccountTool, AppUser (+6 more)

### Community 61 - "Import Input Formatter"
Cohesion: 0.13
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 65 - "NuGet Packages"
Cohesion: 0.12
Nodes (17): coverlet.collector (6.0.2), Ical.Net (5.2.4), Microsoft.AspNetCore.Identity.EntityFrameworkCore (9.0.23), Microsoft.AspNetCore.Mvc.Testing (9.0.23), Microsoft.AspNetCore.OpenApi (9.0.22), Microsoft.EntityFrameworkCore.SqlServer (9.0.23), Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore (9.0.23), Microsoft.NET.Test.Sdk (17.12.0) (+9 more)

### Community 68 - "Rate Limiting & Health"
Cohesion: 0.29
Nodes (7): RateLimitOptions, Enabled, Mode, PermitLimit, QueueLimit, SegmentsPerWindow, WindowSeconds

### Community 69 - "Launch Settings"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 71 - "UpdateTaskRequest"
Cohesion: 0.14
Nodes (4): TaskPatchMappings, UpdateTaskRequest, Status, TaskPatchDtoTests

### Community 72 - "ApiKeyExtensions.AddApiKeyAuth"
Cohesion: 0.15
Nodes (4): AccountDefaults, AccountsExtensions, ApiKeyExtensions, ConfigList

### Community 73 - "TaskInput"
Cohesion: 0.07
Nodes (25): BulkCompleteRequest, Ids, Note, TaskInput, Assignee, BlockedBy, Description, DueDate (+17 more)

### Community 74 - "FakeGroupRepository"
Cohesion: 0.11
Nodes (6): IGroupRepository, FakeGroupRepository, All, MilestoneCounts, Saves, TaskCounts

### Community 79 - "IReadOnlyCollection"
Cohesion: 0.04
Nodes (17): ITaskRepository, MilestoneName, TaskRank, TaskRepository, CurrentOwnerId, StoredOpenWork, FakeTaskRepository, All (+9 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 81 - "HistoryRequest"
Cohesion: 0.40
Nodes (3): HistoryRequest, CompletedAt, CreatedAt

### Community 82 - "ApiFixture"
Cohesion: 0.14
Nodes (6): Program, ApiFixture, Clock, Commands, SaveGate, ListLoggerProvider

### Community 88 - "ZonedTimeProvider"
Cohesion: 0.24
Nodes (5): ZonedTimeProvider, LocalTimeZone, TimestampFrequency, ZonedTimeProviderTests, UtcClock

### Community 91 - "GroupsController.GetById"
Cohesion: 0.24
Nodes (3): ApiControllerBase, GroupsController, MilestonesController

### Community 92 - "compilerOptions"
Cohesion: 0.14
Nodes (13): @tsconfig/svelte/tsconfig.json, compilerOptions, allowArbitraryExtensions, allowJs, checkJs, module, moduleDetection, noEmit (+5 more)

### Community 93 - "NoteWorkflow.AddAsync"
Cohesion: 0.27
Nodes (5): NoteRequest, Body, Kind, NoteWorkflow, NoteWorkflowTests

### Community 94 - "WebAppHostingTests"
Cohesion: 0.15
Nodes (3): WebAppHostingTests, Keyed, Open

### Community 95 - "TaskCompletion"
Cohesion: 0.09
Nodes (13): Completions, TaskCompletion, CompletedAt, DueDate, Id, Note, ScheduledDate, Skipped (+5 more)

### Community 97 - "CopyNode"
Cohesion: 0.17
Nodes (10): CopyNode, Index, Parent, Path, Place, Request, ShiftFailed, Source (+2 more)

### Community 100 - "App.svelte"
Cohesion: 0.17
Nodes (8): svelte, svelte@^5.59.1, api, count, sawUnauthorized, View, view, app

### Community 101 - "client.ts"
Cohesion: 0.29
Nodes (5): ChangedElsewhereError, createApi(), ifMatch(), throwOnAuthAndConflict, UnauthorizedError

### Community 102 - "schema.d.ts"
Cohesion: 0.29
Nodes (6): RFC-7396, components, $defs, operations, paths, webhooks

### Community 103 - "CompletionListResponse"
Cohesion: 0.38
Nodes (3): CompletionListResponse, CompletionMappings, CompletionResponse

### Community 104 - "scripts"
Cohesion: 0.29
Nodes (7): scripts, build, check, dev, gen:api, preview, test

### Community 105 - "Login.svelte"
Cohesion: 0.29
Nodes (5): busy, email, error, { onsignedin }, password

### Community 106 - "openapi-fetch"
Cohesion: 0.27
Nodes (6): openapi-fetch, dependencies, openapi-fetch@^0.17.0, typescript, overrides, openapi-typescript

### Community 107 - "ServiceResult"
Cohesion: 0.33
Nodes (3): ServiceResult, Problem, Succeeded

### Community 109 - "NoteKind"
Cohesion: 0.40
Nodes (4): NoteKind, Decision, Feedback, Log

### Community 110 - "MilestoneRequest"
Cohesion: 0.09
Nodes (13): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate (+5 more)

### Community 111 - "ProblemKind"
Cohesion: 0.40
Nodes (5): ProblemKind, Conflict, NotFound, PreconditionFailed, Validation

### Community 112 - "RepeatFrom"
Cohesion: 0.50
Nodes (3): RepeatFrom, Completion, Schedule

### Community 113 - "SearchScope"
Cohesion: 0.50
Nodes (3): SearchScope, Title, TitleAndDescription

### Community 114 - "SortOrder"
Cohesion: 0.50
Nodes (3): SortOrder, Asc, Desc

## Knowledge Gaps
- **330 isolated node(s):** `Now`, `Ids`, `Note`, `Note`, `Title` (+325 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 600 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **43 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `TaskItem` connect `TaskItem Entity` to `ITaskRepository.cs`, `TaskResponse`, `DateTime`, `ValidationErrors`, `Task Workflow & Groups`, `Milestone Mappings`, `WaitingAndReviewApiTests`, `Import Request DTOs`, `ServiceResult`, `DTO Namespace Imports`, `Milestone`, `HashSet`, `Task Service Recurrence Tests`, `Task Copy Request`, `Move Position DTOs`, `HashSet`, `LinksRuleTests`, `TaskPatchRequest`, `DateTime`, `Progress & Assignee Rules`, `ReminderRuleTests`, `Status Types`, `IReadOnlyList`, `TaskDbContext`, `Recurrence Limit Tests`, `UpdateTaskRequest`, `IReadOnlyCollection`, `TaskPersistenceTests`, `TaskMappings`, `TaskCompletion`, `CopyNode`, `RepeatFrom`?**
  _High betweenness centrality (0.069) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Now`, `Ids`, `Note` to the rest of the system?**
  _330 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `ITaskRepository.cs` be split into smaller, more focused modules?**
  _Cohesion score 0.09852216748768473 - nodes in this community are weakly interconnected._
- **Why does `ImportTaskRequest` connect `Import Request DTOs` to `DateTime`, `LinksRuleTests`, `WaitingAndReviewApiTests`, `IReadOnlyCollection`, `RepeatFrom`, `DTO Namespace Imports`, `ReminderRuleTests`, `Status Types`?**
  _High betweenness centrality (0.027) - this node is a cross-community bridge._
- **Should `ValidationErrors` be split into smaller, more focused modules?**
  _Cohesion score 0.09409701928696669 - nodes in this community are weakly interconnected._
- **Why does `TaskWorkflow` connect `ValidationErrors` to `TaskResponse`, `DateTime`, `Task Workflow & Groups`, `Import Request DTOs`, `ServiceResult`, `TaskTracker.Api.Model`, `TaskItem Entity`, `Task Copy Request`, `Move Position DTOs`, `TaskMilestoneWorkflowTests`, `LinksRuleTests`, `TaskPatchRequest`, `DateTime`, `Progress & Assignee Rules`, `Status Types`, `IReadOnlyCollection`, `ApiFixture`, `TaskCompletion`, `CopyNode`?**
  _High betweenness centrality (0.025) - this node is a cross-community bridge._