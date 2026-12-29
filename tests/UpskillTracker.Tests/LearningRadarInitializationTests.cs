using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UpskillTracker.Data;
using UpskillTracker.Models;
using UpskillTracker.Services;

namespace UpskillTracker.Tests;

public sealed class LearningRadarInitializationTests
{
    [Theory]
    [InlineData("en-US")]
    [InlineData("ar-SA")]
    public async Task Radar_upgrade_preserves_calendar_dates_and_existing_work_in_any_culture(string culture)
    {
        await using var app = new PortalApplicationFactory();
        await VerifyRadarUpgradeAsync(app, culture);
    }

    [PostgresFact]
    public async Task Postgres_starts_and_imports_new_radar_items_after_the_initial_plan_refresh()
    {
        var connectionString = Assert.IsType<string>(
            Environment.GetEnvironmentVariable(PostgresFactAttribute.ConnectionStringVariable));
        await using var app = new PortalApplicationFactory(postgresConnectionString: connectionString);
        await VerifyRadarUpgradeAsync(app, "en-US");
    }

    [Fact]
    public async Task New_plan_starts_with_a_four_hour_review_week_and_no_missed_seeds()
    {
        await using var app = new PortalApplicationFactory();
        await using var db = await app.OpenDatabaseAsync();
        var today = new DateTime(2026, 12, 28, 0, 0, 0, DateTimeKind.Utc);
        var active = (await db.TrainingItems.ToListAsync()).Where(TrainingPlanPrioritizer.IsActionable).ToList();
        Assert.All(active, item => Assert.True(item.TargetDate > today, item.Title));
        var firstWeek = TrainingPlanPrioritizer.OrderForFocus(active, today)
            .Where(item => item.TargetDate <= today.AddDays(7)).ToList();
        Assert.Equal(6, firstWeek.Count);
        Assert.Equal(4m, firstWeek.Sum(item => item.EstimatedHours));
        Assert.Contains("who pays", firstWeek[0].Title);
        var resources = await db.Resources.ToListAsync();
        Assert.All(firstWeek, item =>
        {
            Assert.True(TrainingPlanPrioritizer.IsUrgentReview(item, today));
            Assert.NotNull(LearningInsightsBuilder.ReadBrief(item.Notes));
            Assert.Contains($"Link: {TaskResourceMatcher.GetMatches(item, resources, 1).Single().Url}", item.Notes);
        });
    }

    private static async Task VerifyRadarUpgradeAsync(PortalApplicationFactory app, string culture)
    {
        var environment = app.Services.GetRequiredService<IWebHostEnvironment>();
        var seedPath = Path.Combine(environment.ContentRootPath, "Data", "SeedData", "learning-radar.json");
        await using var seedFile = File.OpenRead(seedPath);
        using var document = await JsonDocument.ParseAsync(seedFile);
        var entries = document.RootElement.GetProperty("items");
        var entry = entries[entries.GetArrayLength() - 1];
        var title = Assert.IsType<string>(entry.GetProperty("title").GetString());
        var expectedDate = DateOnly.ParseExact(
            Assert.IsType<string>(entry.GetProperty("targetDate").GetString()),
            "yyyy-MM-dd", CultureInfo.InvariantCulture).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var sourceUrl = new Uri(Assert.IsType<string>(entry.GetProperty("link").GetString())).AbsoluteUri;
        var personalItem = new TrainingItem
        {
            Title = "Local-only custom learning plan",
            Domain = "Testing",
            TargetDate = new DateTime(2026, 9, 3, 0, 0, 0, DateTimeKind.Utc),
            Status = TrackerStatus.InProgress,
            ProgressPercent = 45,
            Notes = "Keep my own notes",
            Evidence = "Keep my existing evidence"
        };
        int expectedCount;
        var oldDate = personalItem.TargetDate;
        var customDate = oldDate.AddYears(2);
        const string holidayReview = "Explore Copilot Code Review with Agent Skills and MCP (GA)";
        var holiday = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var oldRadar = entries[0].GetProperty("title").GetString()!;
        var expectedRadarDate = DateOnly.ParseExact(entries[0].GetProperty("targetDate").GetString()!,
            "yyyy-MM-dd", CultureInfo.InvariantCulture).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        await using (var db = await app.OpenDatabaseAsync())
        {
            Assert.True(await db.AppMetadataEntries.AnyAsync(
                metadata => metadata.Key == "fabric-opentext-events-priorities-v2"));
            // Simulate the previous release, including both old seeds and personal edits.
            db.AppMetadataEntries.Remove(await db.AppMetadataEntries.SingleAsync(
                metadata => metadata.Key == "return-schedule-2026-12-v1"));
            var step = await db.TrainingItems.SingleAsync(item => item.Title.StartsWith("Fabric sprint 1:"));
            step.Lane = LearningLane.RapidRamp;
            step.TargetDate = oldDate;
            step.Status = TrackerStatus.InProgress;
            step.ProgressPercent = 45;
            step.Notes = "Keep my own notes";
            step.Evidence = "Keep my existing evidence";
            var completed = await db.TrainingItems.SingleAsync(item => item.Title.StartsWith("Fabric sprint 2:"));
            completed.Status = TrackerStatus.Completed;
            completed.CompletedUtc = completed.TargetDate = oldDate;
            var blocked = await db.TrainingItems.SingleAsync(item => item.Title.StartsWith("Fabric sprint 3:"));
            blocked.Status = TrackerStatus.Blocked;
            blocked.TargetDate = oldDate;
            (await db.TrainingItems.SingleAsync(item => item.Title.StartsWith("Fabric sprint 4:"))).TargetDate = customDate;
            (await db.TrainingItems.SingleAsync(item => item.Title == oldRadar)).TargetDate = oldDate;
            (await db.TrainingItems.SingleAsync(item => item.Title == holidayReview)).TargetDate = holiday;
            (await db.TrainingItems.SingleAsync(item => item.Category == "AI-103")).TargetDate = oldDate;
            db.TrainingItems.Remove(await db.TrainingItems.SingleAsync(item => item.Title == title));
            db.Resources.RemoveRange(await db.Resources.Where(resource => resource.Url == sourceUrl).ToListAsync());
            db.TrainingItems.Add(personalItem);
            await db.SaveChangesAsync();
            expectedCount = await db.TrainingItems.CountAsync() + 1;
        }

        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            await DatabaseInitializer.InitializeAsync(app.Services);
            await using (var db = await app.OpenDatabaseAsync())
            {
                var step = await db.TrainingItems.SingleAsync(item => item.Title.StartsWith("Fabric sprint 1:"));
                Assert.Equal(2027, step.TargetDate.Year);
                Assert.Equal(LearningLane.Core, step.Lane);
                Assert.Equal(TrackerStatus.InProgress, step.Status);
                Assert.Equal(45, step.ProgressPercent);
                Assert.Equal(personalItem.Notes, step.Notes);
                Assert.Equal(personalItem.Evidence, step.Evidence);
                Assert.Equal(expectedRadarDate, (await db.TrainingItems.SingleAsync(item => item.Title == oldRadar)).TargetDate);
                Assert.True((await db.TrainingItems.SingleAsync(item => item.Title == holidayReview)).TargetDate > holiday.AddDays(3));
                var completed = await db.TrainingItems.SingleAsync(item => item.Title.StartsWith("Fabric sprint 2:"));
                Assert.Equal(oldDate, completed.TargetDate);
                Assert.Equal(oldDate, completed.CompletedUtc);
                Assert.Equal(oldDate, (await db.TrainingItems.SingleAsync(item => item.Title.StartsWith("Fabric sprint 3:"))).TargetDate);
                Assert.Equal(customDate, (await db.TrainingItems.SingleAsync(item => item.Title.StartsWith("Fabric sprint 4:"))).TargetDate);
                Assert.Equal(2027, (await db.TrainingItems.SingleAsync(item => item.Category == "AI-103")).TargetDate.Year);
                step.TargetDate = oldDate;
                await db.SaveChangesAsync();
            }
            await DatabaseInitializer.InitializeAsync(app.Services);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }

        await using (var db = await app.OpenDatabaseAsync())
        {
            Assert.Equal(oldDate, (await db.TrainingItems.SingleAsync(item => item.Title.StartsWith("Fabric sprint 1:"))).TargetDate);
            var imported = await db.TrainingItems.SingleAsync(item => item.Title == title);
            Assert.Equal(expectedDate, imported.TargetDate);
            Assert.Single(await db.Resources.Where(resource => resource.Url == sourceUrl).ToListAsync());
            if (db.Database.IsNpgsql())
            {
                Assert.Equal(DateTimeKind.Utc, imported.TargetDate.Kind);
            }

            Assert.Equal(expectedCount, await db.TrainingItems.CountAsync());
            var preserved = await db.TrainingItems.SingleAsync(item => item.Id == personalItem.Id);
            Assert.Equal(personalItem.TargetDate, preserved.TargetDate);
            Assert.Equal(personalItem.Status, preserved.Status);
            Assert.Equal(personalItem.ProgressPercent, preserved.ProgressPercent);
            Assert.Equal(personalItem.Notes, preserved.Notes);
            Assert.Equal(personalItem.Evidence, preserved.Evidence);
        }

        using var client = app.CreatePortalClient();
        using var health = await client.GetAsync("/healthz");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }
}

public sealed class PostgresFactAttribute : FactAttribute
{
    public const string ConnectionStringVariable = "POSTGRES_TEST_CONNECTION_STRING";

    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionStringVariable)))
        {
            Skip = $"Set {ConnectionStringVariable} to run against a local disposable PostgreSQL server.";
        }
    }
}
