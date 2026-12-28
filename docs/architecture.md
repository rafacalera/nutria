# Architecture

One Azure Container Apps container serves the API and the frontend. The database is PostgreSQL, on Neon.

```mermaid
flowchart LR
  web[Web app] -->|HTTPS| api
  web --> login[Google login]
  subgraph api[ASP.NET Core API]
    profile[Profile and targets] --> plan[Plan]
    plan --> ai[AI layer]
    swaps[Swaps] --> ai
    chat[Chat] --> ai
    daylog[Day log]
  end
  ai <-->|context / JSON| openai[OpenAI agents]
  api --> db[(PostgreSQL)]
  seed[Food seed] --> db
```

## Code structure

Ports and adapters, with domain aggregates. Everything is organized by feature, with one folder per action.

```
src/api/
├── Nutria.Api/            Program.cs, Apis/, Authentication/, Middlewares/
├── Nutria.Application/    aggregates, use cases, and ports
│   ├── Commons/           Entity, Command, CommandHandler, events, IRepository, ISender
│   └── Plans/
│       ├── Plan.cs
│       ├── Builders/  Events/  Exceptions/  Outputs/
│       ├── Generate/      GeneratePlanCommand and its handler
│       └── Ports/         IPlanRepository, IDayComposer
├── Nutria.Adapters/       port implementations and IoC.cs
│   ├── Commons/           Repository, Sender, event queue
│   └── Plans/             PlanRepository, DayComposer
└── Nutria.Tests/          Units/ and Integrations/

src/web/src/
├── api/                   types, endpoints, and queries of the API
├── components/            shared pieces of the screens
├── lib/                   pure functions: format, plate, colors
└── pages/                 one folder per screen
```

Features: `Users`, `Profiles`, `Foods`, `Plans`, `DayLogs`, and `Chats`.

```mermaid
flowchart LR
  api[Nutria.Api] --> app[Nutria.Application]
  api --> adapters[Nutria.Adapters]
  adapters --> app
```

**Writes:** the endpoint sends a command through `ISender`. The handler loads the aggregate, calls its methods, and saves it through a repository. The aggregate protects its own rules and raises events.

**Reads:** the endpoint queries the repository directly.

**Calculations:** targets, plan check, and totals are pure functions in `Nutria.Application`, called directly, without a port.

**Events:** published after saving, to an in-process queue. The container shuts down when idle, so an event can be lost.

**Handlers:** resolved from dependency injection by command type, without scanning assemblies at runtime.

**Errors:** Stack traces go to the logs only, never to the response.

| HTTP | When |
|---|---|
| 400 | Refused command or malformed request |
| 404 | The document, meal, or item does not exist |
| 409 | The plan or day changed in the meantime, or the profile changed after the proposal or while the AI was working |
| 422 | Broken domain rule |
| 503 | The AI is not available, or failed every attempt |

**Concurrency:** plans and day logs are saved with an optimistic version check. The web app sends changes to a day one at a time and reloads it on a 409.

**Time zone:** "today" follows the `TimeZone` setting, not the server clock.

**Login:** every endpoint requires a signed-in user. Google login accepts any account with a verified email, and keeps the session in a cookie for 30 days. The keys that protect the cookie are stored in the database, so sessions survive restarts. Development uses the same login.

## Modules

| Module | Responsibility |
|---|---|
| Profile and targets | Calorie, macro, and water targets; number of meals |
| Plan | The repeating template, from proposal to active plan |
| Swaps | Replace an item for one day or for the whole plan |
| Chat | History and actions on the plan |
| Day log | Opens each date from the plan, records what was eaten, and shows history |
| AI layer | Talks to the provider, validates the response, and blocks medical or off-topic requests |

## AI layer

- `Nutria.Application` defines one port per task, in domain terms: compose a day, suggest swaps, answer the chat.
- The adapters implement the ports with three agents saved at OpenAI, called by ID through the Agents API (beta). There is no .NET library for it, so `AgentSessions` calls it over HTTP.
- The saved agent holds the instructions, the model, and the reasoning effort. The code sends the data of the request and the JSON schema of the answer, so editing an agent cannot change the format the code reads.
- The agents are edited only in the OpenAI dashboard. A change applies to the next request, without a deploy, in every environment that uses the same agent. OpenAI keeps no earlier version, so copy the text before changing it.
- Each question gets its own session, without a sandbox, deleted as soon as it ends. If deleting fails, the session expires after 10 minutes without activity. The chat history is sent again from our database.
- Retries and validation stay in `Nutria.Application`, so they are tested without AI.
- Models chosen at first: `gpt-6.2-sol` for the plan; `gpt-6-luna` for swaps and chat. The dashboard has the current ones.
- Each plan and message stores the provider, the model, and the prompt: the agent ID and a short hash of its instructions, to tell apart the answers from before and after an edit.
- An invalid, refused, cut, or late answer counts as a failed attempt. A provider error stops at once with a 503.
- Time limits per attempt: 70 s for the plan, 30 s for swaps and chat.
- Medical and off-topic questions get a fixed text written in code, never the text of the model.
- The chat never changes the plan. It suggests a swap, checked in code, and the user accepts it with a button.

## Plan generation

Builds one day at a time. A daily plan runs once; a weekly plan, out of the MVP, would run seven times.

1. Calculate the targets from the profile.
2. Filter the food database by the restrictions.
3. The AI builds the day using only the filtered foods.
4. Code checks targets and restrictions, as in [rules.md](rules.md). On failure, retry up to 2 times.
5. On the third failure, show an error with a retry button. Any active plan stays valid.
6. The user reviews the proposal, swaps items, adjusts names and times, and confirms. A new proposal replaces the previous one.
7. Confirming closes the active plan. If today is already open, meals already logged stay and the others follow the new plan.

For swaps, the AI suggests and code recalculates the day.

## Day log

- Opening a date with no log copies the plan version that was valid on that date.
- The user marks meals and items, adds an off-plan meal, edits, or swaps. Code recalculates the day on every change.
- Off-plan meals accept any food from our database, even a restricted one, because they record what was really eaten.
- A change to the whole plan closes the current version and creates another, valid from today on.

## Food seed

`foods.json`, versioned in the repository. The API loads it on startup, and it can be repeated without duplicating data. To change a food, raise the version of the file. A food that is no longer used is retired, not deleted.

## Operations

- The container and the database shut down when idle, to fit the free tiers. The first request takes a few seconds.
- Neon's free tier only restores up to 6 hours back, so we need our own periodic backup.
- Set a spending cap on the AI API account.
