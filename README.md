# UAE-Vehicle-NumberPlate-&-Mulkya-Recognition-AI

**نظام التعرف الذكي على لوحات المركبات والملكيات في الإمارات**

> On-premises AI agent that reads UAE vehicle number plates and Mulkiya (vehicle registration cards), returning validated structured JSON — fully local, no cloud required.

---

## 📌 Overview

**UAE Vehicle NumberPlate & Mulkya Recognition AI** is an Intelligent Document Processing (IDP) platform purpose-built for UAE-specific documents. Upload a vehicle plate photo, a Mulkiya (registration card), or any mixed document — the system returns structured, validated data with per-field confidence in seconds.

The system is designed **local-first** using Ollama + Qwen vision-language models, with optional cloud providers (OpenAI / Gemini / Azure) selectable purely through configuration. All processing, storage, and correction workflows can run entirely on-premises.

### What It Does Today (v0.1)

| Capability | Details |
|---|---|
| 🇦🇪 UAE License Plate Extraction | English + Arabic, all 7 emirates, all plate categories |
| 📄 Mulkiya (Vehicle Registration Card) Extraction | Plate, owner, vehicle, dates, chassis, engine |
| 📂 Generic Document Extraction | PDF (text layer + scanned), Word, Excel, images |
| 🎨 Plate Category Classification | Amoomi, Khusoosi, Naql Aam, Naql Khas, Ojrah, Tijari, Tasdeer, Hukoomi |
| 🔍 Per-field Confidence Scoring | Every field has its own confidence score |
| ✏️ Human-in-the-Loop Corrections | Edit any field from the Testing page and save |
| 📊 Real-Time Dashboard | Live stats, confidence distribution, recent extractions |
| 🔀 Local ↔ Cloud Provider Toggle | Zero code change — flip a JSON config value |
| 🌐 Arabic + English OCR | Tesseract 5 as fast-path fallback |
| ⚡ Fast-Path OCR Optimization | Tesseract first (2–5s); vision LLM only if OCR fails |

---

## 🏗️ Architecture

```
┌──────────────────────────────────────────────────────────────────┐
│  REACT + Vite + TypeScript + Ant Design                          │
│  ├── /dashboard  →  live stats, confidence, recent extractions    │
│  └── /test       →  upload, view JSON, edit, save corrections    │
└────────────────────────┬─────────────────────────────────────────┘
                         │  HTTP (CORS enabled)
┌────────────────────────▼─────────────────────────────────────────┐
│  .NET 10 Minimal API                                             │
│                                                                  │
│  Pipeline per file:                                              │
│   1. TypeDetector       (extension + heuristics)                 │
│   2. Extractor          (PDF / Word / Excel / Tesseract OCR)     │
│   3. Router             (Plate | Mulkiya | GenericDoc)           │
│   4. LLM Structuring    (Ollama | OpenAI | Gemini)               │
│   5. Validator          (regex, emirate rules, category rules)   │
│   6. Confidence Scorer  (per-field + review flag)                │
│   7. Dapper → SQL Server (audit trail + user corrections)        │
└────────────────────────┬─────────────────────────────────────────┘
                         │
┌────────────────────────▼─────────────────────────────────────────┐
│  SQL Server 2022                                                 │
│  Documents | Extractions | Corrections | AuditTrail              │
└──────────────────────────────────────────────────────────────────┘
                         │
┌────────────────────────▼─────────────────────────────────────────┐
│  Ollama (local)   →  qwen2.5vl:3b         (vision)                │
│                   →  qwen2.5:7b-instruct (text)                  │
│  Tesseract 5      →  eng + ara traineddata (OCR fallback)        │
└──────────────────────────────────────────────────────────────────┘
```

---

## 🧠 AI Models & Providers

The system uses a **pluggable provider architecture**. Every pipeline can switch between local and cloud inference by editing one line in `appsettings.json`.

### Default Stack (Local, On-Premises)

| Component | Model | Purpose |
|---|---|---|
| **Vision LLM** | `qwen2.5vl:3b` (via Ollama) | Reads plate images, Mulkiya scans, document photos |
| **Text LLM** | `qwen2.5:7b-instruct` (via Ollama) | Structures OCR text into JSON |
| **OCR** | Tesseract 5 (`eng` + `ara`) | Fast text extraction (2–5s vs 60–240s for vision LLM) |

### Optional Cloud Providers

| Provider | Models | Toggle |
|---|---|---|
| OpenAI | `gpt-4o-mini`, `gpt-4o` | `"DefaultProvider": "openai"` |
| Google Gemini | `gemini-2.0-flash` | `"DefaultProvider": "gemini"` |
| Azure OpenAI | Same as OpenAI | Custom endpoint config |

### Why Local-First?

- **Data sovereignty** — banking, government, and commercial documents never leave your infrastructure
- **Cost** — no per-page API fees
- **Latency control** — tunable to your hardware
- **Cloud is optional** — switch on demand for accuracy-critical batches

### Why qwen2.5vl:3b?

- Best open-weight vision model available in Ollama for Arabic + English
- Handles mixed-script plates and Mulkiya layouts naturally
- Runs on consumer GPUs (8GB+ VRAM) or CPU (slow but functional)
- Strong JSON output with `format: "json"` enforcement

---

## 🎨 UAE Plate Categories Supported

The system understands the full UAE plate taxonomy across all seven emirates.

| Category | Arabic | Meaning | Typical Plate Color |
|---|---|---|---|
| Amoomi | عمومي | Public / Commercial | Green or Yellow (taxis, commercial hire) |
| Khusoosi | خصوصي | Private | White (personal cars) |
| Naql Aam | نقل عام | Public Transport / Cargo | Green (freight trucks, buses) |
| Naql Khas | نقل خاص | Private Transport | Green or White (company pickups / vans) |
| Ojrah | أجرة | Taxi | Yellow (licensed taxis) |
| Tijari | تجاري | Trade / Commercial | Red or Green (dealerships, fleets) |
| Tasdeer | تصدير | Export | Blue (vehicles leaving the UAE) |
| Hukoomi | حكومي | Government | Black / Dark Green / White |

### Emirates Supported

**Abu Dhabi · Dubai · Sharjah · Ajman · Ras Al Khaimah · Fujairah · Umm Al Quwain**

Each emirate has code-range validation rules applied after LLM extraction.

---

## 📂 Project Structure

```
UAE-Vehicle-NumberPlate-&-Mulkya-Recognition-AI/
│
├── src/
│   ├── UaeDocs.Api/                     # .NET 10 Minimal API host
│   │   ├── Program.cs                   # DI, CORS, Swagger, route wiring
│   │   ├── Endpoints/
│   │   │   └── ExtractEndpoints.cs      # /api/extract, /api/dashboard
│   │   ├── appsettings.json             # Provider toggle lives here
│   │   └── UaeDocs.Api.csproj
│   │
│   ├── UaeDocs.Core/                    # Domain + pipeline (no DB, no HTTP)
│   │   ├── Contracts/
│   │   │   └── ExtractionModels.cs      # ExtractionResult, DashboardStats
│   │   ├── Interfaces/
│   │   │   └── ILlmProvider.cs          # Provider + repository abstractions
│   │   ├── Providers/
│   │   │   ├── OllamaLlmProvider.cs     # Local Ollama via HTTP
│   │   │   └── OpenAiLlmProvider.cs     # Cloud OpenAI / Azure OpenAI
│   │   ├── Extraction/
│   │   │   ├── TypeDetector.cs          # File → Kind + DocType
│   │   │   ├── PdfTextExtractor.cs      # PdfPig text-layer extraction
│   │   │   ├── WordExtractor.cs         # OpenXml
│   │   │   ├── ExcelExtractor.cs        # ClosedXML
│   │   │   └── TesseractCliExtractor.cs # CLI OCR fallback (eng + ara)
│   │   ├── Prompts/
│   │   │   ├── PlatePrompt.cs           # UAE plate prompt (vision + OCR)
│   │   │   ├── MulkiyaPrompt.cs         # Registration card prompt
│   │   │   └── GenericPrompt.cs         # Fallback document prompt
│   │   ├── Validation/
│   │   │   ├── PlateValidator.cs        # Emirate + code + digits rules
│   │   │   └── MulkiyaValidator.cs
│   │   └── Pipeline/
│   │       └── DocumentPipeline.cs      # Main orchestrator
│   │
│   └── UaeDocs.Persistence/             # Dapper repositories
│       ├── ExtractionRepository.cs
│       └── DashboardRepository.cs
│
├── ui/
│   └── uaedocs-ui/                      # React + Vite + TypeScript
│       ├── src/
│       │   ├── main.tsx
│       │   ├── App.tsx                  # Layout + routing
│       │   ├── api/
│       │   │   └── client.ts            # Typed API client
│       │   └── pages/
│       │       ├── Dashboard.tsx        # Stats, recent, live refresh
│       │       └── Testing.tsx          # Upload, edit, correct
│       ├── package.json
│       └── vite.config.ts
│
├── db/
│   └── 001_init.sql                     # Schema + indexes
│
├── samples/                             # (gitignored) test images
│   ├── plates/
│   ├── mulkiya/
│   └── docs/
│
├── setup-dotnet.ps1                     # One-click backend setup
├── setup-ui.ps1                         # One-click frontend setup
├── .gitignore
└── README.md
```

---

## 🌐 API Reference

Base URL: `http://localhost:5000`

### `GET /api/health`

Liveness probe.

**Response**
```json
{ "status": "ok", "utc": "2026-12-05T10:22:33Z" }
```

---

### `POST /api/extract`

Upload one or more files. `multipart/form-data`. Mixed types accepted.

**Request**
```
files: <file1>, <file2>, ...
```

**Response**
```json
{
  "batchId": "b_20261205_102233_a1b2c3",
  "count": 2,
  "results": [
    {
      "id": "8c2b...",
      "fileName": "dubai_plate.jpg",
      "docType": "Plate",
      "status": "Extracted",
      "reviewRequired": false,
      "confidence": 0.92,
      "fields": {
        "emirate": "Dubai",
        "codeEn": "A",
        "codeAr": "أ",
        "number": "12345",
        "plateCategory": "Khusoosi",
        "plateColor": "white"
      },
      "fieldConfidence": {
        "emirate": 0.95,
        "codeEn": 0.94,
        "codeAr": 0.88,
        "number": 0.96
      },
      "provider": "ollama:qwen2.5vl:3b",
      "durationMs": 3410,
      "extractedAt": "2026-12-05T10:22:35Z"
    },
    {
      "id": "e_7f3a...",
      "fileName": "mulkiya.pdf",
      "docType": "Mulkiya",
      "status": "Extracted",
      "reviewRequired": false,
      "confidence": 0.88,
      "fields": {
        "plateNumber": "12345",
        "plateCode": "A",
        "emirate": "Dubai",
        "ownerName": "Ahmed Al Mansoori",
        "vehicleMake": "Toyota",
        "vehicleModel": "Camry",
        "registrationDate": "2025-08-15",
        "expiryDate": "2026-08-14"
      },
      "provider": "ollama:qwen2.5vl:3b",
      "durationMs": 5210
    }
  ]
}
```

---

### `GET /api/extract/{id}`

Retrieve a single extraction by ID (returns fields, confidence, raw text, error, timings).

---

### `PATCH /api/extract/{id}`

Apply manual corrections (used by the Testing page).

**Request**
```json
{
  "fields": { "number": "12346", "plateCategory": "Khusoosi" },
  "reason": "manual correction"
}
```

**Response**
```json
{ "ok": true }
```

---

### `GET /api/dashboard/stats`

Aggregated stats + recent extractions for the Dashboard page.

**Response**
```json
{
  "totalExtractions": 47,
  "plateCount": 31,
  "mulkiyaCount": 12,
  "genericDocCount": 4,
  "avgConfidence": 0.87,
  "reviewPending": 3,
  "recent": [ /* last 15 extractions */ ]
}
```

---

### Debug Endpoints

| Endpoint | Purpose |
|---|---|
| `GET /api/debug/extraction/{id}` | Full raw record (fieldsJson, fieldConfidenceJson, rawText, raw LLM output) |
| `GET /api/debug/ollama-check` | Verifies Ollama reachable + lists installed models |

---

## 🗄️ Database Schema

```sql
CREATE TABLE dbo.Documents (
    Id             UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    FileName       NVARCHAR(500)    NOT NULL,
    MimeType       NVARCHAR(200)    NOT NULL,
    DocType        NVARCHAR(50)     NOT NULL,
    FileHash       CHAR(64)         NOT NULL,
    FileSize       BIGINT           NOT NULL,
    FileBytes      VARBINARY(MAX)   NOT NULL,
    UploadedAt     DATETIME2        NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.Extractions (
    Id                    UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    DocumentId            UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.Documents(Id),
    DocType               NVARCHAR(50)     NOT NULL,
    Status                NVARCHAR(50)     NOT NULL,
    Provider              NVARCHAR(100)    NOT NULL,
    ReviewRequired        BIT              NOT NULL,
    Confidence            FLOAT            NOT NULL,
    FieldsJson            NVARCHAR(MAX)    NOT NULL,
    FieldConfidenceJson   NVARCHAR(MAX)    NOT NULL,
    RawText               NVARCHAR(MAX)    NULL,
    ErrorMessage          NVARCHAR(MAX)    NULL,
    DurationMs            BIGINT           NOT NULL,
    CreatedAt             DATETIME2        NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.Corrections (
    Id             UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    ExtractionId   UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.Extractions(Id),
    FieldName      NVARCHAR(100)    NOT NULL,
    OriginalValue  NVARCHAR(MAX)    NULL,
    CorrectedValue NVARCHAR(MAX)    NOT NULL,
    Reason         NVARCHAR(500)    NULL,
    CreatedAt      DATETIME2        NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.AuditTrail (
    Id            BIGINT IDENTITY PRIMARY KEY,
    ExtractionId  UNIQUEIDENTIFIER NULL,
    Step          NVARCHAR(100)    NOT NULL,
    Payload       NVARCHAR(MAX)    NULL,
    DurationMs    BIGINT           NULL,
    CreatedAt     DATETIME2        NOT NULL DEFAULT SYSUTCDATETIME()
);
```

Full DDL with indexes: [`db/001_init.sql`](db/001_init.sql)

---

## ⚙️ Configuration

All provider toggling happens in **`src/UaeDocs.Api/appsettings.json`**. No code rebuild required.

```json
{
  "ConnectionStrings": {
    "Default": "Server=localhost;Database=UaeDocs;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False;Connect Timeout=60;"
  },
  "Extraction": {
    "DefaultProvider": "ollama",
    "Providers": {
      "ollama": {
        "Endpoint": "http://localhost:11434",
        "VisionModel": "qwen2.5vl:3b",
        "TextModel": "qwen2.5:7b-instruct",
        "TimeoutSeconds": 120
      },
      "openai": {
        "Enabled": false,
        "ApiKey": "",
        "VisionModel": "gpt-4o-mini",
        "TextModel": "gpt-4o-mini"
      }
    }
  }
}
```

**To switch Local → Cloud:** change `"DefaultProvider"` to `"openai"`, paste an `ApiKey`, restart the API. Same UI, same endpoints, same schema — zero code changes.

---

## 🚀 Getting Started

### Prerequisites

| Requirement | Version | Purpose |
|---|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | 10.0+ | Backend runtime |
| [Node.js](https://nodejs.org/) | 20+ | Frontend build |
| [SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) | 2022 | Database |
| [Ollama](https://ollama.com/download) | Latest | Local LLM runtime |
| [Tesseract 5](https://github.com/UB-Mannheim/tesseract/wiki) | 5.x | OCR fallback (install Arabic + English packs) |
| Visual Studio 2022/2026 **or** VS Code | — | Development IDE |

### Step 1 — Clone & pull models

```bash
git clone https://github.com/<your-user>/UAE-Vehicle-NumberPlate-&-Mulkya-Recognition-AI.git
cd UAE-Vehicle-NumberPlate-&-Mulkya-Recognition-AI

ollama pull qwen2.5vl:3b
ollama pull qwen2.5:7b-instruct
```

### Step 2 — Create the database

Open **SQL Server Management Studio** → connect to `localhost` → open [`db/001_init.sql`](db/001_init.sql) → Execute.

### Step 3 — Run setup scripts

From the repo root in PowerShell:

```powershell
.\setup-dotnet.ps1
.\setup-ui.ps1
```

These install NuGet packages, scaffold the folder structure, and write all source files.

### Step 4 — Run

**Terminal 1 — API**
```bash
dotnet run --project src/UaeDocs.Api --urls "http://localhost:5000"
```
Swagger UI: http://localhost:5000/swagger

**Terminal 2 — UI**
```bash
cd ui/uaedocs-ui
npm run dev
```
Application: http://localhost:5173

---

## 🔬 How Accuracy Is Achieved

No single model delivers perfect accuracy. The system combines **four defensive layers**:

### 1. Fast-Path OCR (Tesseract)

The pipeline first tries Tesseract OCR (2–5 seconds). If it returns ≥10 characters, the text LLM structures the result. The vision LLM is only invoked when OCR fails or returns too little text.

**Benefit:** ~10× speed improvement on clean images with no accuracy loss.

### 2. Structured Prompting with Forced JSON

Every Ollama call uses `format: "json"` at the API level and a strict schema prompt with few-shot examples. Hallucinated keys are impossible; unreadable fields return `null`.

### 3. Validation Rules

Each document type runs through deterministic validators:

- **Plate validator** — emirate code ranges, digit counts, Arabic ↔ English cross-check
- **Mulkiya validator** — required fields, date ranges, chassis number format

Failed validation drops field confidence and flags the record for review.

### 4. Confidence Scoring + Review Flag

Each field gets a confidence score. Aggregate confidence < 0.85 flags the record `ReviewRequired = true`, surfacing it in the dashboard for human verification.

**Cheques** (roadmap) will require mandatory review — never auto-accept financial documents.

---

## ⚠️ Known Limitations (v0.1)

1. **Single-file focus** — the API accepts multiple files, but batch behavior is being refined. Upload one file per request for reliability.
2. **Speed on CPU** — ~5–8 seconds per file with Tesseract fast-path; up to 60–240 seconds if the vision LLM path is triggered. A GPU (8GB+ VRAM) brings this down to 3–8 seconds.
3. **Arabic hallucination risk** — vision LLMs occasionally invent Arabic words on plates. Mitigated by restricting Arabic transcription to emirate names only and validating code/category deterministically.
4. **Doc-type routing** — currently based on filename hints and file extension. An automatic classifier is planned.
5. **No cheque support yet** — cheques require MICR OCR and amount-in-words cross-validation, which are on the roadmap.

---

## 🛠️ Tech Stack

### Backend
- **.NET 10** Minimal API
- **Dapper** for data access
- **SQL Server 2022** for persistence
- **FluentValidation** for rule engine
- **Serilog** for structured logging
- **Swashbuckle** for OpenAPI / Swagger

### Frontend
- **React 18** + **TypeScript**
- **Vite** for dev server + build
- **Ant Design** for UI components
- **React Router** for navigation

### AI
- **Ollama** local runtime
- **Qwen3-VL** (vision) + **Qwen2.5** (text)
- **Tesseract 5** OCR (eng + ara)
- **PdfPig** for PDF text extraction
- **OpenXml** for Word
- **ClosedXML** for Excel

### Optional Cloud
- **OpenAI** GPT-4o / GPT-4o-mini
- **Google Gemini** 2.0 Flash
- **Azure OpenAI**
- **Azure Document Intelligence**

---

## 📜 License

MIT License — see [LICENSE](LICENSE).

---

## 🙏 Acknowledgments

- **UAE government open data** for plate format and category references
- **Ollama team** for making local LLM inference trivial
- **Alibaba Qwen team** for open-weight multilingual vision models
- **UB Mannheim** for Windows Tesseract builds
- **The .NET, React, and open-source communities**

---

**Built for the UAE. Runs entirely on your infrastructure. 🇦🇪**
