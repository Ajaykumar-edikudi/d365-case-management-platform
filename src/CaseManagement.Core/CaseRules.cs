namespace CaseManagement.Core;

public enum CasePriority
{
    Low = 1,
    Normal = 2,
    High = 3,
    Critical = 4
}

public enum CaseStatus
{
    New,
    InProgress,
    Waiting,
    Resolved,
    Closed
}

public sealed record CaseRecord(
    string CaseNumber,
    string Title,
    CasePriority Priority,
    CaseStatus Status,
    string? AssignedQueue,
    DateTimeOffset CreatedAt,
    DateTimeOffset? TargetResponseAt,
    DateTimeOffset? TargetResolutionAt);

public sealed record RoutingDecision(
    string Queue,
    int ResponseMinutes,
    int ResolutionMinutes);

public static class CaseRules
{
    public static RoutingDecision DetermineRouting(CasePriority priority)
    {
        return priority switch
        {
            CasePriority.Critical => new RoutingDecision("Critical Escalations", 15, 240),
            CasePriority.High => new RoutingDecision("Priority Support", 30, 480),
            CasePriority.Normal => new RoutingDecision("General Support", 60, 960),
            _ => new RoutingDecision("Service Desk", 240, 2880)
        };
    }

    public static CaseRecord ApplyInitialRouting(CaseRecord input)
    {
        var decision = DetermineRouting(input.Priority);
        return input with
        {
            AssignedQueue = decision.Queue,
            TargetResponseAt = input.CreatedAt.AddMinutes(decision.ResponseMinutes),
            TargetResolutionAt = input.CreatedAt.AddMinutes(decision.ResolutionMinutes)
        };
    }

    public static bool IsSlaAtRisk(CaseRecord input, DateTimeOffset now)
    {
        if (input.Status is CaseStatus.Resolved or CaseStatus.Closed)
            return false;

        var target = input.TargetResolutionAt;
        return target.HasValue && target.Value > now &&
               target.Value - now <= TimeSpan.FromMinutes(60);
    }

    public static bool IsSlaBreached(CaseRecord input, DateTimeOffset now)
    {
        if (input.Status is CaseStatus.Resolved or CaseStatus.Closed)
            return false;

        return input.TargetResolutionAt.HasValue && now > input.TargetResolutionAt.Value;
    }
}
