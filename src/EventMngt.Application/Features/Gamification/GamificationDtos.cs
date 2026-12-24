using EventMngt.Domain.Enums;

namespace EventMngt.Application.Features.Gamification;

public sealed record LevelInfoDto(string Level, int LevelIndex, string? Perk, int LifetimePoints, int Balance, string? NextLevel, int PointsToNext, int ProgressPercent);
public sealed record PointsEntryDto(Guid Id, string Action, string Label, int Points, DateTime CreatedAtUtc);
public sealed record RewardDto(Guid Id, Audience Audience, string Title, string? Description, int Cost, RewardKind Kind, string? Value, int Stock, bool IsEnabled);
public sealed record RedemptionDto(Guid Id, Guid RewardId, string RewardTitle, string Code, int Cost, bool IsUsed, DateTime CreatedAtUtc);
public sealed record PointRuleDto(Guid Id, string Key, Audience Audience, string Label, int Points, int DailyCap, bool IsEnabled);
public sealed record UpdatePointRuleRequest(string Label, int Points, int DailyCap, bool IsEnabled);
public sealed record SaveRewardRequest(Audience Audience, string Title, string? Description, int Cost, RewardKind Kind, string? Value, int Stock, bool IsEnabled);
public sealed record BadgeDto(Guid Id, string Name, string? Description, string? Icon, bool Earned, DateTime? EarnedAtUtc);
