# Hackathon
 6 theme
 
# Magenta Airport

A web application for an airport, featuring flight information, my ticket, an airport guide, and an AI assistant.

### Tech Stack

- **Frontend:** React + Vite
- **Backend:** ASP.NET API + Flight Parser
- **Database:** PostgreSQL
- **Infrastructure:** Docker

Everything except the frontend runs in Docker, so you don't need to install .NET on your machine.

## Prerequisites

Make sure you have the following installed:

- [Git](https://git-scm.com/)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (must be running)
- [Node.js 20+](https://nodejs.org/)

## Getting Started

### 1. Clone the repository

```bash
git clone https://github.com/<user>/Hackathon.git
cd Hackathon
```

### 2. Start the database

Navigate to the `Server` directory and start PostgreSQL:

```bash
cd Server
docker compose up -d db-postgres
```

### 3. Apply database migrations (first-time setup only)

Run the following command from the `Server` directory. This step may take a few minutes. Wait until the process finishes and displays `Done`.

**Windows (Command Prompt / CMD):**

```cmd
docker run --rm -v "%cd%":/src -w /src --network hackathon_hackathon-network mcr.microsoft.com/dotnet/sdk:10.0 sh -c "dotnet restore Server/Server.csproj && dotnet tool install -g dotnet-ef --version 10.0.15 && /root/.dotnet/tools/dotnet-ef database update --project DALPostgresSQL --startup-project Server --connection 'Host=db-postgres;Port=5432;Database=postgres;Username=admin;Password=12345;'"
```

**macOS / Linux / Windows PowerShell:**

```bash
docker run --rm -v "${PWD}:/src" -w /src --network hackathon_hackathon-network mcr.microsoft.com/dotnet/sdk:10.0 sh -c "dotnet restore Server/Server.csproj && dotnet tool install -g dotnet-ef --version 10.0.15 && /root/.dotnet/tools/dotnet-ef database update --project DALPostgresSQL --startup-project Server --connection 'Host=db-postgres;Port=5432;Database=postgres;Username=admin;Password=12345;'"
```

### 4. Start the backend and flight parser

From the `Server` directory, run:

```bash
docker compose up -d --build
```

The API will be available at:

http://localhost:5261

**Note:** After starting the backend, wait approximately 1–2 minutes for the flight parser to fetch and load flight data.

### 5. Start the frontend

Open a new terminal and navigate to the frontend directory (the directory containing `package.json`):

```bash
cd ../<frontend-folder>
npm install
npm run dev
```

Open the application in your browser:

http://localhost:5173

🎉 You're all set!

## Subsequent Runs

After the initial setup, you can skip steps 1 and 3. Simply start the backend and frontend:

**Start the backend and database:**

```bash
cd Server
docker compose up -d
```

**Start the frontend** (in a separate terminal):

```bash
cd ../<frontend-folder>
npm run dev
```

## Stopping the Application

To stop the backend and database containers:

```bash
cd Server
docker compose down
```

Database data is preserved when using this command.

To completely remove the database and all stored data, run:

```bash
docker compose down -v
```

**Warning:** This permanently deletes the database volume. You will need to repeat Step 3 (database migrations) before starting the application again.

## Troubleshooting

| Problem | Solution |
|---|---|
| Website returns a 500 error or no data is displayed | Make sure you completed Step 3 and the migration process finished successfully with `Done`. |
| `No flights found` | Wait 1–2 minutes. The flight parser may still be fetching flight data. |
| `network hackathon_hackathon-network not found` | Make sure you completed Step 2 before running the migration command. |
| `docker: command not found` or connection errors | Make sure Docker Desktop is installed and running. |

### Viewing Backend Logs

To inspect the latest 50 lines of backend logs, run:

```bash
docker compose logs server --tail 50
```

---

**Magenta Airport** — Your airport experience, simplified.