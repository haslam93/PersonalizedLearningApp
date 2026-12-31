---
title: Changelog
description: Chronological record of major product, infrastructure, deployment, authentication, and documentation changes for Hammad's Learning Portal
author: Microsoft
ms.date: 2026-12-31
ms.topic: reference
keywords:
  - changelog
  - blazor
  - azure
  - github actions
  - deployment
estimated_reading_time: 6
---

## 2026-12-31

### Decision-model verification lab

* Added a 90-minute urgent lab for January 5 comparing Jev 1.16 and Microsoft-Decision-1.1 against a template for Fabric dispatch briefs. It includes a runnable offline fixture, an optional live comparison, a US processing and cost exercise, and a customer decision brief.
* Kept the optional June routing lesson and existing study dates intact. The guide does not invoke models or provision resources.

## 2026-12-29

### Guided lab week and card updates

* Added direct completion, progress milestones, blocking and resume on learning cards. Conditional updates protect newer edits and preserve notes, evidence and history.
* Added six guided architecture labs with public references, examples and customer questions. The seven-hour sequence covers real-time Fabric and Foundry, access and reliability, APIM v2, Content Understanding, GitHub AI costs and a Perception tabletop exercise.
* Added a bookmarkable guided-labs filter and an expandable agenda. Moved three untouched review dates once, preserving personal schedules and existing progress. No schema or infrastructure changes.
* Added Microsoft Security and GitHub Changelog feeds, explained high-impact flags and filters for impact and seen status. Simplified feed metadata and learning cards in both themes.

## 2026-12-28

### Return-to-learning week

* Integrated 27 lessons from ten reviewed radar proposals. Added six lessons on .NET support, Copilot model changes, Power BI, Fabric IQ migration, Foundry IQ retrieval and Fabric governance. Corrected stale dates, preview claims and references.
* Scheduled six urgent reviews totaling four hours from December 29 to January 4. Rescheduled missed seeds once, staggered Fabric and AI milestones, and separated conference replay targets from event dates. No runtime or infrastructure change.
* Added a selectable session agenda, first-step and completion briefs, a bookmarkable urgent Plan filter, exact Timeline dates and a switch for optional work. Blocked and completed items no longer appear as recommendations.
* Restyled the portal and PIN screen with Microsoft colors, Segoe UI, illustrated pages, compact navigation and dark mode. Extended import, prioritization and browser coverage.
* Prevented tab teardown from navigating during reloads. Let the page disconnect on unload so a phone rotation during sign-out does not call a disposed circuit. Browser checks cover slow and immediate sign-out as well as server-side navigation failures.
* Versioned portal styles, scripts and illustrations by release so returning browsers do not pair the refreshed layout with cached assets from a previous deployment.

## 2026-10-19

### Disabled recurring cost-control failures

* Confirmed successful Azure OIDC login followed by intentional `PostgreSQL state=Ready, CostControl=missing` failures; the database is running, but the expected governance tag is absent
* Disabled the cost-control workflow in GitHub Actions and removed scheduled/push triggers, retaining manual checks and authorized temporary recovery only after explicit re-enabling
* Kept the fail-closed guard, database state, and Azure tags unchanged rather than silently renewing an exemption; documented the need for an approved hosting arrangement and covered the manual-only trigger configuration

## 2026-10-13

### Reviewed reliability and agentic learning workflows

* Confirmed automated PostgreSQL stop actions and a missing live CostControl tag; restored `CostControl=Ignore` without a restart
* Identified a governance tag write after GitHub repair, so a perpetual renewal loop is not a legitimate availability fix
* Fixed CD's empty-tag default by inheriting group tags and regenerating the compiled template, without forcing perpetual database exemptions
* Replaced the Ready-server green no-op with an hourly, serialized, read-only PostgreSQL state/tag monitor; explicit authorized manual dispatch supports bounded temporary recovery with fake-CLI regression coverage
* Replaced the radar's soon-retired GPT-5.4 model with GitHub's recommended GPT-5.6 Sol replacement and regenerated its lockfile
* Broadened research to Fabric/IQ, Copilot Studio, and decision models; capped weekly additions at three items/four hours, required small starts and completion artifacts, and added schema checks to CI

### Made learning easier to start and catch up

* Added a dedicated Products view with current-feed unread counts, separate Foundry IQ/Fabric IQ views, existing next steps, official references, sandbox shortcuts, and copyable lab briefs
* Added Fabric and Copilot Studio feed coverage; stopped classifying whole mixed blogs as App Service/APIM, dropping older product sources behind a global official-feed cap, or assigning today's date to undated news
* Defaulted to a 15-minute session and added a direct start action without invented progress, automatic completion, duplicate starts, or lost notes/evidence
* Added two optional, 3.5-hour learning items on Jev/Microsoft-Decision-1 and Foundry IQ/Fabric IQ, using verified public documentation and synthetic-data exercises
* Imported exact primary references for new radar items and ranked those links ahead of generic topic matches

### Added a deliberately lightweight OneNote bridge

* Added a private notebook/page shortcut stored in the existing protected Resource library and explicit copy-for-OneNote actions with a visible clipboard-denial fallback
* Kept notebook links out of Copilot's resource context and blocked Copilot edits to notebook shortcuts
* Deferred automatic Graph sync and cross-tenant service integration: neither notebook reads, permission grants, publishing, nor paid provisioning are performed
* Extended .NET regressions and isolated desktop/mobile journeys for product handoff, truthful session starts, notebook persistence, copying, and eleven-tab navigation
* Covered keyboard activation of overflowed workspace tabs so runner font differences do not make a clipped tab's pointer target invalidate the learning journeys

## 2026-09-18

### Fixed production startup and deployment readiness

* Traced the App Service 503 and failing CD readiness check to a PostgreSQL exception while importing new weekly learning-radar items into an existing database
* Parse radar dates using the invariant `yyyy-MM-dd` schema format and store UTC midnight, preserving calendar dates without changing existing learning progress, notes, or evidence
* Added SQLite culture regression checks and real PostgreSQL 16 startup/import coverage, including repeat initialization and preservation of existing work
* Run PostgreSQL coverage in the reusable CI job required by CD; retain the exact-commit readiness gate instead of hiding the startup crash with longer timeouts or unrelated authentication fallbacks

## 2026-09-07

### Made the dashboard a learning workspace

* Replaced repeated overview and urgency panels with a ranked next step, matching resources, a visual Learn / Apply / Recall guide, and adjustable 15-, 30-, and 60-minute session budgets
* Added a topic progress map with direct topic-to-Plan navigation and a browser-local weekly activity chart without streak penalties
* Added active recall against saved plan context, self-assessed 1/3/7-day review scheduling, and durable reflections in the existing Notes and Learning History tables
* Preserved recall drafts while switching tabs and made workspace tabs bookmarkable with browser back/forward support
* Added a shared light/dark theme, keyboard focus indicators, skip navigation, reduced-motion support, and responsive layouts

### Corrected misleading progress and data-loss risks

* Stopped treating opening a video as watching it; opening queues the video and only an explicit completion action records watched-video history
* Corrected remaining sprint effort to account for recorded progress
* Added confirmation before deleting plan items, certifications, resources, notes, or video channels
* Added immediate labeled search, readable multi-line notes, note field length limits, and HTTP(S) validation for saved resource links
* Made the core dashboard independent of external-feed loading and prevented a total feed failure from replacing a successful cached feed or showing a false success message

### Strengthened delivery and learning automation

* Added .NET regression coverage and isolated Playwright learner journeys to the reusable CI workflow; CD now requires it to succeed
* Added serialized deployment, current-main checks, exact-commit database readiness polling, managed-certificate provisioning, and custom-domain HTTPS confirmation
* Confirmed asynchronous Azure certificate issuance during rollout; added named-certificate polling and reuse of pending requests instead of assuming the create response or SSL list is complete
* Made the existing infrastructure-change filter and manual force switch effective, quoted secure deployment parameters, and preserved existing certificate bindings across Actions deployments
* Traced the failed September 4 radar to an unsupported default model in its retained artifact; pinned a supported research model and regenerated the workflow with gh-aw

### Enforced access on the server

* Replaced the forgeable browser unlock flag with an eight-hour HttpOnly cookie backed by a revocable server session
* Added PIN policy enforcement for pages, HTTP writes, OAuth entry points, and events on already-connected Blazor circuits
* Added antiforgery protection, a shared five-attempt-per-minute PIN budget, safe local redirects, and cross-tab locking
* Kept GitHub Copilot identity separate from portal access and added protected native confirmation forms for connecting/disconnecting it
* Updated announcement tracking to send its antiforgery token and only mark a read as saved after the server accepts it
* Added an anonymous, uncached, three-second-bounded readiness probe reporting database/schema readiness and build identity without exposing configuration

## 2026-08-19

### Added the urgent Microsoft Fabric and OpenText ramp

* Replaced the long beginner sequence with a dated 10-business-day sprint from August 20 through September 2 covering Fabric trial setup, Data Factory, OneLake and Delta, PySpark, warehouse and T-SQL, Direct Lake and Power BI, Eventstream and KQL, governance, security, monitoring, Git, deployment pipelines, and a customer-ready capstone
* Standardized on the Microsoft-hosted NYC Taxi open dataset and added official dataset, Fabric training, workload, governance, CI/CD, and DP-600 resources
* Added post-trip checkpoints for OpenText scenario capture, production hardening, content metadata, a DP-600 gap assessment, and a customer architecture review
* Added a one-time conflict-safe database refresh so the new plan reaches existing PostgreSQL and SQLite databases while retaining user progress, notes, evidence, and completed work

### Reprioritized the roadmap and certification plan

* Marked GH-600 GitHub Certified: Agentic AI Developer complete and added its official credential and study-guide links
* Moved AI-103 to October 16, set DP-600 for December 18, deferred Databricks and lower-priority capstones, and spread announcement-radar items into a weekly optional backlog
* Added Microsoft Build 2026 catch-up, GitHub Universe 2026, and Microsoft Ignite 2026 event and follow-up milestones using official dates

### Rebuilt the Plan experience around action

* Added an urgent sprint panel with progress, remaining effort, sequenced daily steps, and a direct next-step action
* Replaced the horizontally constrained plan table with responsive cards that keep due dates, progress, resources, status, and the Update action visible
* Added event-runway views to Plan and Timeline and surfaced Fabric and event counts on the Dashboard

### Cleared learning automation backlog

* Reviewed and merged weekly learning-radar PRs 12 through 17 and 19, removing duplicate orchestration and Foundry publishing entries during merge
* Rescheduled the merged announcement backlog as optional work and clarified the workflow's priority scale, default lane, and semantic duplicate rules
* Closed resolved issues for cost-control automation, Plan responsiveness, the superseded initial radar output, and the recovered workflow-access warning

## 2026-07-16

### Repaired responsive status and history UI

* Rebuilt the workspace overview metrics with stacked semantic text so completion, urgency, and action labels no longer run together
* Made Learning History filters wrap within the viewport, removed redundant hidden day text, and automatically scrolled the heatmap to recent dates on narrow screens
* Added a one-click Mark complete action to certification goals and made status labels human-readable
* Added a Blazor reconnect overlay that automatically reloads tabs whose server circuit was replaced by an Azure deployment

### Turned status summaries into direct navigation

* Made overview, reminder, Dashboard, and Plan summary controls open the relevant at-risk, due-soon, core, in-progress, optional, certification, or individual-item Plan view
* Added an explicit recovery action to the red schedule-pressure card and made the red Recover control itself actionable
* Added a request-token handoff between the Home tabs and Plan so navigation requests apply once without overwriting later manual filters
* Reworked Timeline as a future-facing view with an overdue recovery queue, planned hours by month, workload signals, and direct item actions

### Added durable Learning History

* Added a production-safe `LearningActivities` table with explicit SQLite and PostgreSQL schema creation, indexes, identity handling, a one-time historical backfill, and conflict-safe legacy SQLite history import
* Added conflict-safe activity logging for training starts, progress, completions, certifications, resource and announcement reads, watched videos, reflections, and personal-tool launches
* Added a Learning History tab with proud progress metrics, filters, selected-day details, a month/year story, and an accessible GitHub-style one-year activity calendar
* Added a compact 12-week learning trail to the main Dashboard so recent effort and accomplishments stay visible alongside urgent work
* Converted history dates and calendar groupings to the browser's time zone so activity near UTC midnight stays on the intended local day

### Added a personal learning tools launchpad

* Added a My Tools tab based on the current public directory at [hammadaslam.com/tools-and-demos](https://hammadaslam.com/tools-and-demos/)
* Linked the Azure Integration Hub, Microsoft Foundry Updates Portal, GitHub Enterprise Admin Hub, and GitHub Agentic Workflows Lab
* Records tool launches in Learning History so using self-built learning resources contributes to the activity trail

### Expanded the tracked learning plan

* Added beginner Microsoft Fabric and Azure Databricks learning sequences with official Microsoft Learn, product documentation, tutorials, and hands-on lab resources
* Added practical Fabric lakehouse and Databricks Delta Lake project milestones so the new topics progress from fundamentals into applied work
* Added an AI-103 Azure AI Apps and Agents Developer Associate goal targeting August 31, 2026, including official credential and study-guide links
* Added deduplicating startup inserts so the new plan items and resources reach an existing production PostgreSQL database without overwriting user-managed records

### Added persistent certification planning

* Added a Certifications tab that tracks target dates, progress, status, study notes, and evidence using the existing training-item data model
* Added a curated import catalog for Microsoft AI, Microsoft Fabric, Azure Databricks, Databricks, and GitHub credentials
* Added custom certification-goal creation so credentials outside the curated catalog can be tracked without a code or schema change

### Made deadlines and priorities actionable

* Added shared plan-prioritization rules for overdue, due-soon, active, core, and nice-to-have work
* Updated the Dashboard with schedule-pressure metrics, a core completion rate, and a ranked "Do next" list with direct resource links
* Updated the Plan tab with at-risk, core, active, optional, and certification focus filters plus commitment and attention labels
* Changed reminder warnings so overdue optional backlog no longer obscures urgent core commitments

### Repaired the README and PostgreSQL recovery workflow

* Fixed the malformed README front matter, restored a visible page title, and updated the architecture and deployment documentation for the production PostgreSQL, managed identity, private networking, storage, and `P0v3` configuration
* Reworked [.github/workflows/cost-control-tag.yml](.github/workflows/cost-control-tag.yml) to run daily, leave an already-running PostgreSQL server unchanged, start it when stopped, wait until it is ready, and then apply `CostControl=Ignore` to that server only
* Added explicit failures when the workflow cannot find exactly one PostgreSQL Flexible Server or encounters a terminal or unexpected server state

### Improved the live dashboard on desktop and mobile

* Corrected the workspace summary grammar for a single in-progress learning item
* Limited the initial announcement feed to six items and added show-more/show-fewer controls so the mobile dashboard no longer renders every unread announcement in one extremely long page

## 2026-07-06

### Made the CostControl tag refresh workflow resilient to provisioning conflicts

* Updated [.github/workflows/cost-control-tag.yml](.github/workflows/cost-control-tag.yml) so `az tag update` calls retry with a wait when Azure reports a `Conflict` because a resource is still provisioning (`provisioning state is not Succeeded`)
* Each resource is retried up to 5 times with a 30-second wait between attempts; if it is still provisioning afterward the resource is skipped with a warning instead of failing the whole workflow
* Genuine (non-conflict) tag failures still surface as errors so real problems are not silently swallowed, and a summary reports how many resources were refreshed versus skipped

## 2026-06-25

### Redesigned the Plan tab for easier navigation

* Reworked the Plan tab into a single-column layout: the training items table now spans the full width instead of being squeezed into a narrow side-by-side column, so the trailing Edit action stays on screen without horizontal scrolling
* Moved the "Add training item" form below the table and arranged its fields in a responsive multi-column grid so the whole interface is easier to scan and fill in
* Made the per-row Edit button a filled button that smoothly scrolls down to the editor (via a new `scrollToElement` JS helper) so editing a task's timeline is always reachable
### Added a weekly CostControl tag refresh workflow

* Added [.github/workflows/cost-control-tag.yml](.github/workflows/cost-control-tag.yml), a scheduled workflow that runs every Monday at 06:00 UTC (and on demand via `workflow_dispatch`)
* The workflow signs in with GitHub OIDC and removes then re-adds the `CostControl=Ignore` tag on the `hammadlearningapp` resource group and all of its resources
* Re-applying the tag weekly refreshes its timestamp so the company 2-week cost-control exemption window never expires and the PostgreSQL server is not shut down nightly
* Confirmed the `CostControl=Ignore` tag is already declared in `infra/main.bicep` and applied to every resource on each infrastructure deployment

### Fixed the Plan tab table so tasks can be scrolled and edited

* Fixed a CSS regression where `.surface-card .mud-table-container` used `overflow: hidden`, which clipped the right side of the Plan tab table and removed the horizontal scrollbar
* Restored horizontal scrolling with `overflow-x: auto` so the suggested resource links and the per-row Edit action stay reachable on narrow widths
* Re-enabled editing a task timeline by keeping the Edit button (which opens the target-date picker) accessible for overdue and past-due items

## 2026-03-17

### Repaired and refreshed the dashboard UI

* Fixed the dashboard card layout after a CSS regression caused stat and tracker content to misalign
* Added a dedicated video watch tracker card with queue, seen count, and watch progress summary
* Restored subtle semantic color to dashboard cards with readable tinted surfaces instead of flat white panels

### Updated documentation for the dashboard refresh

* Updated [README.md](README.md) to reflect the current dashboard tracker and card styling approach
* Kept the changelog aligned with the dashboard UI update in the same release

## 2026-03-16

### Added the thought-leader and industry announcement stream

* Extended the dashboard announcement experience so it can switch between Microsoft updates and curated industry posts
* Added stream metadata to the announcement model and feed registry so both streams share one fetch, cache, dedupe, and save-to-resource pipeline
* Added curated industry sources for thought leaders, research, and major AI platform voices, including an HTML-based Anthropic research source path

### Updated shell titles and direct-status copy

* Renamed the visible app shell to Hammad's Learning Portal
* Replaced commentary-style hero and idle-state titles with shorter, more direct headings such as On Track
* Updated the dashboard announcement section copy so it no longer reads as Microsoft-only when the industry stream is selected

### Refreshed core documentation

* Updated [README.md](README.md) to reflect the final app name and the dual-stream announcement model
* Updated [arch.md](arch.md) so the runtime diagram and architecture notes show both Microsoft and industry announcement sources
* Kept the changelog aligned with the implementation changes in the same update

## 2026-03-12

### Modernized the shell and summary experience

* Replaced the hardcoded home hero with a tracker-driven workspace overview
* Replaced the dashboard marketing hero with a live progress summary card
* Removed the fixed date badge from the app bar and simplified reminder copy

### Refreshed repository documentation

* Updated [README.md](README.md) to reflect the live Microsoft announcement feed, GitHub Copilot SDK chat, and current GitHub Actions secret names
* Updated [arch.md](arch.md) with runtime and delivery diagrams for the live feed and Copilot integration
* Updated [./.github/copilot-instruction.md](.github/copilot-instruction.md) so future sessions inherit the current application, deployment, and authentication model

### Added GitHub Copilot SDK chat integration

* Added an in-app Copilot chat tab backed by the official GitHub Copilot SDK for .NET
* Added GitHub OAuth-based sign-in so users can authenticate from inside the app and use their own GitHub-linked Copilot access
* Added runtime model discovery, grounded tracker tools, and deployment settings for GitHub OAuth and Copilot defaults
* Updated Azure deployment files and scripts so GitHub OAuth settings can flow through `azd`, direct App Service deployment, and portal configuration

### Added a live Microsoft announcement feed

* Added a dashboard feed for official Microsoft announcement sources covering Foundry, GitHub Copilot, APIM, App Service, and related Azure updates
* Added dashboard actions to open official posts, mark items as seen, and save useful announcements into the shared resource library
* Kept the first version server-side and memory-cached so the app can avoid browser feed parsing and database schema changes

### Added task-level learning links

* Updated the Plan tab so each training item now shows matching links from the shared resource library
* Updated the Dashboard focus area so active items also expose direct links to relevant resources
* Added Python fundamentals resources so the Python task is directly actionable alongside the existing C# beginner series link

### Improved shared personalization

* Updated seed behavior so new shared resources are added for existing databases without overwriting user content
* Kept the Resources tab as the single place where each user can add, edit, and personalize links for a shared plan

## 2026-03-11

### Added the project memory file

* Added [./.github/copilot-instruction.md](.github/copilot-instruction.md)
* Documented the current architecture, Azure resources, GitHub Actions setup, and maintenance rules
* Recorded the currently configured GitHub Actions secret and variable names without exposing values

### Built the personalized learning tracker

* Created the `UpskillTracker` Blazor Web App for the Azure AI upskilling plan
* Added MudBlazor-based UI for Dashboard, Plan, Timeline, Resources, and Notes
* Added EF Core with SQLite storage and seeded learning-plan data

### Added documentation and architecture artifacts

* Updated [README.md](README.md) with deployment guidance and project overview
* Added [arch.md](arch.md) with Mermaid architecture documentation
* Added a portal screenshot under `docs/images`

### Added and later refined access control

* Added an initial client-side PIN gate
* Replaced the hardcoded PIN approach with configuration-backed PIN access
* Moved the PIN to Azure app settings and GitHub Actions secret `APP_ACCESS_PIN`
* Restored the PIN model after App Service Authentication introduced live callback failures

### Updated Azure hosting and deployment

* Provisioned Azure App Service, Application Insights, and Log Analytics with Bicep
* Added custom hostname support for `skilling.hammadaslam.com`
* Switched GitHub Actions deployment to OIDC-based Azure login
* Updated the CD workflow to deploy infrastructure conditionally before app deployment
* Increased the App Service plan target SKU from `B1` to `B2`

### Troubleshot production issues

* Fixed Linux App Service deployment packaging issues related to zip path format
* Fixed MudBlazor provider placement issues that caused dead tabs in production
* Investigated App Service Authentication callback `401` failures
* Disabled App Service Authentication in Azure CLI to restore app access quickly
* Verified the default production site returned `200` after the live rollback

## Maintenance rule

Whenever a meaningful change is made to the app, infrastructure, authentication,
GitHub configuration, workflows, or documentation, append a new entry to this
file in the same commit.
