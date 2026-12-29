using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using UpskillTracker.Data;
using UpskillTracker.Models;
using UpskillTracker.Services;
using Xunit;

namespace UpskillTracker.Tests;

public sealed class TrackerLearningTests : IAsyncLifetime
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private ContextFactory factory = null!;
    private TrackerService tracker = null!;

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();
        factory = new ContextFactory(new DbContextOptionsBuilder<TrackerDbContext>().UseSqlite(connection).Options);
        await using var db = factory.CreateDbContext();
        await db.Database.EnsureCreatedAsync();
        tracker = new TrackerService(factory, NullLogger<TrackerService>.Instance, new DatabaseAvailabilityState());
    }

    public async Task DisposeAsync() => await connection.DisposeAsync();

    [Theory]
    [InlineData(VideoWatchState.Inbox, VideoWatchState.NeedToWatch)]
    [InlineData(VideoWatchState.Removed, VideoWatchState.NeedToWatch)]
    [InlineData(VideoWatchState.NeedToWatch, VideoWatchState.NeedToWatch)]
    [InlineData(VideoWatchState.Seen, VideoWatchState.Seen)]
    public async Task OpeningAVideoIsNotProofOfWatching(VideoWatchState before, VideoWatchState after)
    {
        var id = await AddVideoAsync(before);
        await tracker.MarkVideoOpenedAsync(id);
        var video = Assert.Single(await tracker.GetVideosAsync());
        Assert.Equal(after, video.WatchState);
        Assert.NotNull(video.LastViewedUtc);
        Assert.Null(video.RemovedUtc);
        Assert.Empty((await tracker.GetLearningHistoryAsync()).Activities);
    }

    [Fact]
    public async Task ExplicitWatchCompletionRecordsOneDailyActivity()
    {
        var id = await AddVideoAsync(VideoWatchState.NeedToWatch);
        await tracker.UpdateVideoWatchStateAsync(id, VideoWatchState.Seen);
        await tracker.UpdateVideoWatchStateAsync(id, VideoWatchState.Seen);

        var activity = Assert.Single((await tracker.GetLearningHistoryAsync()).Activities);
        Assert.Equal(LearningActivityType.VideoWatched, activity.Type);
        Assert.Equal(id, activity.SourceId);
    }

    [Fact]
    public async Task RecallPersistsInNotesAndHistoryWithoutChangingPlanProgress()
    {
        var item = new TrainingItem { Title = "Explain OneLake", Domain = "Fabric", Status = TrackerStatus.InProgress, ProgressPercent = 40 };
        await tracker.SaveTrainingItemAsync(item);
        var note = LearningInsightsBuilder.CreateReflection(item, "OneLake is the logical data lake.", "Try a shortcut.", RecallConfidence.Explain);
        await tracker.SaveNoteAsync(note);

        var saved = Assert.Single(await tracker.GetNotesAsync());
        Assert.Contains("OneLake is the logical data lake.", saved.Content);
        Assert.Contains($"training:{item.Id}", saved.Tags);
        Assert.Single((await tracker.GetLearningHistoryAsync()).Activities, activity => activity.Type == LearningActivityType.ReflectionAdded);
        Assert.Equal(40, Assert.Single(await tracker.GetTrainingItemsAsync()).ProgressPercent);
        var review = Assert.Single(LearningInsightsBuilder.BuildReviewQueue([item], [saved], DateTime.UtcNow, TimeZoneInfo.Utc));
        Assert.Equal(saved.CreatedUtc.Date.AddDays(3), review.DueDate);
    }

    [Fact]
    public async Task DeletingANotePreservesItsLearningHistory()
    {
        var note = new NoteEntry { Title = "A useful insight", Content = "Explain the trade-off before choosing a service." };
        await tracker.SaveNoteAsync(note);
        await tracker.DeleteNoteAsync(note.Id);
        Assert.Empty(await tracker.GetNotesAsync());
        Assert.Single((await tracker.GetLearningHistoryAsync()).Activities);
    }

    [Fact]
    public async Task StartingASessionPreservesUserWorkAndDoesNotInventProgress()
    {
        var item = new TrainingItem
        {
            Title = "A small learning start", Domain = "GitHub", ProgressPercent = 0,
            Notes = "Keep my notes", Evidence = "Keep my evidence",
            TargetDate = new DateTime(2027, 1, 4, 0, 0, 0, DateTimeKind.Utc)
        };
        await tracker.SaveTrainingItemAsync(item);
        await tracker.StartTrainingItemAsync(item.Id);
        await tracker.StartTrainingItemAsync(item.Id);

        var saved = Assert.Single(await tracker.GetTrainingItemsAsync());
        Assert.Equal(TrackerStatus.InProgress, saved.Status);
        Assert.Equal(0, saved.ProgressPercent);
        Assert.Equal(item.Notes, saved.Notes);
        Assert.Equal(item.Evidence, saved.Evidence);
        Assert.Equal(item.TargetDate, saved.TargetDate);
        Assert.Null(saved.CompletedUtc);
        Assert.Equal(LearningActivityType.ItemStarted, Assert.Single((await tracker.GetLearningHistoryAsync()).Activities).Type);
    }

    [Theory]
    [InlineData(TrackerStatus.Blocked)]
    [InlineData(TrackerStatus.Completed)]
    public async Task StartingASessionCannotUnblockOrReopenWork(TrackerStatus status)
    {
        var item = new TrainingItem { Title = "Keep this state", Domain = "Fabric", Status = status };
        await tracker.SaveTrainingItemAsync(item);
        var before = (await tracker.GetLearningHistoryAsync()).TotalActivities;
        var returned = await tracker.StartTrainingItemAsync(item.Id);
        Assert.Equal(status, returned.Status);
        Assert.Equal(before, (await tracker.GetLearningHistoryAsync()).TotalActivities);
    }

    [Theory]
    [InlineData(TrainingItemType.Lab, LearningActivityType.ItemCompleted)]
    [InlineData(TrainingItemType.Certification, LearningActivityType.CertificationEarned)]
    public async Task CardCompletionUsesSavedEvidenceAndOnlyRecordsOnce(TrainingItemType type, LearningActivityType activity)
    {
        var item = new TrainingItem
        {
            Title = "Live briefing", Domain = "Fabric", Type = type, Notes = "My notes", Evidence = "My demo",
            Status = TrackerStatus.InProgress, ProgressPercent = 40, Priority = 5, Lane = LearningLane.RapidRamp
        };
        await tracker.SaveTrainingItemAsync(item);
        var card = Assert.Single(await tracker.GetTrainingItemsAsync());
        card.Evidence = "Unsaved form draft";

        Assert.True(await tracker.UpdateTrainingProgressAsync(card, TrackerStatus.Completed));
        Assert.False(await tracker.UpdateTrainingProgressAsync(card, TrackerStatus.Completed));
        Assert.False(await tracker.UpdateTrainingProgressAsync(card, TrackerStatus.Blocked));

        var saved = Assert.Single(await tracker.GetTrainingItemsAsync());
        Assert.Equal(TrackerStatus.Completed, saved.Status);
        Assert.Equal(100, saved.ProgressPercent);
        Assert.NotNull(saved.CompletedUtc);
        Assert.Equal(saved.CompletedUtc, saved.LastStatusChangedUtc);
        Assert.Equal(item.Notes, saved.Notes);
        Assert.Equal(item.Evidence, saved.Evidence);
        Assert.Equal(item.TargetDate, saved.TargetDate);
        Assert.Equal(item.Lane, saved.Lane);
        Assert.Equal(item.Priority, saved.Priority);
        Assert.Empty((await tracker.GetDashboardSnapshotAsync()).FocusItems);
        var completion = Assert.Single((await tracker.GetLearningHistoryAsync()).Activities, row => row.Type == activity);
        Assert.Equal("My demo", completion.Detail);
        Assert.Equal(100, completion.ProgressPercent);
    }

    [Fact]
    public async Task ProgressShortcutsDoNotOverwriteNewerWorkOrInventProgressOnResume()
    {
        await tracker.SaveTrainingItemAsync(new TrainingItem { Title = "Drill", Domain = "Fabric" });
        async Task<TrainingItem> ReadAsync() => Assert.Single(await tracker.GetTrainingItemsAsync());
        var original = await ReadAsync();
        Assert.True(await tracker.UpdateTrainingProgressAsync(original, TrackerStatus.InProgress));
        var started = await ReadAsync();
        Assert.True(await tracker.UpdateTrainingProgressAsync(started, TrackerStatus.InProgress, 50));
        var half = await ReadAsync();
        Assert.Equal(started.LastStatusChangedUtc, half.LastStatusChangedUtc);
        Assert.False(await tracker.UpdateTrainingProgressAsync(half, TrackerStatus.InProgress, 25));
        Assert.True(await tracker.UpdateTrainingProgressAsync(half, TrackerStatus.Blocked));
        var blocked = await ReadAsync();
        Assert.False(await tracker.UpdateTrainingProgressAsync(half, TrackerStatus.Completed));
        Assert.False(await tracker.UpdateTrainingProgressAsync(blocked, TrackerStatus.InProgress, 75));
        Assert.True(await tracker.UpdateTrainingProgressAsync(blocked, TrackerStatus.InProgress));
        var resumed = await ReadAsync();
        Assert.Equal(TrackerStatus.InProgress, resumed.Status);
        Assert.Equal(50, resumed.ProgressPercent);
        Assert.Null(resumed.CompletedUtc);
        var history = await tracker.GetLearningHistoryAsync();
        Assert.Single(history.Activities, row => row.Type == LearningActivityType.ProgressUpdated);
        Assert.DoesNotContain(history.Activities, row => row.Type == LearningActivityType.ItemCompleted);
    }

    [Fact]
    public async Task PrivateNotebookLinksStayOutOfCopilotResourceAndDashboardReads()
    {
        var notebook = new ResourceEntry
        {
            Title = "Private notebook", Section = "Learning notebook", IsPinned = true,
            Url = "https://example.sharepoint.com/learning", Tags = "learning-notebook"
        };
        var reference = new ResourceEntry
        {
            Title = "Public reference", Section = "Fabric", IsPinned = true,
            Url = "https://learn.microsoft.com/en-us/fabric/"
        };
        await tracker.SaveResourceAsync(notebook);
        await tracker.SaveResourceAsync(reference);
        Assert.Equal(2, (await tracker.GetResourcesAsync()).Count);
        Assert.Equal(reference.Id, Assert.Single(await tracker.GetResourcesAsync(includeNotebookLinks: false)).Id);
        Assert.Equal(reference.Id, Assert.Single((await tracker.GetDashboardSnapshotAsync(includeNotebookLinks: false)).PinnedResources).Id);
        Assert.Equal(2, (await tracker.GetDashboardSnapshotAsync()).PinnedResources.Count);
    }
    [Fact]
    public async Task CompletionNormalizesProgressAndIsNotDoubleCountedOnResave()
    {
        var item = new TrainingItem { Title = "A completed lab", Domain = "Fabric", Status = TrackerStatus.Completed, ProgressPercent = 5 };
        await tracker.SaveTrainingItemAsync(item);
        await tracker.SaveTrainingItemAsync(item);
        Assert.Equal(100, Assert.Single(await tracker.GetTrainingItemsAsync()).ProgressPercent);
        Assert.Single((await tracker.GetLearningHistoryAsync()).Activities);
    }

    private async Task<int> AddVideoAsync(VideoWatchState state)
    {
        await using var db = factory.CreateDbContext();
        var channel = new VideoChannel { DisplayName = "Test channel", Handle = "@fixture", ChannelId = "fixture-channel" };
        db.VideoChannels.Add(channel);
        await db.SaveChangesAsync();
        var video = new VideoEntry
        {
            ChannelId = channel.Id,
            YouTubeVideoId = "fixture-video",
            Title = "A learning video",
            Url = "https://www.youtube.com/watch?v=fixture-video",
            WatchState = state,
            RemovedUtc = state == VideoWatchState.Removed ? DateTime.UtcNow : null
        };
        db.Videos.Add(video);
        await db.SaveChangesAsync();
        return video.Id;
    }

    private sealed class ContextFactory(DbContextOptions<TrackerDbContext> options) : IDbContextFactory<TrackerDbContext>
    {
        public TrackerDbContext CreateDbContext() => new(options);
        public Task<TrackerDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) => Task.FromResult(CreateDbContext());
    }
}
