# AI-Powered Document Q&A Chatbot

RAG (Retrieval-Augmented Generation) application that lets users upload documents and ask questions answered by GPT-4.

## Architecture

```
┌─────────────────┐    ┌──────────────────────────┐    ┌──────────────┐
│  Angular 17     │───▶│  ASP.NET Core 8 Web API  │───▶│  SQL Server  │
│  Bootstrap 5    │    │  JWT Auth · Swagger       │    │  (EF Core)   │
│  Port 4200      │    │  Port 5000                │    │  Port 1433   │
└─────────────────┘    └──────────────────────────┘    └──────────────┘
                                  │
                                  ▼
                         ┌─────────────────┐
                         │   OpenAI API    │
                         │  GPT-4o · Ada   │
                         └─────────────────┘
```

## Features

- **JWT Authentication** — per-user document library and chat history
- **Document Upload** — PDF and text files up to 50 MB; drag-and-drop support
- **Text Extraction** — PdfPig for PDFs, UTF-8 for plain text
- **Chunking & Embedding** — sliding-window chunking, `text-embedding-3-small` embeddings
- **Vector Search** — cosine similarity computed in-memory (stored as JSON in SQL Server)
- **RAG Chat** — top-5 relevant chunks injected as context for GPT-4o
- **Conversation History** — full history stored; last 8 exchanges sent to GPT
- **Sources Panel** — shows which document chunks were used, with similarity scores
- **Swagger UI** — available at `/swagger` with JWT bearer auth

## Quick Start (Docker)

**Prerequisites:** Docker Desktop, an OpenAI API key.

```bash
# 1. Clone the repo
git clone <repo-url>
cd AI-Powered-Document-Q-A-Chatbot

# 2. Set your OpenAI key
cp .env.example .env
# Edit .env and set OPENAI_API_KEY=sk-...

# 3. Start all services
docker compose up --build

# 4. Open the app
# Frontend: http://localhost:4200
# API + Swagger: http://localhost:5000/swagger
```

## Local Development

### Backend

```bash
cd backend/DocumentQA.API

# Set your OpenAI key and connection string
# Edit appsettings.Development.json  (or use user secrets)

dotnet restore
dotnet run
# → http://localhost:5000/swagger
```

### Frontend

```bash
cd frontend
npm install
npm start
# → http://localhost:4200  (proxies /api → localhost:5000)
```

### Database

For local dev, start SQL Server with Docker:
```bash
docker run -e "ACCEPT_EULA=Y" -e "SA_PASSWORD=YourStrong@Password123" \
  -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest
```

The schema is created automatically on first run via `EnsureCreated()`.

## API Endpoints

| Method | Path | Auth | Description |
|--------|------|------|-------------|
| POST | `/api/auth/register` | No | Register a new user |
| POST | `/api/auth/login` | No | Login, returns JWT |
| GET | `/api/documents` | Yes | List user's documents |
| POST | `/api/documents/upload` | Yes | Upload PDF/TXT/MD |
| DELETE | `/api/documents/{id}` | Yes | Delete a document |
| POST | `/api/chat/message` | Yes | Send a question (RAG) |
| GET | `/api/chat/conversations` | Yes | List conversations |
| GET | `/api/chat/conversations/{id}/messages` | Yes | Get messages + sources |
| DELETE | `/api/chat/conversations/{id}` | Yes | Delete conversation |

## Configuration

| Variable | Description |
|----------|-------------|
| `OpenAI__ApiKey` | Your OpenAI API key (required) |
| `OpenAI__ChatModel` | Chat model (default: `gpt-4o`) |
| `OpenAI__EmbeddingModel` | Embedding model (default: `text-embedding-3-small`) |
| `JwtSettings__Secret` | JWT signing secret (min 32 chars) |
| `ConnectionStrings__DefaultConnection` | SQL Server connection string |

## Production Notes

- Replace `EnsureCreated()` in `Program.cs` with EF Core migrations for production
- Add a vector database (pgvector, Qdrant, Azure AI Search) for large document collections
- The SQL Server Express edition used in Docker has a 10 GB database size limit
