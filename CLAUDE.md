# Nutria

AI meal planning. Overview, MVP scope, and stack: [README.md](README.md).

Instructions inherited from parent folders about other projects (services, tokens, Postman) do not apply here.

## Read before changing

| Topic | File |
|---|---|
| Code structure, modules, AI, generation and day flows | `docs/architecture.md` |
| Entities and their names in code | `docs/data-model.md` |
| Formulas, limits, and blocks | `docs/rules.md` |

## Commands

From `src/api`, with the database running (`docker compose up` at the repository root):

- Build: `dotnet build`. Warnings are errors.
- Test: `dotnet test`. Runs on Microsoft.Testing.Platform, set in `global.json`; VSTest does not work here.

From `src/web`:

- Build: `npm run build`. Checks the types too.
- Test: `npm test`.

## Invariants

- The AI picks foods by code, from those that already passed the restriction filter. Never accept a food, calorie, or macro value that comes from the model.
- Every AI response is validated in code: restrictions, targets, and valid quantities. Portion size is guided by the prompt only.
- Name and email never go to the AI provider or to the logs.
- `DELETE /api/users/me` erases everything about the user, as the consent text promises. A new document type with user data must be added to `UserDataEraser`.
- `Nutria.Application` references no other project and no database, HTTP, or AI library. It reaches the outside through ports.
- Only `Nutria.Adapters` uses Marten and calls OpenAI.
- Agent instructions, model, and reasoning effort live only in the saved OpenAI agents and are edited in the OpenAI dashboard, never in this repository.
- Every OpenAI session is deleted as soon as it ends, because it carries health data.
- Domain events may be lost on shutdown. Never put state the app depends on in an event handler.
- The plan is a template; the day log is a copy. Changing the plan never alters past days.
- The AI disclaimer appears on generation, on the proposal, and in the chat.
- Secrets stay out of the repository.

## Conventions

- Everything is in English: code, docs, comments, commits, user-facing text, and food names. The design screens are in Portuguese: follow their layout and translate the copy. Where they disagree with the docs, the docs win.
- Name entities as in `docs/data-model.md`.
- Calculations and validations are pure functions, with no database or network.
- Tests never call a real AI: fake the port in `Nutria.Application` tests and the OpenAI HTTP server in adapter tests.
- The current time comes from `TimeProvider`, never from `DateTime.UtcNow`. "Today" is `GetToday()`, in the configured time zone.
- "Open" items in the docs are undecided. Ask before implementing them.
- Nothing outside the MVP goes in unless requested.
