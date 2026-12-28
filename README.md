# Nutria

Web app that builds a meal plan with AI, lets you swap foods, and logs what you ate each day.

The AI only picks foods from our own database. Calories, macros, water, and restrictions are always calculated and checked in code.

> Plans are created with AI. They do not replace advice from a nutritionist or doctor.

## Status

The MVP below is implemented and runs locally. Not done yet: a run against the real OpenAI API and the real Google login, and the deployment with its database backup.

## MVP

Personal use, single user.

- Profile, targets, and safety blocks
- Daily plan, with swaps before confirming
- Day log: meals, water, off-plan meals, and history
- Swaps after confirming, for that day only or for the whole plan
- Chat about the plan
- Google login

Out of the MVP: weekly plan, pausing the plan, prepared fallback days, email login, notifications, and payments.

## Stack

| Part | Choice |
|---|---|
| Web | React 19, TypeScript, Vite, Tailwind, TanStack |
| API | ASP.NET Core (.NET 10) |
| Database | PostgreSQL (Neon), through Marten |
| AI | OpenAI agents, through the Agents API (beta) |
| Hosting | Azure Container Apps, one container for API and web |

## Structure

```
docs/       architecture, data model, and rules
src/api/    ASP.NET Core backend: Api, Application, Adapters, and Tests
src/web/    React frontend
```

## Development

Requires the .NET 10 SDK, Node.js 24, and Docker.

Start PostgreSQL from the repository root and leave it running. The integration tests need it too:

```
docker compose up
```

If Docker runs inside WSL, keep that terminal open: WSL shuts down when idle and takes the database with it.

The AI needs an OpenAI API key that can read and write agents and write responses. Without it everything works except generating plans, suggesting swaps, and the chat. Set it in the `OPENAI_API_KEY` environment variable.

The three agents (plan, swap, and chat) are saved in the [OpenAI dashboard](https://platform.openai.com), without tools. Their instructions, model, and reasoning effort are edited only there. Their IDs work only with a key of the same OpenAI project.

Local settings go in `src/api/Nutria.Api/appsettings.Local.json`, which git and Docker ignore. Copy `appsettings.json` and fill in the connection string (user, password, and port are in `compose.yaml`), the agent IDs, and the Google client.

API, from `src/api`:

```
dotnet test
dotnet run --project Nutria.Api
```

Web, from `src/web`, with the API running:

```
npm ci
npm test
npm run dev
```

Open the address that Vite prints. It forwards `/api` to the API at `http://localhost:5080`, which uses the `nutria` database. The tests use `nutria_tests`. The Google client needs `http://localhost:5173/api/auth/google` as an authorized redirect address.

## Deployment

| Branch | Environment | Resource group and container app |
|---|---|---|
| `dev` | Development | `nutria-dev` |
| `main` | Production | `nutria-prod` |

Pull requests run the tests and report the code coverage in the summary of the run (`ci.yml`). A push to `dev` or `main` runs them again and, if they pass, builds the image, stores it in the GitHub container registry (`ghcr.io`), and deploys it (`cd.yml`). GitHub signs in to Azure without a password, through a federated credential for each branch. Each branch stops after the image until the variables of its environment exist in the repository:

| Variable | Value |
|---|---|
| `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` | Azure account |
| `AZURE_CLIENT_ID_DEV`, `AZURE_CLIENT_ID_PROD` | Identity that deploys to each environment |

`docker build -t nutria .` builds one image with the API and the web app, listening on port 8080 behind an HTTPS proxy. Each container app downloads the image with a GitHub personal access token (classic) that has only the `read:packages` scope. Renew it before it expires, or the app cannot download the image.

Each container app needs these environment variables:

| Variable | Value |
|---|---|
| `ConnectionStrings__Nutria` | PostgreSQL connection string |
| `OPENAI_API_KEY` | OpenAI API key |
| `Ai__Plan__AgentId`, `Ai__Swap__AgentId`, `Ai__Chat__AgentId` | Agent IDs from the OpenAI dashboard |
| `Login__GoogleClientId`, `Login__GoogleClientSecret` | OAuth client from Google Cloud, with `https://<host>/api/auth/google` as an authorized redirect address |
| `ASPNETCORE_ENVIRONMENT` | `Development` in `nutria-dev`. Default: `Production` |
| `TimeZone` | Optional. Decides when a new day starts. Default: `America/Sao_Paulo` |

A plan generation can take almost 4 minutes in the worst case, so the proxy must wait at least that long.

## Documentation

- [Architecture](docs/architecture.md)
- [Data model](docs/data-model.md)
- [Calculation and safety rules](docs/rules.md)
- [Screens and diagrams](https://claude.ai/artifact/JNJv9EtQwff8bfgwT9gVHh) (private link, in Portuguese)

## Food data source

Calories and macros come from TACO (Brazilian Food Composition Table), 4th edition, with food names translated to English. Household measures and allergens are our own curation.
