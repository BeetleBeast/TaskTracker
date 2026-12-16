# Phone UX: people on a new group, and adding groups and milestones

Approved 2026-12-16.

## Intent

Two things are hard on the phone: a team member can only be added by editing a group after it
exists, and adding a group or milestone means pressing a small button at the top right.

A third complaint, the tab bar showing on the sign-in page, is already fixed (`TabBar.svelte`,
`phone.css`, `TabBar.test.ts`).

## Goals

- The Add group form has a People box, so a group is created with its members in one go.
- A round + at the bottom right on all three phone screens (Week, Progress, All).
- What it opens has a Task / Group / Milestone switch at the top. It starts on Task, so adding a
  task stays one tap.

## Non-goals

- Adding groups or milestones offline. Only tasks are kept in the outbox.
- Changing who may share, or what a member or co-owner can do.
- Changing the desktop web app's top bar.

## Approaches

**People on a new group**
- *People box in the Add group form* (picked): one step. Needs a server change, because name
  suggestions only work for a group that already exists.
- *Open the new group's edit window after "Add group"*: no server change, but adding people stays a
  second step.

**Reaching group and milestone**
- *A switch at the top of what + opens* (picked): a task stays one tap.
- *+ opens a three-item menu*: simpler, but every new task costs an extra tap.
- *A bigger ▾ button in the top bar*: cheapest, still at the top of the screen.

## Design

### People box

```
[ Group name          ]
  colour · inside: Top level
  PEOPLE
  [ username   ] [Member ▾] [Add]
  anna · Member            Remove
             [ Add group ]
```

- "Add" in the box only puts the person on the list. Nothing is sent until "Add group".
- The role choice is Member or Co-owner, as in Edit group.
- With no username of your own yet, the box asks you to choose one first, as Edit group does.
- The box is not shown when the group is put inside a shared project: it gets that project's
  people.
- The box is not shown when accounts are off.
- If the group is created but a person can't be added (no such username, say), the group stays,
  its edit window opens with People, and it says who was not added and why. "Add group" is never
  repeated for the same group.

### Switch

- Shown at the top of the add form when it is opened by the phone's +.
- On Week and Progress the Task side is today's quick add sheet, unchanged, offline included.
- On All the Task side is the web app's New task form.
- Group and Milestone are the web app's Add group and Add milestone forms.
- While editing a task that has not been sent yet there is no switch.
- Offline, Group and Milestone say they need a connection.
- The phone's Back button closes what + opened, as it does the add sheet now.
