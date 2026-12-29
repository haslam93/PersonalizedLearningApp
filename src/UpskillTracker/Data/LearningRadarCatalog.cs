using System.Text.Json;
using UpskillTracker.Models;

namespace UpskillTracker.Data;

public sealed record LabStep(string Title, string Instructions, string? Code, string? Reference);
public sealed record LabGuide(string Setup, IReadOnlyList<LabStep> Steps, string CustomerQuestion);

public sealed class LearningRadarCatalog
{
    private sealed record Document(List<LearningRadarItem>? Items);

    internal IReadOnlyList<LearningRadarItem> Items { get; } = [];
    private readonly Dictionary<string, LabGuide> guides = new(StringComparer.OrdinalIgnoreCase);

    public LearningRadarCatalog(IWebHostEnvironment environment, ILogger<LearningRadarCatalog> logger)
    {
        var path = new[] { environment.ContentRootPath, AppContext.BaseDirectory }
            .Select(root => Path.Combine(root, "Data", "SeedData", "learning-radar.json"))
            .FirstOrDefault(File.Exists);
        if (path is null) return;

        try
        {
            using var stream = File.OpenRead(path);
            var document = JsonSerializer.Deserialize<Document>(stream, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            });
            Items = document?.Items ?? [];
            foreach (var entry in Items)
            {
                if (entry.Guide is { Steps.Count: > 0 } guide && !string.IsNullOrWhiteSpace(entry.Title))
                {
                    guides.TryAdd(entry.Title.Trim(), guide);
                }
            }
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Skipping learning radar import because {Path} could not be parsed.", path);
        }
    }

    // The guide is published content, not part of the learner's editable notes or evidence.
    public LabGuide? GetGuide(TrainingItem item)
        => item.Type == TrainingItemType.Lab ? guides.GetValueOrDefault(item.Title.Trim()) : null;
}

internal sealed class LearningRadarItem
{
    public string? Title { get; set; }
    public string? Domain { get; set; }
    public string? Category { get; set; }
    public string? Description { get; set; }
    public string? TargetDate { get; set; }
    public string? Lane { get; set; }
    public string? Type { get; set; }
    public decimal? EstimatedHours { get; set; }
    public int? Priority { get; set; }
    public string? Link { get; set; }
    public string? Source { get; set; }
    public string? Notes { get; set; }
    public string? AddedOn { get; set; }
    public LabGuide? Guide { get; set; }
}
