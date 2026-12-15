# KnowledgeHub

[![build](https://github.com/avshaheen/KnowledgeHub/actions/workflows/ci.yml/badge.svg)](https://github.com/avshaheen/KnowledgeHub/actions/workflows/ci.yml)

An internal knowledge assistant for **Northstar Tech**, a made-up company. Employees log in and ask questions about company documents such as policies, handbooks and runbooks. Answers cite their sources and come **only from documents that employee is allowed to see**.

It uses the same stack and the same 3-project layout as Chat with PDF, plus the three things a real company assistant needs:

| New here | How |
| --- | --- |
| **Login** | JWT tokens. Passwords are stored as salted PBKDF2 hashes. Every endpoint needs a login unless it says `[AllowAnonymous]` (fallback policy). |
| **Permissions inside the search** | Every document belongs to `Everyone` or to one department. `DocumentAccess.VisibleTo` adds that rule to the SQL of every query, including the vector search, so hidden documents never reach the AI. |
| **More file types** | PDF (PdfPig), Word `.docx` (read directly from its ZIP/XML, no library), `.txt` and `.md`. Each type has its own `ITextExtractor`. |

## Try the permissions

1. Log in as **Layla (Admin)**, open **Documents**, and click **Add sample documents**. Wait until all of them are `Ready`.
2. Log out, log in as **Omar (Engineering)**, and ask *"What is the salary range for a senior engineer?"*. He gets *"I couldn't find anything…"*, because `Salary-Bands-2026.md` is HR only.
3. Log in as **Sara (HR)** and ask the same question. She gets the answer, with the source.
4. Omar can also try to open the HR file by its id: the API answers **404**, not 403, so he can't even tell that the file exists.

All demo passwords are `Password123!`. The demo users are only created in Development: see `DemoUsers.cs` and `SeedDemoUsersAsync`.

| User | Department | Sees |
| --- | --- | --- |
| admin@northstar.local | Management (Admin) | everything, and can upload, delete and re-process |
| sara@northstar.local | HR | Everyone + HR |
| omar@northstar.local | Engineering | Everyone + Engineering |
| maya@northstar.local | Sales | Everyone + Sales |

## Run it

1. Open `backend/KnowledgeHub.slnx` in Visual Studio and build it.
2. Copy `KnowledgeHub.Application/appsettings.Development.example.json` to `appsettings.Development.json` in the same folder and put in your PostgreSQL password. (That file is git-ignored, so your password never ends up on GitHub.)
3. Package Manager Console:
   ```
   Add-Migration InitialCreate -Project KnowledgeHub.DataAccess -StartupProject KnowledgeHub.Application
   ```
4. Press **F5**. `http://localhost:5120/api/health` should show `OK` for both. The demo users are created on this first run.
5. Start the frontend:
   ```
   cd frontend
   npm install
   npm start
   ```
   Then open http://localhost:4200 and click a demo user.

## How a question is answered

```
Angular  POST /api/conversations/{id}/messages   Authorization: Bearer eyJ...
  → UseAuthentication  checks the JWT (signature, issuer, audience, expiry) → User = Omar, role Employee, department Engineering
  → UseAuthorization   fallback policy: must be logged in ✔
  → ChatService
       conversation must belong to Omar (otherwise 404)
       question → embedding
       SELECT ... FROM DocumentChunks JOIN Documents
        WHERE status = 'Ready'
          AND (department = 'Everyone' OR department = 'Engineering')      ← DocumentAccess.VisibleTo
          AND embedding <=> @question <= 0.6
        ORDER BY embedding <=> @question LIMIT 5
       prompt (rules + history + numbered sources) → llama3.2 → answer with [1] [2]
```

Uploading works like Chat with PDF: the file is saved, the row is `Pending`, and `IngestionWorker` processes it in the background (text, then chunks, then embeddings).

## Project map

```
backend/
  KnowledgeHub.Domain/        Entities: User, Document, DocumentChunk, Conversation (has UserId), Message
                              Constants/Departments, Enums: UserRole, DocumentStatus, MessageRole
  KnowledgeHub.DataAccess/    AppDbContext, EntityConfigurations (unique email, department index, vector(768)), Migrations
  KnowledgeHub.Application/
    Controllers/              AuthController, DocumentsController, ConversationsController, HealthController
    Services/                 Login: PasswordHasher, TokenService, CurrentUser, AuthService, DemoUsers
                              Access: DocumentAccess   ← the permission rule, in one place
                              RAG:    DocumentService, IngestionService, TextChunkerService, ChatService, AiService
    TextExtractors/           ITextExtractor + Pdf / Docx / PlainText
    HostedServices/           IngestionWorker
    Extensions/               AddAuth (JWT + policies), AddAppServices, migrations + demo users
    SampleDocuments/          Everyone/ HR/ Engineering/ Finance/ Sales/   ← the folder name = who can see it
    KnowledgeHub.Application.http

frontend/src/app/
  core/auth/                  auth.service (session), auth.interceptor (adds the token, handles 401), auth.guard
  features/login | chat | documents
```

## Security notes (and what you'd change for production)

- **The API is the real protection.** Hiding buttons in Angular and `authGuard` only make the app nicer to use, because anyone can change JavaScript in their own browser. Every check also exists in C#: `[Authorize(Policy = Policies.Admin)]`, `VisibleTo`, and the `UserId` checks on conversations.
- **The signing key** `Jwt:SigningKey` in `appsettings.json` is a development key. Anyone who has it can create admin tokens. In production, put it in User Secrets or a vault.
- **Tokens are kept in localStorage**, which is simple for learning. Production apps often use HttpOnly cookies, or log in with Microsoft Entra ID instead of their own users.
- **The AI is told** never to guess salaries or personal data. Even so, the real guarantee is that it never receives documents the user may not see.
