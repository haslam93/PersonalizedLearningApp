const { test } = require("node:test");
const assert = require("node:assert/strict");
const { spawn } = require("node:child_process");
const { once } = require("node:events");
const { randomInt } = require("node:crypto");
const { mkdtemp, mkdir, rm, writeFile } = require("node:fs/promises");
const os = require("node:os");
const path = require("node:path");
const net = require("node:net");
const { chromium } = require("playwright");

const project = path.resolve(__dirname, "..", "..", "src", "UpskillTracker");
const artifacts = path.join(__dirname, "test-results");

async function freePort() {
    const server = net.createServer();
    server.listen(0, "127.0.0.1");
    await once(server, "listening");
    const port = server.address().port;
    await new Promise(resolve => server.close(resolve));
    return port;
}

async function waitForApp(url, child) {
    for (let attempt = 0; attempt < 90; attempt++) {
        assert.equal(child.exitCode, null, "The isolated test app exited during startup.");
        try {
            const response = await fetch(`${url}/healthz`, { signal: AbortSignal.timeout(2000) });
            if (response.ok) return;
        } catch (error) {
            if (!(error instanceof TypeError) && error.name !== "TimeoutError") throw error;
        }
        await new Promise(resolve => setTimeout(resolve, 500));
    }
    throw new Error("The isolated app did not become ready.");
}

async function noHorizontalOverflow(page) {
    const sizes = await page.evaluate(() => ({
        content: document.documentElement.scrollWidth,
        viewport: document.documentElement.clientWidth
    }));
    assert.ok(sizes.content <= sizes.viewport + 1, `Horizontal overflow: ${JSON.stringify(sizes)}`);
}

async function dashboard(page) {
    await page.getByRole("heading", { name: "Your learning week" }).waitFor();
    await page.locator(".topic-row").first().waitFor();
}

test("protected, persistent, accessible learning journeys", { timeout: 240000 }, async t => {
    const temp = await mkdtemp(path.join(os.tmpdir(), "learning-portal-browser-"));
    await mkdir(artifacts, { recursive: true });
    const pin = randomInt(100000, 1000000).toString();
    const port = await freePort();
    const url = `http://127.0.0.1:${port}`;
    const child = spawn("dotnet", [path.join(project, "bin", "Release", "net8.0", "UpskillTracker.dll")], {
        cwd: project,
        windowsHide: true,
        env: {
            ...process.env,
            ASPNETCORE_ENVIRONMENT: "Development",
            ASPNETCORE_URLS: url,
            AccessPin: pin,
            Storage__Provider: "Sqlite",
            Storage__ConnectionString: `Data Source=${path.join(temp, "learning.db")}`,
            Storage__EnableLegacySqliteImport: "false",
            Storage__KeyBlobUri: "",
            Storage__UseManagedIdentity: "false",
            GitHubOAuth__ClientId: "",
            GitHubOAuth__ClientSecret: "",
            YouTube__ApiKey: "",
            APPLICATIONINSIGHTS_CONNECTION_STRING: "",
            ApplicationInsights__ConnectionString: ""
        },
        stdio: ["ignore", "pipe", "pipe"]
    });
    let serverLog = "";
    child.stdout.on("data", chunk => { serverLog += chunk; });
    child.stderr.on("data", chunk => { serverLog += chunk; });
    let browser;
    try {
        await waitForApp(url, child);
        browser = await chromium.launch({
            headless: true,
            ...(process.env.PLAYWRIGHT_CHANNEL ? { channel: process.env.PLAYWRIGHT_CHANNEL } : {})
        });
        const context = await browser.newContext({
            viewport: { width: 1440, height: 1100 },
            colorScheme: "light",
            locale: "en-US",
            timezoneId: "America/Toronto"
        });
        const page = await context.newPage();
        page.setDefaultTimeout(20000);
        const browserErrors = [];
        page.on("pageerror", error => browserErrors.push(error.message));
        page.on("console", message => {
            if (message.type() === "error" && /unhandled exception/i.test(message.text())) browserErrors.push(message.text());
        });

        await t.test("a browser flag cannot bypass the PIN", async () => {
            await page.goto(url);
            await page.locator("input[type=password]").waitFor();
            await page.evaluate(() => sessionStorage.setItem("upskilltracker.pin-unlocked", "True"));
            await page.reload();
            await page.locator("input[type=password]").waitFor();
            assert.equal(await page.locator("#studio-title").count(), 0);
            await page.screenshot({ path: path.join(artifacts, "pin-desktop.png") });
        });

        await page.locator("input[type=password]").fill(pin);
        await page.getByRole("button", { name: /Unlock/ }).click();
        await dashboard(page);

        await t.test("desktop layout gives usable learning visuals and session budgets", async () => {
            await noHorizontalOverflow(page);
            await page.getByRole("button", { name: "15 min", exact: true }).click();
            await page.locator('.studio-segmented button[aria-pressed="true"]').filter({ hasText: "15 min" }).waitFor();
            assert.match(await page.locator(".session-path").innerText(), /Learn\s+5 min/);
            assert.match(await page.locator(".session-path").innerText(), /Apply\s+7 min/);
            assert.match(await page.locator(".session-path").innerText(), /Recall\s+3 min/);
            await page.getByRole("button", { name: "30 min", exact: true }).click();
            const row = await page.locator(".topic-row").first().boundingBox();
            const track = await page.locator(".topic-track").first().boundingBox();
            assert.ok(track.width >= row.width * 0.9, "Topic progress should use the available card width.");
            await page.screenshot({ path: path.join(artifacts, "dashboard-desktop.png") });
        });

        await t.test("the agenda previews a session without starting it and links to the filtered plan", async () => {
            const agenda = page.locator("#study-agenda");
            const more = agenda.locator(".agenda-expand");
            if (await more.isVisible()) {
                await more.click();
                await agenda.locator('.agenda-expand[aria-expanded="true"]').waitFor();
                assert.ok(await agenda.locator(".agenda-item").count() > 6);
            }
            const titles = await agenda.locator(".agenda-topic strong").allTextContents();
            assert.ok(titles.length > 1);
            await agenda.locator(".agenda-item").nth(1).press("Enter");
            await page.locator("#focus-title").filter({ hasText: titles[1] }).waitFor();
            assert.match(await page.locator(".focus-context").innerText(), /0% recorded progress/);
            assert.equal(await page.locator(".focus-session [role=status]").count(), 0);
            const urgent = (await page.locator("#agenda-title").innerText()).includes("Urgent reviews");
            if (urgent) {
                await page.locator(".action-brief").getByText("First 15 minutes").waitFor();
                assert.match(await page.locator(".session-resources a").first().getAttribute("href"), /^https:\/\//);
            }
            await agenda.getByRole("link").click();
            await page.waitForURL(/view=plan/);
            assert.equal(new URL(page.url()).searchParams.get("focus"), urgent ? "urgent" : null);
            await page.reload();
            const cards = page.locator(".planner-item-card");
            await cards.first().waitFor();
            if (urgent) {
                const results = await cards.allTextContents();
                assert.ok(results.every(text => text.includes("Urgent review")));
                assert.ok(titles.every(title => results.some(text => text.includes(title))));
                assert.ok(results.every(text => text.includes("Not started")));
                const search = await page.getByLabel("Search training items", { exact: true }).boundingBox();
                assert.ok(search.width > 120, "The search field must not be squeezed by the filters.");
            }
            await page.screenshot({ path: path.join(artifacts, "plan-desktop.png") });
            await page.getByRole("tab", { name: "Timeline", exact: true }).click();
            await page.locator("time.milestone-date").first().waitFor();
            assert.equal(new URL(page.url()).searchParams.get("focus"), null);
            const count = await page.locator("time.milestone-date").count();
            await page.getByLabel("Include optional work").check();
            await page.waitForFunction(before => document.querySelectorAll("time.milestone-date").length > before, count);
            await page.getByRole("tab", { name: "Dashboard", exact: true }).click();
            await dashboard(page);
        });

        await t.test("guided labs are bookmarkable and the code examples copy as plain text", async () => {
            await page.locator(".guided-labs-link").click();
            await page.waitForURL(/view=plan&focus=labs/);
            await page.reload();
            const cards = page.locator(".planner-item-card");
            await cards.first().waitFor();
            assert.ok(await cards.count() >= 7);
            assert.equal(await cards.locator(".lab-guide").count(), await cards.count());
            const verifier = cards.filter({ hasText: "Jev 1.16" }).locator(".lab-guide");
            await verifier.locator("summary").press("Enter");
            await verifier.locator(".lab-question").waitFor();
            assert.match(await verifier.innerText(), /Microsoft-Decision-1\.1/);
            assert.match(await verifier.locator("pre").first().innerText(), /const drafts/);
            const lab = cards.filter({ hasText: "Fabric Eventhouse" }).first().locator(".lab-guide");
            await lab.locator("summary").press("Enter");
            await lab.locator(".lab-question").waitFor();
            assert.match(await lab.locator("pre").first().innerText(), /datatable/);
            await page.evaluate(() => Object.defineProperty(navigator, "clipboard", {
                configurable: true, value: { writeText: async text => { window.testCopiedExample = text; } }
            }));
            await lab.getByRole("button", { name: /^Copy example/ }).first().click();
            await page.waitForFunction(() => typeof window.testCopiedExample === "string");
            assert.equal(await page.evaluate(() => window.testCopiedExample), await lab.locator("code").first().textContent());
            await noHorizontalOverflow(page);
            await page.getByRole("tab", { name: "Dashboard", exact: true }).click();
            await dashboard(page);
            assert.equal(new URL(page.url()).searchParams.get("focus"), null);
        });

        await t.test("topic map opens an exact plan filter and browser back works", async () => {
            const topic = (await page.locator(".topic-row-title strong").first().innerText()).trim();
            await page.locator(".topic-row").first().click();
            await page.waitForURL(/view=plan/);
            await page.locator(".planner-item-card").first().waitFor();
            const domains = await page.locator(".planner-item-domain").allTextContents();
            assert.ok(domains.length > 0);
            assert.ok(domains.every(domain => domain.trim().startsWith(`${topic} `)), JSON.stringify(domains));
            await page.goBack();
            await dashboard(page);
        });

        await t.test("product catch-up hands a small step to the dashboard without inventing progress", async () => {
            await page.getByRole("button", { name: "15 min", exact: true }).click();
            await page.getByRole("tab", { name: "Products", exact: true }).click();
            await page.waitForURL(/view=products/);
            const card = page.locator('[data-product="github"]');
            await card.getByRole("button", { name: "Choose this step", exact: true }).waitFor();
            assert.equal(await page.locator(".product-card").count(), 10);
            await noHorizontalOverflow(page);
            const title = (await card.locator(".product-next").innerText()).replace("Next learning step:", "").trim();
            await page.evaluate(() => Object.defineProperty(navigator, "clipboard", {
                configurable: true, value: { writeText: async text => { window.testCopiedText = text; } }
            }));
            await card.getByRole("button", { name: "Copy lab brief", exact: true }).click();
            await page.waitForFunction(() => typeof window.testCopiedText === "string");
            assert.match(await page.evaluate(() => window.testCopiedText), /GitHub - 15-minute learning start/);
            await page.waitForFunction(() => [...document.querySelectorAll("#product-updates button")]
                .some(button => button.textContent.trim() === "Refresh updates" && !button.disabled));
            assert.doesNotMatch(await page.locator(".product-grid").innerText(), /Checking updates/);
            await page.screenshot({ path: path.join(artifacts, "products-desktop.png"), fullPage: true });
            await card.getByRole("button", { name: "Choose this step", exact: true }).click();
            await dashboard(page);
            assert.equal((await page.locator("#focus-title").innerText()).trim(), title);
            const before = await page.locator(".focus-context").innerText();
            await page.getByRole("button", { name: /^(Start|Continue) a 15-minute session$/ }).click();
            await page.locator(".focus-session [role=status]").filter({ hasText: "Session started." }).waitFor();
            const after = await page.locator(".focus-context").innerText();
            assert.equal(after.match(/\d+% recorded progress/)[0], before.match(/\d+% recorded progress/)[0]);
            assert.match(await page.locator(".focus-session [role=status]").innerText(), /does not add progress/);
            await page.getByRole("button", { name: "Open learning history", exact: true }).click();
            await page.waitForURL(/view=history/);
            await page.locator(".history-intro-card").waitFor();
            await page.goBack();
            await dashboard(page);
        });

        await t.test("overflowed workspace tabs stay reachable with keyboard activation", async () => {
            await page.setViewportSize({ width: 1100, height: 1100 });
            await page.getByRole("tab", { name: "Notes", exact: true }).press("Enter");
            await page.getByLabel("Search notes", { exact: true }).waitFor();
            await page.getByRole("tab", { name: "Dashboard", exact: true }).press("Enter");
            await dashboard(page);
            await page.setViewportSize({ width: 1440, height: 1100 });
        });

        await t.test("recall reveals saved context and persists a scheduled reflection", async () => {
            const recall = page.locator("#recall-practice");
            await recall.getByLabel("Your explanation, from memory", { exact: true }).fill("An agent can plan work and call tools, but needs explicit permission boundaries, reproducible evaluations, and human review before consequential actions.");
            await page.getByRole("tab", { name: "Notes", exact: true }).click();
            await page.getByLabel("Search notes", { exact: true }).waitFor();
            await page.getByRole("tab", { name: "Dashboard", exact: true }).press("Enter");
            await dashboard(page);
            assert.match(await recall.getByLabel("Your explanation, from memory", { exact: true }).inputValue(), /explicit permission boundaries/);
            assert.equal(await page.locator("#recall-reference").count(), 0);
            await recall.getByRole("button", { name: "Reveal saved context", exact: true }).click();
            await page.locator("#recall-reference").waitFor();
            await recall.getByRole("button", { name: /I can explain it/ }).click();
            await recall.getByLabel("One thing to try or clarify next (optional)", { exact: true }).fill("Build an agent with read-only tools, then test a denied write and record the result.");
            const label = await recall.locator(".recall-confidence button strong").first().boundingBox();
            const interval = await recall.locator(".recall-confidence button span").first().boundingBox();
            assert.ok(interval.y >= label.y + label.height, "Confidence and review interval must be separate readable lines.");
            await recall.getByText("How did that feel?", { exact: true }).click();
            await recall.locator("button:not([disabled])").filter({ hasText: "Save reflection & schedule review" }).waitFor();
            await recall.screenshot({ path: path.join(artifacts, "active-recall.png") });
            await recall.getByRole("button", { name: "Save reflection & schedule review", exact: true }).click();
            await recall.locator('[role="status"]').filter({ hasText: "Reflection saved to Notes and History" }).waitFor();
            await page.getByRole("tab", { name: "Notes", exact: true }).click();
            await page.waitForURL(/view=notes/);
            await page.getByLabel("Search notes", { exact: true }).fill("explicit permission boundaries");
            await page.locator(".note-card").filter({ hasText: "explicit permission boundaries" }).waitFor();
            await page.reload();
            await page.locator(".note-card").filter({ hasText: "explicit permission boundaries" }).waitFor();
            assert.match(page.url(), /view=notes/);
        });

        await t.test("destructive note actions can be cancelled", async () => {
            const note = page.locator(".note-card").filter({ hasText: "explicit permission boundaries" });
            await note.getByRole("button", { name: "Edit", exact: true }).click();
            await page.getByRole("button", { name: "Delete", exact: true }).click();
            await page.getByRole("button", { name: "Keep note", exact: true }).click();
            await note.waitFor();
        });

        await t.test("the private OneNote shortcut persists and copying never calls Graph", async () => {
            const cloudRequests = [];
            const inspect = request => {
                if (/graph\.microsoft\.com|example\.sharepoint\.com/.test(request.url())) cloudRequests.push(request.url());
            };
            page.on("request", inspect);
            const notebookUrl = "https://example.sharepoint.com/personal/learner/learning.one?web=1";
            await page.getByText("Set your OneNote web link", { exact: true }).click();
            await page.getByLabel("OneNote notebook or Learning page web link", { exact: true }).fill(notebookUrl);
            await page.getByRole("button", { name: "Save notebook link", exact: true }).click();
            await page.getByRole("link", { name: "Open learning notebook", exact: true }).waitFor();
            await page.reload();
            const link = page.getByRole("link", { name: "Open learning notebook", exact: true });
            await link.waitFor();
            assert.equal(await link.getAttribute("href"), notebookUrl);
            await page.getByLabel("Search notes", { exact: true }).fill("explicit permission boundaries");
            await page.waitForFunction(() => document.querySelectorAll(".notes-library-card .note-card").length === 1);
            const note = page.locator(".note-card").filter({ hasText: "explicit permission boundaries" });
            await page.evaluate(() => Object.defineProperty(navigator, "clipboard", {
                configurable: true, value: { writeText: async text => { window.testCopiedText = text; } }
            }));
            await note.getByRole("button", { name: "Copy for OneNote", exact: true }).click();
            await page.waitForFunction(() => typeof window.testCopiedText === "string");
            const copied = await page.evaluate(() => window.testCopiedText);
            assert.match(copied, /explicit permission boundaries/);
            assert.match(copied, /Source: http:\/\/127\.0\.0\.1:\d+\/\?view=notes/);
            await page.evaluate(() => Object.defineProperty(navigator, "clipboard", {
                configurable: true, value: { writeText: async () => { throw new Error("Clipboard denied by test"); } }
            }));
            await note.getByRole("button", { name: "Copy for OneNote", exact: true }).click();
            const fallback = page.getByLabel("Note text to copy", { exact: true });
            await fallback.waitFor();
            assert.match(await fallback.inputValue(), /explicit permission boundaries/);
            assert.deepEqual(cloudRequests, []);
            page.off("request", inspect);
        });

        await t.test("announcement tracking sends the real antiforgery token", async () => {
            const result = await page.evaluate(async () => {
                const originalOpen = window.open;
                const opened = [];
                window.open = url => { opened.push(url); return null; };
                try {
                    const tracked = await window.upskillTracker.openAnnouncement({
                        url: "https://example.invalid/browser-announcement",
                        title: "Browser announcement transport proof",
                        summary: "A local integration fixture, not an external request.",
                        source: "Browser tests",
                        topic: "Learning",
                        stream: "MicrosoftOfficial"
                    });
                    return { tracked, opened };
                } finally {
                    window.open = originalOpen;
                }
            });
            assert.equal(result.tracked, true);
            assert.deepEqual(result.opened, ["https://example.invalid/browser-announcement"]);
            const rejected = await context.request.post(`${url}/api/announcements/opened`, {
                data: { url: "https://example.invalid/missing-token", title: "Must not be saved" }
            });
            assert.equal(rejected.status(), 400);
        });

        await t.test("light and dark themes persist and keyboard focus is visible", async () => {
            await page.getByRole("button", { name: "Toggle light and dark theme", exact: true }).click();
            assert.equal(await page.locator("html").getAttribute("data-theme"), "dark");
            await page.reload();
            await page.locator(".note-card").first().waitFor();
            assert.equal(await page.locator("html").getAttribute("data-theme"), "dark");
            await page.goto(url);
            await dashboard(page);
            await page.screenshot({ path: path.join(artifacts, "dashboard-dark.png") });
            await page.getByRole("button", { name: "Toggle light and dark theme", exact: true }).focus();
            await page.keyboard.press("Tab");
            const focus = await page.evaluate(() => getComputedStyle(document.activeElement).outlineStyle);
            assert.notEqual(focus, "none");
        });

        await t.test("progress and completion persist on the dashboard without a trip to Plan", async () => {
            const focus = page.locator(".focus-session");
            const title = (await focus.locator("#focus-title").innerText()).trim();
            await focus.getByRole("button", { name: /^Progress options/ }).press("Enter");
            await focus.getByRole("button", { name: "Set progress to 50%" }).click();
            await focus.locator(".focus-context").filter({ hasText: "50% recorded progress" }).waitFor();
            await page.reload();
            await dashboard(page);
            await page.locator(".agenda-item").filter({ hasText: title }).click();
            await focus.locator(".focus-context").filter({ hasText: "50% recorded progress" }).waitFor();
            await focus.getByRole("button", { name: /^Progress options/ }).click();
            assert.equal(await focus.getByRole("button", { name: "Set progress to 25%" }).count(), 0);
            await focus.getByRole("button", { name: `Mark complete: ${title}`, exact: true }).click();
            await page.locator(".agenda-topic").filter({ hasText: title }).waitFor({ state: "detached" });
            assert.notEqual((await focus.locator("#focus-title").innerText()).trim(), title);
            assert.equal(new URL(page.url()).searchParams.get("view"), null);
            await page.reload();
            await dashboard(page);
            assert.equal(await page.locator(".agenda-topic").filter({ hasText: title }).count(), 0);
            await page.locator(".dashboard-history-event").filter({ hasText: title }).first().waitFor();

            const row = page.locator("#study-agenda li").nth(1);
            const next = await row.locator(".agenda-topic strong").innerText();
            await row.getByRole("button", { name: /^Mark complete:/ }).click();
            await page.locator(".agenda-topic").filter({ hasText: next }).waitFor({ state: "detached" });
            assert.equal(new URL(page.url()).searchParams.get("view"), null);
        });

        await t.test("an inline update keeps an unrelated Plan draft and blocked work resumes at the same percentage", async () => {
            await page.locator(".guided-labs-link").click();
            const cards = page.locator(".planner-item-card");
            const lab = cards.filter({ hasText: "one APIM contract" });
            await cards.filter({ hasText: "invoice accuracy" }).getByRole("button", { name: "Update", exact: true }).click();
            const editor = page.locator(".editor-card");
            await editor.getByText("Edit training item", { exact: true }).waitFor();
            const draft = editor.getByLabel("Category", { exact: true });
            assert.equal(await draft.inputValue(), "Content Understanding");
            await draft.fill("My unsaved trial notes");
            await draft.press("Tab");
            const options = lab.getByRole("button", { name: /^Progress options/ });
            await options.click();
            await lab.getByRole("button", { name: "Set progress to 25%" }).click();
            await lab.locator(".planner-item-progress").filter({ hasText: "25%" }).waitFor();
            await options.click();
            await lab.getByRole("button", { name: "Mark blocked" }).click();
            await lab.locator(".planner-item-footer").getByText("Blocked", { exact: true }).waitFor();
            assert.equal(await draft.inputValue(), "My unsaved trial notes");
            await page.reload();
            await options.click();
            await lab.getByRole("button", { name: "Resume", exact: true }).click();
            await lab.locator(".planner-item-footer").getByText("In progress", { exact: true }).waitFor();
            assert.match(await lab.locator(".planner-item-progress").innerText(), /25%/);
        });

        await t.test("mobile lab guides and announcement filters work without relying on a live RSS result", async () => {
            await page.setViewportSize({ width: 390, height: 844 });
            const guide = page.locator(".planner-item-card").filter({ hasText: "invoice accuracy" }).locator(".lab-guide");
            await guide.locator("summary").click();
            await guide.getByText("Setup:", { exact: true }).waitFor();
            await guide.locator("pre").first().scrollIntoViewIfNeeded();
            assert.match(await guide.locator("pre").first().innerText(), /Invoice total/);
            await noHorizontalOverflow(page);
            await page.locator(".mud-snackbar").first().waitFor({ state: "hidden" });
            await page.screenshot({ path: path.join(artifacts, "lab-mobile-dark.png") });
            await page.goto(url);
            await dashboard(page);
            const panel = page.locator(".announcement-panel");
            const high = panel.getByRole("checkbox", { name: "High impact only" });
            const seen = panel.getByRole("checkbox", { name: "Include seen" });
            assert.equal(await seen.isChecked(), false);
            await high.check();
            await seen.check();
            await panel.getByRole("button", { name: "Industry", exact: true }).click();
            await panel.locator('button[aria-pressed="true"]').filter({ hasText: "Industry" }).waitFor();
            assert.equal(await high.isChecked(), true);
            assert.equal(await seen.isChecked(), true);
            assert.equal(await panel.locator(".announcement-card:not(:has(.announcement-impact))").count(), 0);
            await noHorizontalOverflow(page);
            await high.uncheck();
            await panel.getByRole("button", { name: "Microsoft updates", exact: true }).click();
            await panel.locator('button[aria-pressed="true"]').filter({ hasText: "Microsoft updates" }).waitFor();
            await panel.locator(".announcement-toolbar").scrollIntoViewIfNeeded();
            await page.screenshot({ path: path.join(artifacts, "feed-mobile-dark.png") });
        });

        await t.test("all tabs survive at mobile width without page overflow", async () => {
            await page.setViewportSize({ width: 390, height: 844 });
            const views = [
                ["dashboard", ".learning-studio"],
                ["products", ".products-intro-card"],
                ["plan", ".planner-item-card"],
                ["certifications", ".certification-intro-card"],
                ["timeline", ".timeline-intro-card"],
                ["history", ".history-intro-card"],
                ["tools", ".tools-intro-card"],
                ["resources", ".resources-intro-card"],
                ["videos", ".video-canvas-header"],
                ["notes", ".notes-intro-card"],
                ["copilot", ".copilot-intro-card"]
            ];
            for (const [view, selector] of views) {
                await page.goto(`${url}/?view=${view}`);
                await page.locator(selector).first().waitFor();
                await noHorizontalOverflow(page);
                assert.equal(new URL(page.url()).searchParams.get("view"), view);
                assert.equal(await page.locator("#blazor-error-ui").isVisible(), false, `${view} crashed`);
                if (view === "products") await page.screenshot({ path: path.join(artifacts, "products-mobile.png"), fullPage: true });
            }
            await page.goto(`${url}/?clawpilotTheme=light`);
            await dashboard(page);
            await page.screenshot({ path: path.join(artifacts, "dashboard-mobile.png") });
            await page.locator("#study-agenda").screenshot({ path: path.join(artifacts, "agenda-mobile.png") });
        });

        await t.test("mobile rotation during a slow lock keeps the circuit alive until unload", async () => {
            await page.route(`${url}/auth/pin/logout`, async route => {
                await Promise.all([
                    page.setViewportSize({ width: 844, height: 390 }),
                    new Promise(resolve => setTimeout(resolve, 350)).then(() => route.continue())
                ]);
            }, { times: 1 });
            await page.getByRole("button", { name: "Lock portal", exact: true }).click();
            await page.locator("input[type=password]").waitFor();
            await page.setViewportSize({ width: 390, height: 844 });
            await page.locator("input[type=password]").fill(pin);
            await page.getByRole("button", { name: /Unlock/ }).click();
            await dashboard(page);
        });

        await t.test("locking the portal rejects subsequent writes and reloads", async () => {
            await page.getByRole("button", { name: "Lock portal", exact: true }).click();
            await page.locator("input[type=password]").waitFor();
            const rejected = await context.request.post(`${url}/api/announcements/opened`, {
                data: { url: "https://example.invalid/locked", title: "Must not be saved" }
            });
            assert.equal(rejected.status(), 401);
            await page.goto(`${url}/?view=notes`);
            await page.locator("input[type=password]").waitFor();
            assert.equal(await page.locator(".notes-library-card").count(), 0);
            await page.goto(`${url}/auth/pin?clawpilotTheme=dark`);
            await page.locator("input[type=password]").waitFor();
            assert.equal(await page.locator("html").getAttribute("data-theme"), "dark");
            assert.equal(await page.locator("input[type=password]").evaluate(input => getComputedStyle(input).backgroundColor), "rgb(28, 44, 64)");
            await page.screenshot({ path: path.join(artifacts, "pin-mobile-dark.png"), fullPage: true });
        });

        assert.deepEqual(browserErrors, [], "No unhandled browser or Blazor exceptions.");
    } finally {
        if (browser) await browser.close();
        if (child.exitCode === null) {
            const exited = once(child, "exit");
            child.kill();
            await exited;
        }
        await writeFile(path.join(artifacts, "app.log"), serverLog.replaceAll(pin, "[test PIN]"));
        await rm(temp, { recursive: true, force: true, maxRetries: 10, retryDelay: 100 });
    }
    assert.ok(!serverLog.includes("fail: Microsoft.AspNetCore.Components.Server.Circuits.RemoteNavigationManager"),
        "Reloading or locking must not navigate from a disconnected circuit. See app.log.");
});
