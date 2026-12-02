# Graph Report - TaskTracker  (2026-11-29)

## Corpus Check
- 188 files · ~175,018 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 4 file(s) not represented in the graph (top: (none) 2, .http 1, .config 1)

## Summary
- 3112 nodes · 12580 edges · 120 communities (78 shown, 42 thin omitted)
- Extraction: 91% EXTRACTED · 9% INFERRED · 0% AMBIGUOUS · INFERRED: 1078 edges (avg confidence: 0.83)
- Token cost: 109,739 input · 0 output

## Graph Freshness
- Built from commit: `5cd4efb0`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- ITaskRepository.cs
- ActionResult
- DateTime
- ValidationErrors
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
- GroupWorkflow.CreateAsync
- TaskPatchRequest
- Fact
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
- GroupWorkflow
- NoteWorkflow.AddAsync
- Auth Env & Allowed Hosts Tests
- Authentication Handlers
- TimeProvider
- ReminderRuleTests
- Task
- ApiKeyAuthentication.cs
- Status Types
- TaskTracker.Api.Data
- HardenedApiFactory.InitializeAsync
- Import Input Formatter
- ApiKeyExtensions.AddApiKeyAuth
- Recurrence Limit Tests
- NuGet Packages
- JsonElement
- TaskNote
- Rate Limiting & Health
- Launch Settings
- ImportNode
- UpdateTaskRequest
- ApiKeyExtensions.AddApiKeyAuth
- TaskInput
- CancellationToken
- HttpClient
- TaskWorkflow.ImportAsync
- Error Handling
- IReadOnlyCollection
- compilerOptions
- ICurrentUser
- CreateDoneApiTests
- Copilot Instructions
- License
- TaskPersistenceTests
- IEnumerable
- TaskMappings.ToResponse
- HardenedApiFactory.ConfigureWebHost
- ITaskRepository.NextRankAsync
- compilerOptions
- ImportNoteRequest
- WaitRequest
- BulkCompleteWorkflowTests
- HealthExtensions
- CopyNode
- AccountEndpoints.MapAccountApi
- vitest
- App.svelte
- client.ts
- schema.d.ts
- CompletionListResponse
- scripts
- Login.svelte
- overrides
- ETags.Version
- CLAUDE.md
- NoteKind
- MilestoneRequest
- ProblemKind
- SearchScope
- svelte
- tsconfig.json
- RecurrenceOptions
- README.md

## God Nodes (most connected - your core abstractions)
1. `TaskItem` - 182 edges
2. `TaskResponse` - 154 edges
3. `TasksApiTests` - 140 edges
4. `TaskWorkflow` - 101 edges
5. `TaskTracker.Api.Model` - 100 edges
6. `FakeTaskRepository` - 82 edges
7. `TaskTracker.Api.Dtos` - 81 edges
8. `MilestonesApiTests` - 72 edges
9. `StatusType` - 68 edges
10. `CopyApiTests` - 67 edges

## Surprising Connections (you probably didn't know these)
- `ApiFixture` --references--> `Program`  [EXTRACTED]
  TaskTracker.Tests/ApiFixture.cs → TaskTracker.Api/Program.cs
- `HardenedApiFactory` --references--> `Program`  [EXTRACTED]
  TaskTracker.Tests/HardenedApiFactory.cs → TaskTracker.Api/Program.cs
- `FakeGroupRepository` --references--> `Group`  [EXTRACTED]
  TaskTracker.Tests/Fakes/FakeGroupRepository.cs → TaskTracker.Api/Model/Group.cs
- `FakeTaskRepository` --references--> `Group`  [EXTRACTED]
  TaskTracker.Tests/Fakes/FakeTaskRepository.cs → TaskTracker.Api/Model/Group.cs
- `WaitingAndReviewApiTests` --references--> `StatusMove`  [EXTRACTED]
  TaskTracker.Tests/WaitingAndReviewApiTests.cs → TaskTracker.Api/Service/StatusMoves.cs

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]

## Communities (120 total, 42 thin omitted)

### Community 0 - "ITaskRepository.cs"
Cohesion: 0.13
Nodes (13): SortOrder, Asc, Desc, TaskSort, CreatedAt, DueDate, Priority, Rank (+5 more)

### Community 1 - "ActionResult"
Cohesion: 0.09
Nodes (10): ApiControllerBase, GroupsController, MilestonesController, NotesController, ServiceResultExtensions, TagsController, TasksController, Now (+2 more)

### Community 3 - "ValidationErrors"
Cohesion: 0.11
Nodes (5): ValidationErrors, IsEmpty, Messages, TaskWorkflow, Now

### Community 5 - "Task Workflow & Groups"
Cohesion: 0.10
Nodes (3): SetTaskGroupsRequest, GroupIds, TaskWorkflowTests

### Community 6 - "Milestone Mappings"
Cohesion: 0.14
Nodes (3): MilestoneWorkflow, Now, MilestoneWorkflowTests

### Community 7 - "Task Copy Tests"
Cohesion: 0.11
Nodes (3): CopyTaskResponse, ImportResponse, CopyApiTests

### Community 8 - "NotesApiTests"
Cohesion: 0.18
Nodes (4): NoteListResponse, NoteMappings, NoteResponse, NotesApiTests

### Community 9 - "TaskDbContext"
Cohesion: 0.07
Nodes (22): TaskDbContext, Completions, Dependencies, Groups, Milestones, TaskGroups, Tasks, TaskCompletion (+14 more)

### Community 11 - "Rank & Ordering Tests"
Cohesion: 0.10
Nodes (4): TaskListResponse, TaskResponse, RankApiTests, RemindersApiTests

### Community 12 - "Group"
Cohesion: 0.11
Nodes (10): Group, Archived, Color, Description, Id, Links, Name, OwnerId (+2 more)

### Community 14 - "ImportNames"
Cohesion: 0.12
Nodes (7): GroupName, MilestoneName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 17 - "ImportTaskRequest"
Cohesion: 0.08
Nodes (26): ImportTaskRequest, Assignee, BlockedBy, CompletedAt, CreatedAt, Description, DueDate, FollowUpDate (+18 more)

### Community 18 - "ServiceResult"
Cohesion: 0.10
Nodes (14): SetTaskBlockedByRequest, BlockedBy, ServiceProblem, Detail, Errors, Kind, Title, ServiceResult (+6 more)

### Community 19 - "DTO Namespace Imports"
Cohesion: 0.08
Nodes (11): TaskTracker.Api.Dtos, TaskTracker.Api.Controllers, CompletionRequest, Note, MovePosition, First, Last, NoPathSeparatorAttribute (+3 more)

### Community 20 - "FakeMilestoneRepository"
Cohesion: 0.10
Nodes (8): IMilestoneRepository, MilestoneRepository, FakeMilestoneRepository, All, GroupIds, Notes, Saves, Tasks

### Community 21 - "TaskDtoTests"
Cohesion: 0.11
Nodes (5): CreateTaskRequest, CompletedAt, CreatedAt, Status, TaskDtoTests

### Community 22 - "README Concepts"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "package.json"
Cohesion: 0.13
Nodes (20): openapi-fetch, openapi-typescript, svelte-check, @tsconfig/svelte, @types/node, typescript, vite, dependencies (+12 more)

### Community 28 - "TaskTracker.Api.Model"
Cohesion: 0.10
Nodes (6): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Service, TaskTracker.Api.Repositories, BatchOrder

### Community 31 - "Auth-Off Tests"
Cohesion: 0.06
Nodes (15): AuthOffTests, Factory, CorsDefaultTests, Factory, LinksApiTests, FixedWindowRateLimitTests, Factory, RateLimitBeforeAuthTests (+7 more)

### Community 32 - "TaskItem Entity"
Cohesion: 0.05
Nodes (32): TaskItem, Assignee, CompletionCount, Dependencies, Description, DueDate, FollowUpDate, History (+24 more)

### Community 33 - "Task Copy Request"
Cohesion: 0.22
Nodes (8): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, CopyWorkflowTests

### Community 34 - "Move Position DTOs"
Cohesion: 0.19
Nodes (5): MoveTaskRequest, After, Before, Position, RankWorkflowTests

### Community 35 - "HashSet"
Cohesion: 0.10
Nodes (8): HistoryRequest, CompletedAt, CreatedAt, GroupLink, GroupMembership, GroupTree, GroupTaskCounts, TaskTree

### Community 36 - "Group Response & Concurrency Tests"
Cohesion: 0.12
Nodes (4): DbErrors, GroupResponse, ConcurrencyApiTests, ListLogger

### Community 37 - "GroupWorkflow.CreateAsync"
Cohesion: 0.27
Nodes (4): GroupTaskCount, GroupMilestones, GroupWithCount, Milestones

### Community 38 - "TaskPatchRequest"
Cohesion: 0.07
Nodes (26): BulkCompleteRequest, Ids, Note, TaskPatchRequest, Assignee, BlockedBy, Description, DueDate (+18 more)

### Community 39 - "Fact"
Cohesion: 0.11
Nodes (5): SetTaskMilestoneRequest, MilestoneId, BatchOrderTests, TaskMilestoneWorkflowTests, WebAppHostingTests

### Community 40 - "LinksRuleTests"
Cohesion: 0.19
Nodes (8): LinkDto, Label, ThumbnailUrl, Url, SetTaskLinksRequest, Links, Link, LinksRuleTests

### Community 45 - "GroupRequest"
Cohesion: 0.17
Nodes (8): GroupMappings, GroupRequest, Archived, Color, Description, Links, Name, ParentId

### Community 46 - "Auth-On Tests"
Cohesion: 0.13
Nodes (3): AuthOnTests, CorsAllowListTests, ETagTests

### Community 47 - "Progress & Assignee Rules"
Cohesion: 0.16
Nodes (3): SetTaskAssigneeRequest, Assignee, ProgressAndAssigneeRuleTests

### Community 48 - "HardeningExtensions.UseApiHardening"
Cohesion: 0.16
Nodes (5): TaskTracker.Api.Hosting, CorsHardening, HardeningExtensions, TimeZoneHardening, WebAppHosting

### Community 49 - "Milestone"
Cohesion: 0.09
Nodes (11): Milestone, Description, GroupId, Id, Kind, Name, OwnerId, ReachedAt (+3 more)

### Community 51 - "NoteWorkflow.AddAsync"
Cohesion: 0.10
Nodes (12): NoteRequest, Body, Kind, INoteRepository, NotePage, NoteRepository, NoteWorkflow, FakeNoteRepository (+4 more)

### Community 52 - "Auth Env & Allowed Hosts Tests"
Cohesion: 0.13
Nodes (10): AuthEnvironmentVariableStyleTests, Factory, AllowedHostsTests, Factory, HardenedApiFactory, Logs, TimeZoneConfigurationTests, Accounts (+2 more)

### Community 53 - "Authentication Handlers"
Cohesion: 0.14
Nodes (4): ApiKeyAuthenticationHandler, ApiKeyStore, Count, Enabled

### Community 54 - "TimeProvider"
Cohesion: 0.09
Nodes (12): ZonedTimeProvider, LocalTimeZone, TimestampFrequency, TestClock, LocalTimeZone, Now, FixedClock, LocalTimeZone (+4 more)

### Community 55 - "ReminderRuleTests"
Cohesion: 0.15
Nodes (9): ReminderDto, MinutesBefore, Of, ReminderMappings, Reminder, ReminderAnchor, Due, Scheduled (+1 more)

### Community 57 - "ApiKeyAuthentication.cs"
Cohesion: 0.06
Nodes (5): TaskTracker.Api.Hardening, TaskTracker.Api.Formatters, ApiKeyDefaults, RateLimitHardening, Program

### Community 58 - "Status Types"
Cohesion: 0.13
Nodes (10): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+2 more)

### Community 59 - "TaskTracker.Api.Data"
Cohesion: 0.13
Nodes (3): TaskTracker.Api.Infrastructure, TaskTracker.Api.Data, SaveGuard

### Community 60 - "HardenedApiFactory.InitializeAsync"
Cohesion: 0.20
Nodes (3): AccountTool, AppUser, AccountsTests

### Community 61 - "Import Input Formatter"
Cohesion: 0.18
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "ApiKeyExtensions.AddApiKeyAuth"
Cohesion: 0.16
Nodes (4): AccountDefaults, ApiKeyAuthorizationHandler, ApiKeyExtensions, ApiKeyRequirement

### Community 64 - "Recurrence Limit Tests"
Cohesion: 0.26
Nodes (3): RecurrenceLimitTests, FixedClock, LocalTimeZone

### Community 65 - "NuGet Packages"
Cohesion: 0.12
Nodes (17): coverlet.collector (6.0.2), Ical.Net (5.2.4), Microsoft.AspNetCore.Identity.EntityFrameworkCore (9.0.23), Microsoft.AspNetCore.Mvc.Testing (9.0.23), Microsoft.AspNetCore.OpenApi (9.0.22), Microsoft.EntityFrameworkCore.SqlServer (9.0.23), Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore (9.0.23), Microsoft.NET.Test.Sdk (17.12.0) (+9 more)

### Community 67 - "TaskNote"
Cohesion: 0.16
Nodes (7): Notes, TaskNote, Body, CreatedAt, Id, Kind, TaskId

### Community 68 - "Rate Limiting & Health"
Cohesion: 0.29
Nodes (7): RateLimitOptions, Enabled, Mode, PermitLimit, QueueLimit, SegmentsPerWindow, WindowSeconds

### Community 69 - "Launch Settings"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 70 - "ImportNode"
Cohesion: 0.13
Nodes (14): ImportNode, Blockers, Children, GroupIds, Index, Key, MilestoneId, Parent (+6 more)

### Community 71 - "UpdateTaskRequest"
Cohesion: 0.19
Nodes (4): TaskPatchMappings, UpdateTaskRequest, Status, TaskPatchDtoTests

### Community 73 - "TaskInput"
Cohesion: 0.07
Nodes (25): TaskInput, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, LinkedTaskId (+17 more)

### Community 74 - "CancellationToken"
Cohesion: 0.07
Nodes (8): GroupRepository, GroupParentLink, IGroupRepository, FakeGroupRepository, All, MilestoneCounts, Saves, TaskCounts

### Community 76 - "TaskWorkflow.ImportAsync"
Cohesion: 0.30
Nodes (5): ImportRequest, CreateMissing, Tasks, ImportOutcome, ImportWorkflowTests

### Community 79 - "IReadOnlyCollection"
Cohesion: 0.04
Nodes (23): CompletionPage, ITaskRepository, ParentLink, TagCount, TaskDependencyView, Blocked, TaskRank, TaskRepository (+15 more)

### Community 80 - "compilerOptions"
Cohesion: 0.12
Nodes (16): compilerOptions, allowImportingTsExtensions, erasableSyntaxOnly, lib, module, moduleDetection, noEmit, noFallthroughCasesInSwitch (+8 more)

### Community 81 - "ICurrentUser"
Cohesion: 0.22
Nodes (6): HttpCurrentUser, Id, ICurrentUser, Id, NoCurrentUser, Id

### Community 82 - "CreateDoneApiTests"
Cohesion: 0.08
Nodes (8): ApiFixture, Clock, Commands, SaveGate, CommandCounter, Count, CreateDoneApiTests, SaveGate

### Community 87 - "TaskMappings.ToResponse"
Cohesion: 0.14
Nodes (5): TaskMappings, HistoryModel, CompletedAt, CreatedAt, UpdatedAt

### Community 92 - "compilerOptions"
Cohesion: 0.14
Nodes (13): @tsconfig/svelte/tsconfig.json, compilerOptions, allowArbitraryExtensions, allowJs, checkJs, module, moduleDetection, noEmit (+5 more)

### Community 93 - "ImportNoteRequest"
Cohesion: 0.33
Nodes (4): ImportNoteRequest, Body, CreatedAt, Kind

### Community 94 - "WaitRequest"
Cohesion: 0.40
Nodes (3): WaitRequest, FollowUpDate, WaitingOn

### Community 97 - "CopyNode"
Cohesion: 0.18
Nodes (10): CopyNode, Index, Parent, Path, Place, Request, ShiftFailed, Source (+2 more)

### Community 99 - "vitest"
Cohesion: 0.40
Nodes (4): @sveltejs/vite-plugin-svelte, vitest, @sveltejs/vite-plugin-svelte@^7.3.1, vitest@^5.1.2

### Community 100 - "App.svelte"
Cohesion: 0.22
Nodes (8): api, accountsOn, checkSignedIn(), count, load(), signOutError, View, view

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

### Community 106 - "overrides"
Cohesion: 0.67
Nodes (3): typescript, overrides, openapi-typescript

### Community 109 - "NoteKind"
Cohesion: 0.40
Nodes (4): NoteKind, Decision, Feedback, Log

### Community 110 - "MilestoneRequest"
Cohesion: 0.12
Nodes (12): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate (+4 more)

### Community 111 - "ProblemKind"
Cohesion: 0.40
Nodes (5): ProblemKind, Conflict, NotFound, PreconditionFailed, Validation

### Community 113 - "SearchScope"
Cohesion: 0.50
Nodes (3): SearchScope, Title, TitleAndDescription

### Community 114 - "svelte"
Cohesion: 0.50
Nodes (3): svelte, svelte@^5.59.1, app

### Community 117 - "RecurrenceOptions"
Cohesion: 0.50
Nodes (3): RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs

## Knowledge Gaps
- **330 isolated node(s):** `Enabled`, `Count`, `Logs`, `CreatedAt`, `DueDate` (+325 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 610 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **42 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `TaskItem` connect `TaskItem Entity` to `ITaskRepository.cs`, `ActionResult`, `DateTime`, `ValidationErrors`, `Task Workflow & Groups`, `Milestone Mappings`, `TaskDbContext`, `ServiceResult`, `FakeMilestoneRepository`, `TaskDtoTests`, `TaskTracker.Api.Model`, `Task Service Recurrence Tests`, `Task Copy Request`, `Move Position DTOs`, `HashSet`, `TaskPatchRequest`, `LinksRuleTests`, `StatusMovesWorkflowTests`, `Progress & Assignee Rules`, `ReminderRuleTests`, `Status Types`, `Recurrence Limit Tests`, `ImportNode`, `UpdateTaskRequest`, `TaskInput`, `TaskWorkflow.ImportAsync`, `IReadOnlyCollection`, `TaskPersistenceTests`, `TaskMappings.ToResponse`, `TaskRepository.OrderNullsLast`, `BulkCompleteWorkflowTests`, `CopyNode`?**
  _High betweenness centrality (0.058) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Enabled`, `Count`, `Logs` to the rest of the system?**
  _330 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `ITaskRepository.cs` be split into smaller, more focused modules?**
  _Cohesion score 0.12648221343873517 - nodes in this community are weakly interconnected._
- **Why does `TaskWorkflow` connect `ValidationErrors` to `ActionResult`, `DateTime`, `Task Workflow & Groups`, `ServiceResult`, `TaskTracker.Api.Model`, `TaskItem Entity`, `Task Copy Request`, `Move Position DTOs`, `Fact`, `LinksRuleTests`, `StatusMovesWorkflowTests`, `TaskService`, `Progress & Assignee Rules`, `TimeProvider`, `ImportNode`, `TaskWorkflow.ImportAsync`, `IReadOnlyCollection`, `BulkCompleteWorkflowTests`, `CopyNode`, `TaskWorkflow.BuildCopy`?**
  _High betweenness centrality (0.041) - this node is a cross-community bridge._
- **Should `ActionResult` be split into smaller, more focused modules?**
  _Cohesion score 0.09426129426129426 - nodes in this community are weakly interconnected._
- **Why does `TaskInput` connect `TaskInput` to `DateTime`, `ValidationErrors`, `TaskPatchRequest`, `UpdateTaskRequest`, `LinksRuleTests`, `IReadOnlyCollection`, `DTO Namespace Imports`, `TaskDtoTests`, `IEnumerable`, `ReminderRuleTests`, `TaskMappings.ToResponse`?**
  _High betweenness centrality (0.035) - this node is a cross-community bridge._