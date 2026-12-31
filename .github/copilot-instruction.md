---
title: Copilot project memory
description: Persistent summary of the Azure AI Upskilling Hub application, GitHub configuration, deployment model, and maintenance instructions for future coding sessions
author: Microsoft
ms.date: 2026-12-31
ms.topic: reference
keywords:
  - copilot
  - project memory
  - github actions
  - azure app service
  - blazor
estimated_reading_time: 7
---

## Purpose

Use this file as the primary project memory for future work in this repository.
When making meaningful changes, update this file and also update
[changelog.md](../changelog.md) in the same commit.

## App identity

* App name: `UpskillTracker`
* User-facing title: `Hammad's Learning Portal`
* Repository: `haslam93/PersonalizedLearningApp`
* Primary production URL: <https://halearningapp.azurewebsites.net>
* Custom domain: <https://skilling.hammadaslam.com>
* Current access model: server-enforced PIN policy backed by Azure app setting `AccessPin`, a revocable eight-hour session cookie, and Blazor circuit guards

## Current application architecture

* Framework: .NET 8 Blazor Web App
* UI library: MudBlazor
* Data layer: EF Core with SQLite locally and Azure Database for PostgreSQL Flexible Server in production
* Main functional areas:
  * Dashboard
  * Products
  * Live announcements
  * Plan
  * Certifications
  * Timeline
  * Learning History
  * My Tools
  * Resources
  * Notes
  * Copilot
* Resource suggestion behavior:
  * the Plan tab shows task-level matching links from the shared Resources library
  * the Dashboard focus list also surfaces matching links for active items
  * the Resources tab remains the single place where users add or edit links that power those suggestions
* Learning workspace behavior:
  * `LearningStudio` is the Dashboard's primary experience: ranked next action, resource links, Learn / Apply / Recall guide, topic progress map, and local-week activity chart
  * 15/30/60-minute budgets are planning guides, not timers or logged study time; map percentages represent recorded plan progress, not proficiency
  * default to 15 minutes; `StartTrainingItemAsync` changes only NotStarted to InProgress and records one start without inventing progress or overwriting notes/evidence
  * `TrainingCardActions` uses `TrackerService.UpdateTrainingProgressAsync` with the displayed version. A conditional update touches only progress, status and timestamps; only its winner records activity. Refresh stale cards, never overwrite an unrelated editor draft or silently reopen completed work.
  * `LearningRadarCatalog` supplies imported items and optional `LabWalkthrough` guides by trimmed lab title. Keep structured steps in published JSON, not in the learner's notes. Use public HTTPS sources, synthetic examples and explicit approval/cost boundaries. Never execute guide snippets in the app.
  * `LearningStudioSession.FocusItemId` retains an explicitly chosen agenda or Products step within the current visit; selecting a step must not start it, log progress, or change deadlines
  * `LearningInsightsBuilder.ReadBrief` extracts the first step and completion criteria from structured radar notes; keep the exact primary resource available, never a private notebook shortcut
  * `LearningInsightsBuilder` computes topic progress, local-week counts, remaining effort, and self-assessed 1/3/7-day recall intervals
  * recall is stored as ordinary `NoteEntry` rows with category `Active recall` and exact `training:<id>` / `confidence:<value>` tags; do not introduce a migration for these features
  * review dates use the original reflection `CreatedUtc` in the browser time zone, not `UpdatedUtc`
  * `LearningStudioSession` is owned by Home and preserves per-item recall drafts across tab changes within a circuit, never across users
  * Home uses `?view=` for eleven bookmarkable tabs, including `products`, and passes topic-specific `PlanNavigationRequest.Domain` to the Plan filter; navigation resolves tab keys rather than hardcoding shifted indices
  * opening a video is not evidence of watching: only an explicit Seen action records a watched-video event; do not rewrite existing history
* Learning-plan behavior:
  * `TrainingPlanPrioritizer.IsUrgentReview` selects actionable non-project RapidRamp items due within seven browser-local days or already missed, in deadline order; `?view=plan&focus=urgent` opens that filter. Project ramps use a separate 21-day window. Never recommend blocked or completed items.
  * core completion excludes `LearningLane.Stretch` items unless they are project-driven
  * the ten weekly Microsoft Fabric steps follow the AI capstone, then production hardening, an OpenText-style content scenario, a DP-600 gap assessment, and a customer architecture review
  * the one-time `fabric-opentext-events-priorities-v2` refresh updates existing seeded titles and scheduling while preserving status, progress, notes, evidence, and completion history
  * `return-schedule-2026-12-v1` reschedules only missed known seeds, the three exact old architecture/capstone defaults and the January 1 optional code-review default. Save the marker with the changes; never roll forward dates on each startup. Radar rescheduling requires both a known title and its import marker. New radar entries keep their own dates and lanes.
  * `?view=plan&focus=labs` includes all guided labs, even after completion. Seven labs (8.5 hours) run Dec 29 to Jan 5. The Jan 5 Jev 1.16 / Microsoft-Decision-1.1 exercise verifies dispatch briefs offline or via approved direct inference, distinct from the optional June ticket-routing exercise. `architect-lab-week-2026-12-v1` shifts three priority-4 reading defaults once, only on exact original dates with import marker, source, unstarted status, zero progress and empty evidence. Keep the agenda expandable.
  * certifications reuse the existing `TrainingItems` table with `TrainingItemType.Certification`, avoiding a production schema migration
  * the Certifications tab tracks target date, progress, status, preparation notes, and evidence and can import curated Microsoft, GitHub, and Databricks goals
  * GH-600 is seeded as completed. The AI-103 and DP-600 study targets come from `CertificationCatalog` (June 18 and August 13, 2027).
* Learning-history behavior:
  * `LearningActivities` is an append-only event table for starts, progress, completions, certifications, resource and announcement reads, watched videos, reflections, and personal-tool launches
  * existing production data is backfilled once behind metadata key `learning-history-backfill-v1`
  * detailed activity from the configured legacy SQLite database uses the separate import marker `legacy-sqlite-learning-history-import-v1`
  * live activity writes use provider-specific conflict-safe inserts so duplicate history tracking never rolls back the primary user action
  * repeated resource, video, announcement, and tool activity is deduplicated per source and UTC day
  * history rows keep denormalized titles and details and do not use foreign keys, so source deletion does not erase the learning record
  * browser-local history dates and times are produced through `BrowserTimeZoneService`; do not group user-facing calendar days using the Azure host time zone
  * the History heatmap uses a roving keyboard tab stop with arrow-key navigation, scrolls to recent days on first render, and does not frame inactive days as failures
* Navigation behavior:
  * Home navigates on tab activation, not on index changes from panel disposal. The lock form uses a native antiforgery-protected POST. Let Blazor disconnect on page unload, not submit: resize callbacks can still arrive while the POST is pending.
  * overview, reminder, dashboard, and planner summary controls navigate to the relevant Plan filter
  * cross-tab Plan requests include a monotonically increasing request id so later Home renders do not overwrite a user's manual Plan filters
  * the forward Timeline excludes completed work; historical accomplishments belong in Learning History
* Personal tools:
  * the My Tools tab mirrors the four current entries on `https://hammadaslam.com/tools-and-demos/`
  * tool launches are recorded in Learning History
* Product catch-up:
  * `LearningProductCatalog` matches bounded product names, preserves parent/IQ views, and ranks existing unfinished work without reopening blocked/completed items
  * official feeds include Fabric and Copilot Studio; per-source caps preserve coverage instead of dropping older products behind a global official-stream cap
  * unread counts describe the current cached feed only, not full release history; missing dates must not become fabricated "today" announcements
  * portal links use the current browser profile and never select a tenant or provision anything; use synthetic/public data for lab briefs
* OneNote bridge:
  * `LearningNotebookBridge` uses a protected Resource tagged `learning-notebook`, never a source-controlled personal URL or Graph credentials
  * Notes copies selected saved text with a portal source link and opens the user's HTTPS notebook link; no automatic/two-way sync or content reads
  * real Graph integration would need delegated authentication; app-only OneNote authentication is unsupported
  * Copilot resource and dashboard tools call tracker reads with `includeNotebookLinks: false`; resource matching excludes shortcuts and Copilot cannot create/edit a tagged notebook resource
* UI shell behavior:
  * the main app bar uses a minimal title and no fixed date badge
  * `components-reconnect-modal` must remain available so an open tab recovers cleanly when an Azure deployment replaces its Blazor Server circuit
  * Home does not load a second dashboard snapshot or repeat urgency metrics; `LearningStudio` leads the Dashboard and compact reporting follows it
  * `learning.css` bridges MudBlazor to Microsoft-inspired light and dark color variables. Both app and authentication documents load `theme.js` before first paint for explicit, saved, and system theme preferences.
  * Keep portal-owned asset URLs versioned with `BuildVersion.AssetKey` in both HTML documents. Without a new URL, returning browsers can reuse a previous release's CSS and JavaScript.
  * keep visible keyboard focus, skip navigation, reduced-motion support, and the reconnect overlay
  * overview metric buttons keep their label, value, and action as separate stacked elements; do not place heading components inline inside native buttons
  * overdue optional work does not trigger the main reminder warning
  * the Dashboard announcement feed initially renders six items and uses show-more/show-fewer controls to avoid excessively long mobile pages
  * data tables inside surface cards keep `overflow-x: auto` so wide rows stay horizontally scrollable and the trailing action column (for example the Plan tab Edit button) stays reachable
  * the Plan tab uses responsive item cards with a full-width Add/Edit form below; Update scrolls to the form through `scrollToElement`
  * deletions of personal learning records and channels require a confirmation dialog; `MudDialogProvider` is registered in MainLayout
* Live feed behavior:
  * the Dashboard shows a server-side cached feed of official Microsoft announcements
  * GitHub Changelog and Microsoft Security Blog are official sources. Derive `ImpactReason` from explicit changes in the visible text, not the publisher alone. Keep impact transient, sort unread before seen and high impact before routine within each group, and keep both filters usable with zero matches.
  * each filtered feed initially displays six announcements and can be expanded in six-item increments
  * users can open an announcement directly or save it into the shared Resources library
  * core Dashboard rendering must not wait for external feed HTTP calls; total source failure throws rather than caching an empty success
  * new radar items import their exact HTTPS primary reference into Resources; deleting a reference alone does not recreate it while its plan item still exists
* Main services:
  * `TrackerService`
  * `LearningProductCatalog` and `LearningNotebookBridge`
  * `AnnouncementFeedService`
  * `CopilotAuthService`
  * `CopilotChatService`
  * `PinSessionService`, `PinAuthentication`, and `PinCircuitAuthenticationStateProvider`
  * `ReadinessService`
* Database storage:
  * local development uses SQLite in the project data path
  * Azure uses a privately networked PostgreSQL Flexible Server
  * the web app authenticates to PostgreSQL with its managed identity
  * learning-radar `targetDate` values must be parsed as invariant `yyyy-MM-dd` calendar dates at UTC midnight; an unspecified `DateTime.Kind` crashes PostgreSQL startup imports
  * startup coverage must include imports after the one-time plan refresh is already applied, because that refresh can mask invalid radar timestamps on a fresh database

## Important source files

* App shell: [src/UpskillTracker/Components/App.razor](../src/UpskillTracker/Components/App.razor)
* Main layout: [src/UpskillTracker/Components/Layout/MainLayout.razor](../src/UpskillTracker/Components/Layout/MainLayout.razor)
* PIN gate: [src/UpskillTracker/Components/Features/PinGate.razor](../src/UpskillTracker/Components/Features/PinGate.razor)
* Dashboard: [src/UpskillTracker/Components/Features/DashboardView.razor](../src/UpskillTracker/Components/Features/DashboardView.razor)
* Training planner: [src/UpskillTracker/Components/Features/TrainingPlannerView.razor](../src/UpskillTracker/Components/Features/TrainingPlannerView.razor)
* Certifications: [src/UpskillTracker/Components/Features/CertificationsView.razor](../src/UpskillTracker/Components/Features/CertificationsView.razor)
* Learning history: [src/UpskillTracker/Components/Features/LearningHistoryView.razor](../src/UpskillTracker/Components/Features/LearningHistoryView.razor)
* Learning heatmap: [src/UpskillTracker/Components/Features/LearningHeatmap.razor](../src/UpskillTracker/Components/Features/LearningHeatmap.razor)
* Personal tools: [src/UpskillTracker/Components/Features/LearningToolsView.razor](../src/UpskillTracker/Components/Features/LearningToolsView.razor)
* Home page: [src/UpskillTracker/Components/Pages/Home.razor](../src/UpskillTracker/Components/Pages/Home.razor)
* Copilot chat UI: [src/UpskillTracker/Components/Features/CopilotChatView.razor](../src/UpskillTracker/Components/Features/CopilotChatView.razor)
* Styles: [src/UpskillTracker/wwwroot/app.css](../src/UpskillTracker/wwwroot/app.css)
* Announcement feed service: [src/UpskillTracker/Services/AnnouncementFeedService.cs](../src/UpskillTracker/Services/AnnouncementFeedService.cs)
* Certification catalog: [src/UpskillTracker/Services/CertificationCatalog.cs](../src/UpskillTracker/Services/CertificationCatalog.cs)
* Plan prioritization: [src/UpskillTracker/Services/TrainingPlanPrioritizer.cs](../src/UpskillTracker/Services/TrainingPlanPrioritizer.cs)
* Activity recorder: [src/UpskillTracker/Services/LearningActivityRecorder.cs](../src/UpskillTracker/Services/LearningActivityRecorder.cs)
* Personal tool catalog: [src/UpskillTracker/Services/LearningToolCatalog.cs](../src/UpskillTracker/Services/LearningToolCatalog.cs)
* Copilot chat service: [src/UpskillTracker/Services/CopilotChatService.cs](../src/UpskillTracker/Services/CopilotChatService.cs)
* Infra entry point: [infra/main.bicep](../infra/main.bicep)
* RG-scoped infra: [infra/resources.bicep](../infra/resources.bicep)
* CI workflow: [workflows/ci.yml](workflows/ci.yml)
* CD workflow: [workflows/cd.yml](workflows/cd.yml)
* Main docs: [../README.md](../README.md)
* Architecture doc: [../arch.md](../arch.md)

## Azure deployment state

* Subscription ID: `65135929-9d4d-48c2-bea4-86a24070ea4c`
* Tenant ID: `16b3c013-d300-468d-ac64-7eda0820b6d3`
* Resource group: `hammadlearningapp`
* Web app: `halearningapp`
* App Service plan: `plan-personal-learning-tn33sb`
* App Service plan SKU target: `P0v3`
* App Insights: `appi-personal-learning-tn33sb`
* Log Analytics workspace: `log-personal-learning-tn33sb`
* Hosting model: Linux App Service

## Current authentication and access model

* App Service Authentication is intentionally disabled
* `PinGate` renders native forms; the `PortalAccess` policy protects pages, API writes, and circuit events on the server
* Never trust browser storage as authorization. `PinSessionService` validates a protected cookie against a revocable process-local session
* Login has a shared five-attempts-per-minute rate limit and a fixed eight-hour session lifetime; production cookies are Secure and HttpOnly
* Locking revokes access in already-open tabs. App restarts require PIN re-entry; scale-out needs shared session/rate-limit storage and Blazor session affinity
* Login/logout and GitHub confirmation POSTs require antiforgery; announcement JSON writes send `X-CSRF-TOKEN` from `#portal-lock-form`
* GitHub OAuth is used inside the app for the Copilot tab only
* Keep GitHub identity primary and PIN identity separate so unlocking the portal cannot impersonate a GitHub Copilot sign-in
* The PIN must not be stored in source code
* The PIN is read from configuration key `AccessPin`
* In Azure, `AccessPin` is stored as an app setting
* In GitHub Actions, the PIN is supplied through a repository secret
* GitHub OAuth values are read from Azure app settings under `GitHubOAuth__*`
* The Copilot default model is read from `CopilotSdk__DefaultModel`

## GitHub Actions configuration

### Secrets currently present on GitHub

Record secret names and purpose only. Do not store secret values in this file.

* `APP_ACCESS_PIN` - access PIN injected into Azure app setting `AccessPin`
* `APP_GH_OAUTH_CLIENT_ID` - GitHub OAuth app client ID injected into Azure app setting `GitHubOAuth__ClientId`
* `APP_GH_OAUTH_CLIENT_SECRET` - GitHub OAuth app client secret injected into Azure app setting `GitHubOAuth__ClientSecret`
* `APP_POSTGRES_ADMIN_PASSWORD` - bootstrap PostgreSQL administrator password used during infrastructure deployment
* `APP_YOUTUBE_API_KEY` - YouTube Data API key injected into Azure app setting `YouTube__ApiKey`
* `AZURE_CLIENT_ID` - OIDC app/client ID used by GitHub Actions for Azure login
* `AZURE_SUBSCRIPTION_ID` - Azure subscription used by deployment workflow
* `AZURE_TENANT_ID` - Azure tenant used by deployment workflow

### Variables currently present on GitHub

* `AZURE_WEBAPP_NAME=halearningapp`

## GitHub Actions pipeline summary

### CI workflow

File: [workflows/ci.yml](workflows/ci.yml)

* Runs on pull requests
* Runs on pushes to:
  * `main`
  * `develop`
  * `feature/**`
* Steps:
  * checkout
  * setup .NET 8
  * compile Bicep
  * restore and build the .NET regression project
  * run .NET tests against SQLite and a disposable PostgreSQL 16 service, plus isolated browser journeys
  * run dependency-free Node checks for the complete radar schema and a fake-Azure-CLI guard covering read-only checks, explicit recovery, and error states
  * retain validation artifacts for seven days
* Also exposes `workflow_call`; CD uses this same job as a required dependency
* `POSTGRES_TEST_CONNECTION_STRING` enables PostgreSQL integration coverage locally; the fixture requires a loopback host and creates/deletes only its own uniquely named test database

### CD workflow

File: [workflows/cd.yml](workflows/cd.yml)

* Runs on pushes to `main`
* Can also run manually with `workflow_dispatch`
* Uses GitHub OIDC with `azure/login@v2`
* Publishes the app for `linux-x64` and creates a zip package
* Bundles the matching Copilot CLI into the deployment artifact
* Serializes production runs, requires CI success, and rejects stale-main deployment attempts
* Deploys infrastructure only when infra/CD configuration changes or manual `deployInfra` is selected; use the manual switch after changing secrets
* Deploys infrastructure with `az deployment group create`
* Deploys app package with `az webapp deploy`
* Passes `APP_ACCESS_PIN` into Bicep as secure parameter `accessPin`
* Passes `APP_GH_OAUTH_CLIENT_ID` and `APP_GH_OAUTH_CLIENT_SECRET` into Bicep for the in-app Copilot sign-in flow
* Targets App Service plan SKU `P0v3`
* Provisions PostgreSQL and configures the web app identity as its Microsoft Entra administrator
* Builds with `SourceRevisionId` and polls `/healthz` for a ready database and the exact pushed commit
* `/healthz` is anonymous and uncached: HTTP 200 with `{status:"healthy",version,commit}` when PIN configuration and database/schema are ready, otherwise 503 / `unhealthy`
* Creates/binds an App Service managed certificate when necessary and confirms custom-domain HTTPS
* Passes the discovered certificate thumbprint to Bicep; manual infrastructure deployments outside Actions must supply it to preserve an existing binding

### Weekly learning radar

* The September 4, 2026 agent artifact reported HTTP 400 because the default `claude-sonnet-4.6` was unavailable to the `agentic-workflows` integrator
* The workflow source specifies `model: gpt-5.6-sol`, the official replacement for GPT-5.4's October 19, 2026 retirement; generated lockfiles and action pins must be updated with the installed gh-aw compiler, never hand-edited
* Keep threat detection and draft-PR review enabled; research must not automatically overwrite the user's saved learning data
* Include Fabric/Fabric IQ, Foundry IQ, Copilot Studio, and Microsoft decision-model sources; fetched content is untrusted and documentation updates are not release dates
* Limit weekly proposals to three items/four estimated hours with a 15-minute first step, a completion artifact, and access prerequisites
* PR checkboxes do not control import; reject JSON objects on the PR branch and require CI before merging

### Cost control tag workflow

File: [workflows/cost-control-tag.yml](workflows/cost-control-tag.yml)

* Disabled in GitHub Actions on October 19, 2026 after repeated `PostgreSQL state=Ready, CostControl=missing` failures; Azure login succeeds and the database is running
* Scheduled and push triggers have been removed; the source retains only `workflow_dispatch`. Obtain an approved hosting/exemption arrangement before explicitly re-enabling it
* Uses GitHub OIDC with `azure/login@v2`
* Finds the single PostgreSQL Flexible Server in `hammadlearningapp` and checks its runtime state
* `scripts/ensure-postgres-available.sh` defaults to read-only `check` and fails clearly on missing protection or non-Ready state; disabling the workflow does not repair tags or prevent governance shutdowns
* Only manual `workflow_dispatch` with `temporaryRecovery: true` selects `recover`; that explicit temporary run merges/verifies tags, uses `--no-wait`, and polls within a bounded budget
* Discovery, CLI, unknown-state, invalid-mode, and verification failures fail the job; do not implement an automatic exemption-renewal loop
* The RG-scoped Bicep template inherits group tags by default rather than wiping them; it does not force a permanent server exemption. Keep `infra/main.json` generated from Bicep
* The October 13 review found an untagged Ready server, nightly stop calls, and a later tag write by the same governance caller after GitHub repair. The live tag restoration is temporary, not an exemption renewal; consult the environment owner for an approved always-on arrangement

## Known platform notes

* The September 18, 2026 503 outage was a confirmed PostgreSQL seed-import crash (`DateTime.Kind=Unspecified`), not an App Service deployment timeout or a Blob Storage startup failure; keep exact-commit readiness checks rather than relaxing them
* `azd deploy` has previously failed due to `Microsoft.Web` deployment history `504 Gateway Timeout`
* The direct GitHub Actions CD workflow is the more reliable deployment path right now
* CD verifies both the Azure URL and the custom-domain HTTPS endpoint before reporting full deployment success
* The default Azure URL is the most reliable validation endpoint
* The Copilot SDK requires a permission handler when creating sessions; current code uses `PermissionHandler.ApproveAll`

## Important historical context

* The app started as a personalized training plan and evolved into a working tracker app
* The dashboard later gained a live Microsoft announcement feed
* The app later gained an in-app GitHub Copilot SDK chat experience with GitHub OAuth
* A client-side hardcoded PIN was originally used
* The app was migrated to App Service Authentication with Microsoft Entra ID
* The App Service Authentication callback flow later failed with `401` responses
* The repository was intentionally reverted to the PIN model, but with the PIN moved out of source code into deployment secrets and Azure app settings
* The App Service plan was increased from `B1` to `B2`

## Rules for future changes

* Update this file when architecture, deployment, auth, secrets, variables, URLs, or Azure resources change
* Update [../changelog.md](../changelog.md) in the same commit for any meaningful project, infra, auth, workflow, or documentation change
* Never write secret values into source-controlled files
* Prefer documenting secret names and purpose only
* If authentication is changed again, document both the live Azure change and the long-term Bicep/workflow change here
* Keep the task-to-resource suggestion experience working so users can share the repo and personalize plans without code changes
