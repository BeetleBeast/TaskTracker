# Languages: English, Dutch and French

Approved in conversation on 2026-12-16.

## Intent

A user can choose English, Nederlands or Français, and everything TaskTracker itself says is then in that
language. The reading behind it (not corrected): for the owner, and for invited people who would rather not
read English.

## Goals

- Three languages: English, Dutch (Nederlands), French (Français).
- A **Language** choice next to the theme setting in the web app, and on the sign-in and sign-up screens. The
  phone app has the same choice.
- Screens, buttons, menus, hints, status messages, confirmations, accessibility labels, error messages
  (the app's and the server's), reminders and dates all use the chosen language.
- A missing Dutch or French text fails `npm run check`, or the API tests, so a new feature can't ship half
  translated.

## Non-goals

- Translating what people type: task titles, descriptions, notes, group, milestone and tag names.
- Remembering the choice with the account. It is per device, like the theme.
- More languages, right-to-left layouts, or a separate choice for date format or first day of the week.
- Translating the README, the OpenAPI/Swagger page, server logs and the account commands typed on the server.
- Changing keyboard shortcuts. They keep the same keys in every language.
- Changing what the API accepts or stores: field names, status values, repeat rules, addresses.

## Behaviour

- **First use** follows the device's language: `nl*` gives Dutch, `fr*` gives French, anything else English.
- **The choice** is kept in the browser or on the phone as `tasktracker.language`. It survives signing out.
- **Changing it reloads the app.** Drafts in an open form are lost, as with any reload.
- **Dates and numbers** are written the way the chosen language writes them (`en-GB`, `nl-NL`, `fr-FR`),
  whatever the device's own setting is.
- **The page's `lang` attribute** matches the choice.

## Limits (not controllable by the app)

- The calendar that opens from a date field, the OK and Cancel buttons of a browser confirmation, and the
  browser's own "please fill in this field" bubble follow the browser or phone language.
- The phone icon's long-press "Add task" shortcut follows the phone's language. It gets Dutch and French
  texts, which arrive with the next APK install, not with a web update.

## Approaches

### Screen text

1. **Own small catalogue (picked).** One English file is the source; the Dutch and French files are typed
   against it, so a missing or extra entry is a type error. Texts that take a name or a count are functions.
   No new dependency, and French or Dutch grammar is ordinary code.
2. A translation library (for example Paraglide or svelte-i18n). Brings message formatting and tooling, but
   adds a dependency and a build step for three languages and a few hundred texts.

Changing language reloads the app instead of updating it in place. Many texts are built once, when the app
starts, and reloading keeps them that way.

### Server messages

1. **The server answers in the language the app asks for (picked).** The app sends `Accept-Language` with each
   request. Without it, or with another language, the answer is English, so scripts and the add-task skill see
   no change.
2. The server sends error codes and the app words them. Cleaner in the long run, but it changes the API
   contract in about a hundred places.
3. The app translates the English sentences it receives. Breaks as soon as a sentence changes.

## Constraints

- **Problem titles stay English.** The web app recognises "Milestone has open tasks" by its title
  (`state/finish-gate.svelte.ts`). Only what is shown is translated: `detail` and the field messages.
- **Only the UI culture changes on the server.** Parsing and formatting of dates and numbers must not depend
  on the request's language.
- **The phone and sign-in requests** that don't use the API client must send the chosen language too.
- **Tests run in English** whatever the language of the machine running them.
- **One web codebase** serves the browser and the phone app, so screen text is translated once. The phone
  gets it when the Docker image is rebuilt.
- **No database change.**

## Parts that build sentences

These put words together in code and need real per-language wording, not word-for-word swaps:

- repeat rules (`lib/repeat.ts`): "Every 2 weeks on Monday and Friday, 5 times";
- reminder texts (`lib/alerts.ts`): "Due tomorrow 16:00", "3 reminders";
- undo and bulk-change summaries (`state/group-changes.svelte.ts`, `state/status-changes.svelte.ts`);
- plural counts, and lists joined with "and";
- the server's messages that name tasks, groups or milestones.

## Left to the builder

- File layout and naming of the catalogue, as long as English is the source and the others are typed against it.
- How the server stores its texts (.NET resources or a typed catalogue), with a test that every message exists
  in all three languages.
- The Dutch and French wording. Informal "je" in Dutch and "vous" in French, the same term for the same thing
  everywhere. The owner reviews the Dutch; the French is unreviewed until a French reader has seen it.
- Server messages that only a hand-written API request can cause (the framework's own validation texts) may
  stay English. Any message the app can cause is translated.

## Done when

- With each language chosen, every screen of the web and phone app shows no English of the app's own.
- A server refusal the app can cause is shown in the chosen language.
- `npm run check`, `npm test`, both web builds and `dotnet test` pass.
