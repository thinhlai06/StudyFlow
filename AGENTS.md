# AGENTS.md

StudyFlow: anonymous (cookie, no login) study web app for students: calendar/plans, to-do, SM-2 flashcards, Pomodoro/music, streak. Modules share data through `StudyLog`. Docs are Vietnamese; code, identifiers and commits are English. Index: [docs/README.md](docs/README.md).

## Status
Sprint 0: only docs and repo config exist. Paths marked (S0-xx) are created by that task. Do not invent them.

## Commands (available after S0-04 / S0-13)
- `dotnet build`, `dotnet test`, `dotnet run --project src/StudyFlow.Web`
- `docker compose -f ci-cd/docker/docker-compose.yml up`

## Architecture
.NET 10, ASP.NET Core MVC + JSON API, EF Core + PostgreSQL, hexagonal:
`Domain ← Application ← Infrastructure`; `Web` references Infrastructure only in `Program.cs`.
- Domain: pure logic (SM-2, Streak, `LearningDay`). No EF, no ASP.NET.
- Application: use cases and ports (`ICurrentOwner`, `IClock`, repositories). Depends on Domain only.
- Infrastructure: EF Core, repositories, clock. Web: controllers, views, ViewComponents, JS/CSS.
- Code lives in `Modules/{Platform,Subjects,Calendar,Plans,Tasks,Cards,Focus,Music,Today}` of each project. Modules talk only through public ports. Architecture.Tests enforce this.

## Rules
- **Isolation (R1):** `OwnerId` comes only from `ICurrentOwner`, never from the client. No `IgnoreQueryFilters` or raw SQL without Thinh's review. New data needs a two-owner integration test.
- **Time:** store UTC; use `IClock` and `LearningDay.From(utc, tz)`; avoid `DateTime.Now` outside `SystemClock`.
- **UI:** Vietnamese text, Bootstrap Icons only, no emoji, responsive from 375px, empty/error/loading states.
- **Spec-driven:** read `docs/specs/US-xx-*.md`, write failing tests, then Domain → Application → Infrastructure → Web. Update OpenAPI, ERD or ADR when behavior changes. If a spec is missing or unclear, ask instead of guessing.
- **Ownership:** edit only your module unless the task says otherwise ([CODEOWNERS](.github/CODEOWNERS)). `Program.cs`, layout and `AppDbContext` belong to Thinh.

## Git and PRs
- One task = one branch from latest `main` (`feature/US-xx-...`, `chore/S0-xx-...`) = one PR under about 400 lines.
- Commit: `type(ID): short English description`.
- PR: Vietnamese, title `[ID] ...`, issue summary of at most 100 words, `Closes #n`.
- Agents open PRs but never merge; a human squash-merges.
- Never add `Co-Authored-By` or any AI attribution to commits, PRs or issues.

## Definition of Done
CI green, all acceptance criteria met, pure logic tested, docs updated, works on laptop and phone, no console errors. See [dor-dod](docs/process/dor-dod.md).

## Forbidden
Committing secrets or connection strings (repo is public); pushing to `main`; editing merged migrations; manual `DbSet`; cross-module references; writing files to disk (free hosting is ephemeral).
