using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Identity;
using EventMngt.Domain.Enums;

namespace EventMngt.Domain.Entities.Gamification;

/// <summary>Points for genuine actions only. DailyCap limits farming; awards are unique per (user, action, reference).</summary>
public class PointRule : BaseEntity
{
    public string Key { get; set; } = string.Empty;
    public Audience Audience { get; set; }
    public string Label { get; set; } = string.Empty;
    public int Points { get; set; }
    public int DailyCap { get; set; }
    public bool IsEnabled { get; set; } = true;
}

public class Level : BaseEntity
{
    public Audience Audience { get; set; }
    public string Name { get; set; } = string.Empty;
    public int MinPoints { get; set; }
    public string? Perk { get; set; }
    public int SortOrder { get; set; }
}

public class Badge : BaseEntity
{
    public Audience Audience { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public BadgeCriteriaKind CriteriaKind { get; set; }
    public string? CriteriaAction { get; set; }
    public int CriteriaCount { get; set; }
}

public class UserBadge : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid BadgeId { get; set; }
    public Badge Badge { get; set; } = null!;
}

public class Challenge : BaseEntity
{
    public Audience Audience { get; set; }
    public ChallengePeriod Period { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Action { get; set; } = string.Empty;
    public int Target { get; set; }
    public int Points { get; set; }
    public bool IsEnabled { get; set; } = true;
}

public class Reward : BaseEntity
{
    public Audience Audience { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Cost { get; set; }
    public RewardKind Kind { get; set; }
    public string? Value { get; set; }
    public int Stock { get; set; }
    public bool IsEnabled { get; set; } = true;
}

public class PointsTransaction : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public string Action { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    /// <summary>Positive for awards, negative for redemptions.</summary>
    public int Points { get; set; }
    public string Label { get; set; } = string.Empty;
}

public class Redemption : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid RewardId { get; set; }
    public Reward Reward { get; set; } = null!;
    public string Code { get; set; } = string.Empty;
    public int Cost { get; set; }
    public bool IsUsed { get; set; }
    public DateTime? UsedAtUtc { get; set; }
}
