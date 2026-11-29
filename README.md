# Hackathon
 6 theme
 
# Magenta Airport

A web application for an airport, featuring flight information, my ticket, an airport guide, and an AI assistant.

# Hackathon: GateGuide. Setup Guide

The project has two parts:

| Part | Folder | Stack | Port |
|---|---|---|---|
| Server (API + data parser + DB) | `Server/` | .NET 10, PostgreSQL 15, Docker | API `5261`, DB `5433` |
| Client (web UI) | folder with `package.json` and `vite.config.ts` | React 19, Vite, Bun | `5173` |

## Prerequisites

- **Docker Desktop**: runs the server, parser and database.
- **Bun** (https://bun.sh) or **Node.js 20+**: for the client.
- The .NET SDK is **not required**. Migrations run through Docker.

## 1. Clone the repository

```bash
git clone <repository-URL>
cd Hackathon
```

## 2. The `perun.env` file (AI key)

`perun.env` is not stored in git because it contains a secret key. Create it manually in the `Server/` folder, next to `compose.yaml`:

```env
PERUN_BASE_URL=https://api.telit-hackathon2026.com/v1
PERUN_API_KEY=<your_key>
GATEGUIDE_OPENAI_MODEL=deepseek-v4.1-flash
```

The key is issued by the hackathon organizers. Add `perun.env` to `.gitignore` and never publish the key.

## 3. Start the server

Run all commands from the `Server/` folder (where `compose.yaml` is):

```bash
cd Server
docker compose --env-file perun.env up -d --build
```

Three containers will start:

- `db-postgres`: the database (`localhost:5433`, user `admin`, password `12345`);
- `server`: the API at `http://localhost:5261`;
- `parsdata`: the parser for flights, weather and transit, which writes data to the DB.

### Database migrations (one time)

The server does not create tables on its own, so apply the migrations. The command must be on **one line**, run from `Server/`.

**Windows (cmd):**

```bat
docker run --rm --network hackathon_hackathon-network -v "%cd%":/src -w /src -e FlightAssistant__BaseUrl=http://x -e FlightAssistant__ApiKey=x mcr.microsoft.com/dotnet/sdk:10.0 sh -c "dotnet tool install --global dotnet-ef --version 10.* && /root/.dotnet/tools/dotnet-ef database update --project DALPostgresSQL --startup-project Server --connection 'Host=db-postgres;Port=5432;Database=postgres;Username=admin;Password=12345;'"
```

**Linux / macOS / PowerShell:** the same command, but use `"$(pwd)"` instead of `%cd%` (PowerShell: `"${PWD}"`).

Success: the output ends with `Done.`. The message "No migrations were applied. The database is already up to date." is also fine.

Then restart the parser so it starts filling the DB:

```bash
docker compose --env-file perun.env restart parsdata
```

### Verify

Open Swagger: http://localhost:5261/swagger

## 4. Start the client

Open a new terminal window and go to the client folder (where `package.json` is):

```bash
cp env.example .env        # Windows cmd: copy env.example .env
bun install
bun dev
```

Without Bun:

```bash
npm install
npm run dev
```

The client opens at http://localhost:5173. Requests to `/api` are proxied to the server (`VITE_PROXY_TARGET=http://localhost:5261` in `.env`).

> If you are creating the client from scratch: `bun init --react`, then `bun dev`.

## Useful commands

```bash
docker compose --env-file perun.env ps               # container status
docker compose --env-file perun.env logs -f server   # API logs
docker compose --env-file perun.env logs -f parsdata # parser logs
docker compose --env-file perun.env down             # stop
docker compose --env-file perun.env down -v          # stop and delete the DB
```

After changing server code, rebuild the images:

```bash
docker compose --env-file perun.env up -d --build
```

## Troubleshooting

| Error | Fix |
|---|---|
| `couldn't find env file ...perun.env` | You are not in the `Server/` folder, or `perun.env` was not created. |
| `mapping key "ports" already defined` | Duplicate `ports:` in `compose.yaml`; keep a single block. |
| `'dotnet' is not recognized` | The .NET SDK is not needed; use the Docker command from the migrations step. |
| `\` breaks the command in cmd | In Windows cmd, write the command on one line (`^` for line breaks). |
| `The file '/src/DALPostgresSQL' could not be found` | Run from the outer `Server/` folder, not `Server/Server/`. |
| `network hackathon_hackathon-network not found` | Check the name with `docker network ls` (it ends with `hackathon-network`). |
| Port `5261`, `5433` or `5173` already in use | Close the program using it, or change the port in `compose.yaml` / `vite.config.ts`. |
| Google login does not work | Set `GoogleAuth__ClientId` and `GoogleAuth__ClientSecret` in the `server` service `environment`. Without them the server runs without Google. |
