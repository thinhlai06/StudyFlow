# AGENTS.md

StudyFlow: anonymous (cookie, no login) student web app: calendar, to-do, SM-2 flashcards, Pomodoro, streak. Docs are Vietnamese; code and commits are English. Index: [docs/README.md](docs/README.md). Paths marked (S0-xx) are created by that task; do not invent them.

## Spec-driven workflow (mandatory, in order, never skip)
The spec is the source of truth. Code never leads.
1. **Locate:** read the issue and `docs/specs/US-xx-*.md` (AC, API, data, UI, tests). No spec or unclear AC: STOP and ask a human. Never guess.
2. **Contract first:** update OpenAPI (`docs/api`) and ERD (`docs/data`) before code, in the same PR.
3. **Tests first:** one failing test per acceptance criterion. Run them and see red.
4. **Implement the minimum** to go green, layer by layer: Domain → Application → Infrastructure → Web. Nothing outside the spec.
5. **Verify:** build, test and Architecture.Tests green. Map every AC to a test or manual check.
6. **Sync docs:** if behavior must differ from the spec, change the spec first and flag it in the PR. Architectural decision: add an ADR.
7. **PR:** tick each AC honestly, list anything undone. Never claim done without evidence.

## Commands (after S0-04 / S0-13)
`dotnet build`, `dotnet test`, `dotnet run --project src/StudyFlow.Web`, `docker compose -f ci-cd/docker/docker-compose.yml up`

## Architecture
.NET 10, MVC + JSON API, EF Core + PostgreSQL, hexagonal: `Domain ← Application ← Infrastructure`; `Web` references Infrastructure only in `Program.cs`. Domain is pure logic (no EF, no ASP.NET). Application holds use cases and ports (`ICurrentOwner`, `IClock`). Code lives in `Modules/{Platform,Subjects,Calendar,Plans,Tasks,Cards,Focus,Music,Today}`; modules talk only through public ports.

## Rules
- **Isolation (R1):** `OwnerId` only from `ICurrentOwner`, never the client. No `IgnoreQueryFilters` or raw SQL without Thinh's review. New data needs a two-owner integration test.
- **Time:** store UTC; use `IClock` and `LearningDay.From(utc, tz)`; avoid `DateTime.Now` outside `SystemClock`.
- **UI:** Vietnamese text, Bootstrap Icons only, no emoji, responsive from 375px.
- **Ownership:** edit only your module unless told otherwise ([CODEOWNERS](.github/CODEOWNERS)). `Program.cs`, layout, `AppDbContext` belong to Thinh.

## Git and PRs
- One task = one branch from latest `main` = one PR under 400 lines. Commit: `type(ID): short English description`.
- PR: Vietnamese, title `[ID] ...`, issue summary of at most 100 words, `Closes #n`. Agents open PRs, never merge.
- Never add `Co-Authored-By` or any AI attribution.
- Done means: [dor-dod](docs/process/dor-dod.md).

## Forbidden
Secrets in the repo; pushing to `main`; editing merged migrations; manual `DbSet`; cross-module references; writing files to disk (ephemeral hosting); code without a spec.
