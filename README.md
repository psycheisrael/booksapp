# Shelved: rate and review books

A book-review site, like a film-rating site but for books. Members add books (with an optional cover image), give them a 1–5 star rating and write a review. Anyone can browse, search by title or author, filter by genre, and list books from best to worst rated.

**Stack:** ASP.NET Core 8 MVC · C# · EF Core + SQL Server · ASP.NET Core Identity · Bootstrap 5 · vanilla JS · Serilog · xUnit · Open Library API · AWS CodeBuild/CodePipeline · SonarCloud

## Features

| Feature | Where |
|---|---|
| Register / sign in / sign out (lockout after 5 failed tries) | `AccountController` |
| Guest access: browse, search and read reviews only | `[AllowAnonymous]` on read actions; everything else is `[Authorize]` |
| Search by title **or** author, filter by genre, sort by best rated / most reviewed / newest / A–Z, paging | `BooksController.Index`, `BookService.SearchAsync` |
| Add, edit and delete a book, with optional cover upload (only the person who posted it can change it) | `BooksController`, `BookService` |
| Autofill title, author, year, ISBN, description, cover and genres from **Open Library** | `OpenLibraryClient`, `wwwroot/js/book-lookup.js` |
| Star rating + review; edit or delete your own (one review per user per book) | `ReviewsController`, `ReviewService` |
| Every book a user has posted | `/u/{username}`, "My books" |
| Share a book (phone share sheet, or copy link on desktop) | `wwwroot/js/site.js` |

## Database (SQL Server)

```
AspNetUsers (Identity) ──< Books  (CreatedByUserId: "books posted by user")
       │                     │
       └──────< Reviews >────┘     books ⇄ users join table, carries Rating 1–5 + Comment
                             │     UNIQUE (BookId, UserId), CHECK Rating BETWEEN 1 AND 5
Categories ──< BookCategories >── Books     books ⇄ genres join table, PK (BookId, CategoryId)
```

Fifteen genres are seeded. `database/Shelved.sql` is an idempotent script you can open and run in **SSMS**.

## Running locally

1. Have SQL Server (Express/Developer/LocalDB) running. Edit `ConnectionStrings:DefaultConnection` in `src/Shelved.Web/appsettings.json`, or use user secrets.
2. Create the database, using either option:

   - **SSMS:** run `database/Shelved.sql`.
   - **CLI:** run the commands below.

   ```bash
   dotnet tool restore
   ```

   ```bash
   dotnet ef database update -p src/Shelved.Web
   ```

   In Development the app also applies migrations on startup (`Database:MigrateOnStartup`).
3. Start the site:

```bash
dotnet run --project src/Shelved.Web
```

Run the tests:

```bash
dotnet test
```

## Quality and safety

- **Input validation:** DataAnnotations plus regexes in one place (`Infrastructure/ValidationPatterns.cs`): username, display name, password strength, author names (Unicode-aware), ISBN-10/13 including the checksum, and Open Library URLs. Every rule is checked on the server; the browser checks the same rules first for quick feedback.
- **Uploads:** the file size (2 MB max), extension and **file signature** are all checked, and files get a generated name, so a renamed `.exe` is rejected.
- **Exception handling:** `NotFoundException` / `ForbiddenException` → friendly 404/403 pages through `DomainExceptionMiddleware`. Anything unexpected is logged and shows a generic 500 page with a reference ID. If the Open Library API fails, the site keeps working and only autofill is lost.
- **Security:** anti-forgery tokens on every POST, owner checks in the service layer (not only hidden buttons), open-redirect protection on login, a rate limit on the lookup API, and API results added to the page without `innerHTML`.
- **Logging:** Serilog writes to the console and to daily rolling files in `logs/`, plus one log line per request.
- **Tests (70):** service tests run on a real relational database (SQLite in-memory), so the unique and check constraints and cascades are tested. There are also regex and validator tests, Open Library parsing with a stub HTTP handler, and full-app endpoint tests through `WebApplicationFactory`.

## CI/CD (AWS + SonarCloud)

`buildspec.yml` runs in CodeBuild: restore → SonarCloud begin → build → test with coverage → SonarCloud end → publish → generate the SQL script. Wire it into CodePipeline (Source: GitHub → Build: CodeBuild → Deploy: Elastic Beanstalk or App Runner, with the DB on RDS SQL Server). Set `SONAR_ORGANIZATION` and `SONAR_PROJECT_KEY`, and store the token in Secrets Manager under `shelved/sonarcloud`.

> For production on AWS, swap `LocalImageStorage` for an S3 version of `IImageStorage`, because local files don't survive redeploys.

## Putting it online

The app ships as a Docker image (`Dockerfile`). On startup it creates or updates the database tables itself. It serves `/health` for the host's health checks, and keeps sign-ins valid across restarts by storing its encryption keys in the database.

Settings, as environment variables:

| Variable | Value |
|---|---|
| `ConnectionStrings__DefaultConnection` | the SQL Server connection string |
| `Database__SeedDemoData` | `true` on a fresh site to load 12 sample books (real Open Library covers) |
| `ASPNETCORE_ENVIRONMENT` | `Production` |

**AWS (matches the pipeline):**

1. **Database:** create an **RDS for SQL Server Express** instance (`db.t3.micro` is free-tier eligible).
2. **App image:** push the Docker image to **ECR**. You can add `docker build` and `docker push` to `buildspec.yml`.
3. **Run it:** create an **App Runner** service from that image on port `8080`, with the environment variables above. **Elastic Beanstalk** (Docker platform) works too.
4. **Connect them:** allow the app to reach the database on port 1433 (the RDS security group, or an App Runner VPC connector).

**Cheapest alternative:** an **Azure SQL Database** free offer plus any Docker host (Azure App Service, Render, Fly.io).

## Ideas for later

Comment threads under reviews · "want to read" shelves · admin moderation role · S3 cover storage · email confirmation
