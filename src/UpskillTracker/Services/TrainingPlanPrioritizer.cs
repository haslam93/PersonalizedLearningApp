using UpskillTracker.Models;

namespace UpskillTracker.Services;

public static class TrainingPlanPrioritizer
{
    private const int DueSoonWindowDays = 14;
    private const int UrgentRampWindowDays = 21;
    private const int ReviewWindowDays = 7;

    public static bool IsActionable(TrainingItem item)
        => item.Status is TrackerStatus.NotStarted or TrackerStatus.InProgress;

    public static bool IsUrgentReview(TrainingItem item, DateTime today)
        => IsActionable(item) && item.Lane == LearningLane.RapidRamp && !item.ProjectDriven &&
            item.TargetDate.Date <= today.Date.AddDays(ReviewWindowDays);

    public static PlanAttentionLevel GetAttentionLevel(TrainingItem item, DateTime today)
    {
        if (item.Status == TrackerStatus.Completed)
        {
            return PlanAttentionLevel.Completed;
        }

        if (IsNiceToHave(item))
        {
            return PlanAttentionLevel.NiceToHave;
        }

        var targetDate = item.TargetDate.Date;
        var normalizedToday = today.Date;

        if (targetDate < normalizedToday)
        {
            return PlanAttentionLevel.Overdue;
        }

        if (targetDate <= normalizedToday.AddDays(DueSoonWindowDays))
        {
            return PlanAttentionLevel.DueSoon;
        }

        if (item.Status == TrackerStatus.InProgress)
        {
            return PlanAttentionLevel.InProgress;
        }

        return PlanAttentionLevel.Planned;
    }

    public static bool IsAtRisk(TrainingItem item, DateTime today)
    {
        var attention = GetAttentionLevel(item, today);
        return attention == PlanAttentionLevel.Overdue ||
            (attention == PlanAttentionLevel.DueSoon && item.ProgressPercent < 50);
    }

    public static bool IsUrgentRamp(TrainingItem item, DateTime today)
        => IsActionable(item) &&
            item.Lane == LearningLane.RapidRamp &&
            item.ProjectDriven &&
            item.TargetDate.Date <= today.Date.AddDays(UrgentRampWindowDays);

    public static bool IsNiceToHave(TrainingItem item)
        => item.Lane == LearningLane.Stretch && !item.ProjectDriven;

    public static string GetCommitmentLabel(TrainingItem item, DateTime? today = null) => item.Lane switch
    {
        LearningLane.RapidRamp when !item.ProjectDriven =>
            today.HasValue && IsUrgentReview(item, today.Value) ? "Urgent review" : "Review",
        LearningLane.RapidRamp => "Urgent ramp",
        LearningLane.Stretch when !item.ProjectDriven => "Nice to have",
        _ => "Core commitment"
    };

    public static string GetAttentionLabel(TrainingItem item, DateTime today)
    {
        var normalizedToday = today.Date;
        var daysUntilDue = (item.TargetDate.Date - normalizedToday).Days;

        return GetAttentionLevel(item, normalizedToday) switch
        {
            PlanAttentionLevel.Overdue => $"Overdue by {Math.Abs(daysUntilDue)} day{(Math.Abs(daysUntilDue) == 1 ? string.Empty : "s")}",
            PlanAttentionLevel.DueSoon when daysUntilDue == 0 => "Due today",
            PlanAttentionLevel.DueSoon when daysUntilDue == 1 => "Due tomorrow",
            PlanAttentionLevel.DueSoon => $"Due in {daysUntilDue} days",
            PlanAttentionLevel.InProgress => "In progress",
            PlanAttentionLevel.NiceToHave => "Nice to have",
            PlanAttentionLevel.Completed => "Completed",
            _ => "Planned"
        };
    }

    public static int GetFocusRank(TrainingItem item, DateTime today)
    {
        if (IsUrgentReview(item, today))
        {
            return -1;
        }

        if (IsUrgentRamp(item, today))
        {
            return 0;
        }

        var attentionRank = GetAttentionLevel(item, today) switch
        {
            PlanAttentionLevel.Overdue => 1,
            PlanAttentionLevel.DueSoon => 2,
            PlanAttentionLevel.InProgress => 3,
            PlanAttentionLevel.Planned => 4,
            PlanAttentionLevel.NiceToHave => 6,
            PlanAttentionLevel.Completed => 7,
            _ => 5
        };

        if (attentionRank == 4 && item.ProjectDriven)
        {
            return 3;
        }

        return attentionRank;
    }

    public static IOrderedEnumerable<TrainingItem> OrderForFocus(IEnumerable<TrainingItem> items, DateTime today)
        => items
            .OrderBy(item => GetFocusRank(item, today))
            .ThenBy(item => IsUrgentReview(item, today) ? item.TargetDate.Date : DateTime.MinValue)
            .ThenByDescending(item => item.Status == TrackerStatus.InProgress)
            .ThenBy(item => item.TargetDate)
            .ThenByDescending(item => item.Priority)
            .ThenBy(item => item.Title, StringComparer.OrdinalIgnoreCase);
}
