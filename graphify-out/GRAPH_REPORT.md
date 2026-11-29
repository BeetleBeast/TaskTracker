# Graph Report - TaskTracker  (2026-11-29)

## Corpus Check
- 162 files · ~145,140 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 3 file(s) not represented in the graph (top: (none) 1, .http 1, .config 1)

## Summary
- 2862 nodes · 12003 edges · 85 communities (52 shown, 33 thin omitted)
- Extraction: 91% EXTRACTED · 9% INFERRED · 0% AMBIGUOUS · INFERRED: 1056 edges (avg confidence: 0.83)
- Token cost: 109,739 input · 0 output

## Community Hubs (Navigation)
- Open Work Batching
- Controller Endpoints
- Group Tree & Membership
- Import Processing
- Milestone API Tests
- Task Workflow & Groups
- Milestone Mappings
- Task Copy Tests
- Notes API
- DbContext & Persistence
- Dependency Tests
- Rank & Ordering Tests
- Tasks API Tests
- Waiting/Review & Tags Tests
- Group/Milestone Name Lookup
- Bulk Complete API Tests
- Task Patch Tests
- Import Request DTOs
- Milestone Workflow & Repository
- DTO Namespace Imports
- Milestone Entity
- OpenAPI & Operability Tests
- README Concepts
- Create Task Mapping
- Import API Tests
- Group Request DTO
- Task Patch Mappings
- Project Namespaces
- Task Service Recurrence Tests
- Group Mappings & Errors
- Auth-Off Tests
- TaskItem Entity
- Task Copy Request
- Move Position DTOs
- Query & History Helpers
- Group Response & Concurrency Tests
- Task List Query
- Create Done Tests
- Request Validation
- Task Mappings
- Status Move Workflow Tests
- Test Infrastructure Imports
- Recurrence Service
- Link DTOs
- Auth-On Tests
- Progress & Assignee Rules
- EF Core & Hosting Imports
- Hardening & Formatter Imports
- DB Command Interceptors
- Notes Controller & Repository
- Auth Env & Allowed Hosts Tests
- Authentication Handlers
- Test Host & Clock
- Reminders
- Task Input
- Infrastructure Imports
- Status Types
- Zoned Time Provider
- Reminders API Tests
- Import Input Formatter
- Authorization & OpenAPI
- Operability Tests
- Recurrence Limit Tests
- NuGet Packages
- Links API Tests
- SQL Error Logging
- Rate Limiting & Health
- Launch Settings
- Bulk & Completion Responses
- Import Node
- Config List
- Recurrence Rule Regex
- Reminder Rule Tests
- Service Result Controllers
- Hardening Logging
- Error Handling
- Batch Order Sorting
- Completion Mappings
- ETags
- Tag Counts
- Copilot Instructions
- License

## God Nodes (most connected - your core abstractions)
1. `TaskItem` - 181 edges
2. `TaskResponse` - 154 edges
3. `TasksApiTests` - 140 edges
4. `TaskWorkflow` - 101 edges
5. `TaskTracker.Api.Model` - 95 edges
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
- **Organisation-only changes allowed on Done tasks** — readme_done_task_lock, readme_groups, readme_links, readme_milestones, readme_assignee, readme_dependencies, readme_order_rank, readme_creating_done_task [EXTRACTED 0.95]
- **All-or-nothing multi-task operations** — readme_bulk_complete, readme_import, readme_templates_copy [EXTRACTED 0.95]
- **Optimistic concurrency control** — readme_concurrent_changes, readme_if_match, readme_race_handling, readme_concurrency_tests [EXTRACTED 0.85]

## Communities (85 total, 33 thin omitted)

### Community 0 - "Open Work Batching"
Cohesion: 0.04
Nodes (16): ITaskRepository, TaskRank, BatchOpenWork, Completed, StoredOpenWork, FakeTaskRepository, All, BeforeSiblingsForUpdate (+8 more)

### Community 1 - "Controller Endpoints"
Cohesion: 0.12
Nodes (8): ApiControllerBase, GroupsController, MilestonesController, TasksController, Now, CompletionRequest, Note, TaskResponse

### Community 2 - "Group Tree & Membership"
Cohesion: 0.06
Nodes (13): GroupLink, GroupTree, GroupRepository, GroupMilestones, GroupParentLink, GroupWithCount, Milestones, IGroupRepository (+5 more)

### Community 3 - "Import Processing"
Cohesion: 0.07
Nodes (16): ServiceProblem, Detail, Errors, Kind, Title, ServiceResult, Problem, Succeeded (+8 more)

### Community 5 - "Task Workflow & Groups"
Cohesion: 0.09
Nodes (4): SetTaskGroupsRequest, GroupIds, BulkCompleteWorkflowTests, TaskWorkflowTests

### Community 6 - "Milestone Mappings"
Cohesion: 0.08
Nodes (15): MilestoneMappings, MilestoneRequest, Description, GroupId, Kind, Name, Status, TargetDate (+7 more)

### Community 8 - "Notes API"
Cohesion: 0.06
Nodes (20): Notes, NoteRequest, Body, Kind, NoteListResponse, NoteMappings, NoteResponse, NoteKind (+12 more)

### Community 9 - "DbContext & Persistence"
Cohesion: 0.08
Nodes (20): TaskDbContext, Completions, Dependencies, TaskGroups, Tasks, TaskCompletion, CompletedAt, DueDate (+12 more)

### Community 14 - "Group/Milestone Name Lookup"
Cohesion: 0.10
Nodes (7): GroupName, MilestoneName, ImportNames, NewGroups, NewMilestones, NameMatch, ImportNamesTests

### Community 17 - "Import Request DTOs"
Cohesion: 0.06
Nodes (38): ImportNoteRequest, Body, CreatedAt, Kind, ImportRequest, CreateMissing, Tasks, ImportTaskRequest (+30 more)

### Community 18 - "Milestone Workflow & Repository"
Cohesion: 0.14
Nodes (7): SetTaskMilestoneRequest, MilestoneId, ServiceResult, Problem, Succeeded, Value, TaskMilestoneWorkflowTests

### Community 19 - "DTO Namespace Imports"
Cohesion: 0.08
Nodes (3): TaskTracker.Api.Dtos, ReachMilestoneRequest, MoveOpenTasksTo

### Community 20 - "Milestone Entity"
Cohesion: 0.08
Nodes (19): Milestones, Milestone, Description, GroupId, Id, Kind, Name, ReachedAt (+11 more)

### Community 22 - "README Concepts"
Cohesion: 0.09
Nodes (47): TaskTracker README, API key authentication (X-Api-Key), Assignee, Bulk operations (bulk complete), Completion log, ConcurrencyApiTests and SaveGate interceptor, Concurrent changes (versions, ETags), CORS and AllowedHosts (+39 more)

### Community 23 - "Create Task Mapping"
Cohesion: 0.11
Nodes (5): CreateTaskRequest, CompletedAt, CreatedAt, Status, TaskDtoTests

### Community 25 - "Group Request DTO"
Cohesion: 0.12
Nodes (10): GroupRequest, Archived, Color, Description, Links, Name, ParentId, GroupTaskCount (+2 more)

### Community 26 - "Task Patch Mappings"
Cohesion: 0.07
Nodes (25): TaskPatchMappings, TaskPatchRequest, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds (+17 more)

### Community 28 - "Project Namespaces"
Cohesion: 0.12
Nodes (6): TaskTracker.Tests.Fakes, TaskTracker.Api.Http, TaskTracker.Api.Model, TaskTracker.Api.Service, TaskTracker.Api.Repositories, BatchOrder

### Community 30 - "Group Mappings & Errors"
Cohesion: 0.08
Nodes (12): Groups, GroupMappings, Group, Archived, Color, Description, Id, Links (+4 more)

### Community 31 - "Auth-Off Tests"
Cohesion: 0.06
Nodes (14): AuthOffTests, Factory, CorsDefaultTests, Factory, FixedWindowRateLimitTests, Factory, RateLimitBeforeAuthTests, Factory (+6 more)

### Community 32 - "TaskItem Entity"
Cohesion: 0.06
Nodes (28): TaskItem, Assignee, CompletionCount, Dependencies, Description, DueDate, FollowUpDate, History (+20 more)

### Community 33 - "Task Copy Request"
Cohesion: 0.10
Nodes (18): CopyTaskRequest, AnchorDate, GroupIds, IncludeSubtasks, MilestoneId, ParentId, Title, CopyNode (+10 more)

### Community 34 - "Move Position DTOs"
Cohesion: 0.09
Nodes (14): MovePosition, First, Last, MoveTaskRequest, After, Before, Position, Ranks (+6 more)

### Community 35 - "Query & History Helpers"
Cohesion: 0.08
Nodes (6): HistoryRequest, CompletedAt, CreatedAt, GroupMembership, TaskTree, TaskRepository

### Community 37 - "Task List Query"
Cohesion: 0.08
Nodes (18): SearchScope, Title, TitleAndDescription, SortOrder, Asc, Desc, TaskSort, CreatedAt (+10 more)

### Community 40 - "Request Validation"
Cohesion: 0.13
Nodes (7): BulkCompleteRequest, Ids, Note, LinkMappings, NoPathSeparatorAttribute, SetTaskBlockedByRequest, BlockedBy

### Community 41 - "Task Mappings"
Cohesion: 0.09
Nodes (10): TaskMappings, UpdateTaskRequest, Status, WaitRequest, FollowUpDate, WaitingOn, HistoryModel, CompletedAt (+2 more)

### Community 44 - "Recurrence Service"
Cohesion: 0.15
Nodes (3): LastOccurrenceException, TaskService, Step

### Community 45 - "Link DTOs"
Cohesion: 0.18
Nodes (8): LinkDto, Label, ThumbnailUrl, Url, SetTaskLinksRequest, Links, Link, LinksRuleTests

### Community 46 - "Auth-On Tests"
Cohesion: 0.13
Nodes (3): AuthOnTests, CorsAllowListTests, ETagTests

### Community 47 - "Progress & Assignee Rules"
Cohesion: 0.17
Nodes (3): SetTaskAssigneeRequest, Assignee, ProgressAndAssigneeRuleTests

### Community 48 - "EF Core & Hosting Imports"
Cohesion: 0.12
Nodes (3): TaskTracker.Api.Data, GroupTaskCounts, SaveGuard

### Community 49 - "Hardening & Formatter Imports"
Cohesion: 0.15
Nodes (3): TaskTracker.Api.Hardening, TaskTracker.Api.Controllers, TaskTracker.Api.Formatters

### Community 50 - "DB Command Interceptors"
Cohesion: 0.11
Nodes (8): Program, ApiFixture, Clock, Commands, SaveGate, CommandCounter, Count, SaveGate

### Community 51 - "Notes Controller & Repository"
Cohesion: 0.13
Nodes (8): NotesController, INoteRepository, NotePage, NoteRepository, FakeNoteRepository, All, Saves, TaskIds

### Community 52 - "Auth Env & Allowed Hosts Tests"
Cohesion: 0.20
Nodes (7): AuthEnvironmentVariableStyleTests, Factory, AllowedHostsTests, Factory, HardenedApiFactory, Logs, TimeZoneConfigurationTests

### Community 53 - "Authentication Handlers"
Cohesion: 0.11
Nodes (5): ApiKeyAuthenticationHandler, ApiKeyExtensions, ApiKeyStore, Count, Enabled

### Community 54 - "Test Host & Clock"
Cohesion: 0.11
Nodes (8): TestClock, LocalTimeZone, Now, FixedClock, LocalTimeZone, ListLoggerProvider, FixedClock, LocalTimeZone

### Community 55 - "Reminders"
Cohesion: 0.16
Nodes (8): ReminderDto, MinutesBefore, Of, ReminderMappings, Reminder, ReminderAnchor, Due, Scheduled

### Community 56 - "Task Input"
Cohesion: 0.09
Nodes (22): TaskInput, Assignee, BlockedBy, Description, DueDate, FollowUpDate, GroupIds, LinkedTaskId (+14 more)

### Community 58 - "Status Types"
Cohesion: 0.14
Nodes (10): StatusType, Backlog, Cancelled, Done, InProgress, InReview, ToDo, Waiting (+2 more)

### Community 59 - "Zoned Time Provider"
Cohesion: 0.16
Nodes (8): ZonedTimeProvider, LocalTimeZone, TimestampFrequency, RecurrenceOptions, MaxOccurrencesScanned, ScanTimeBudgetMs, ZonedTimeProviderTests, UtcClock

### Community 61 - "Import Input Formatter"
Cohesion: 0.18
Nodes (4): ImportInputFormatter, Setup, MergePatchInputFormatter, Setup

### Community 62 - "Authorization & OpenAPI"
Cohesion: 0.14
Nodes (3): ApiKeyAuthorizationHandler, ApiKeyDefaults, ApiKeyRequirement

### Community 64 - "Recurrence Limit Tests"
Cohesion: 0.26
Nodes (3): RecurrenceLimitTests, FixedClock, LocalTimeZone

### Community 65 - "NuGet Packages"
Cohesion: 0.12
Nodes (16): coverlet.collector (6.0.2), Ical.Net (5.2.4), Microsoft.AspNetCore.Mvc.Testing (9.0.23), Microsoft.AspNetCore.OpenApi (9.0.22), Microsoft.EntityFrameworkCore.SqlServer (9.0.23), Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore (9.0.23), Microsoft.NET.Test.Sdk (17.12.0), Swashbuckle.AspNetCore.SwaggerUI (9.0.6) (+8 more)

### Community 68 - "Rate Limiting & Health"
Cohesion: 0.12
Nodes (8): RateLimitOptions, Enabled, Mode, PermitLimit, QueueLimit, SegmentsPerWindow, WindowSeconds, HealthExtensions

### Community 69 - "Launch Settings"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 70 - "Bulk & Completion Responses"
Cohesion: 0.17
Nodes (5): BulkTasksResponse, CompletionListResponse, ImportResponse, TaskDependencyView, Blocked

### Community 71 - "Import Node"
Cohesion: 0.13
Nodes (14): ImportNode, Blockers, Children, GroupIds, Index, Key, MilestoneId, Parent (+6 more)

### Community 72 - "Config List"
Cohesion: 0.19
Nodes (3): ConfigList, HardeningExtensions, TimeZoneHardening

### Community 75 - "Service Result Controllers"
Cohesion: 0.27
Nodes (3): ServiceResultExtensions, TagsController, BoomController

## Knowledge Gaps
- **320 isolated node(s):** `Now`, `Ids`, `Note`, `Note`, `Title` (+315 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 507 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **33 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `TaskItem` connect `TaskItem Entity` to `Open Work Batching`, `Controller Endpoints`, `Group Tree & Membership`, `Import Processing`, `Task Workflow & Groups`, `Milestone Mappings`, `DbContext & Persistence`, `Import Request DTOs`, `Milestone Workflow & Repository`, `DTO Namespace Imports`, `Milestone Entity`, `Create Task Mapping`, `Task Patch Mappings`, `Task Service Recurrence Tests`, `Group Mappings & Errors`, `Task Copy Request`, `Move Position DTOs`, `Query & History Helpers`, `Task List Query`, `Task Mappings`, `Status Move Workflow Tests`, `Recurrence Service`, `Link DTOs`, `Progress & Assignee Rules`, `Reminders`, `Status Types`, `Recurrence Limit Tests`, `Bulk & Completion Responses`, `Import Node`?**
  _High betweenness centrality (0.050) - this node is a cross-community bridge._
- **Are the 33 inferred relationships involving `TaskItem` (e.g. with `LinksRuleTests.Patch_replaces_clears_or_keeps_links()` and `LinksRuleTests.Update_with_no_links_clears_them_and_the_response_returns_them()`) actually correct?**
  _`TaskItem` has 33 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Now`, `Ids`, `Note` to the rest of the system?**
  _320 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Open Work Batching` be split into smaller, more focused modules?**
  _Cohesion score 0.04491161012900143 - nodes in this community are weakly interconnected._
- **Why does `TaskWorkflow` connect `Import Processing` to `Open Work Batching`, `Controller Endpoints`, `Task Copy Request`, `TaskItem Entity`, `Move Position DTOs`, `Task Workflow & Groups`, `Import Node`, `Status Move Workflow Tests`, `Recurrence Service`, `Link DTOs`, `Group/Milestone Name Lookup`, `Progress & Assignee Rules`, `Import Request DTOs`, `Milestone Workflow & Repository`, `Milestone Entity`, `Test Host & Clock`, `Project Namespaces`?**
  _High betweenness centrality (0.034) - this node is a cross-community bridge._
- **Should `Controller Endpoints` be split into smaller, more focused modules?**
  _Cohesion score 0.12171372930866602 - nodes in this community are weakly interconnected._
- **Why does `ImportTaskRequest` connect `Import Request DTOs` to `Open Work Batching`, `Import Processing`, `Import Node`, `Link DTOs`, `DTO Namespace Imports`, `Milestone Entity`, `Reminders`, `Create Task Mapping`, `Status Types`?**
  _High betweenness centrality (0.029) - this node is a cross-community bridge._