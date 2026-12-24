using EventMngt.Application.Common.Models;
using EventMngt.Domain.Enums;

namespace EventMngt.Application.Features.Content;

public sealed record FaqDto(Guid Id, string Question, string Answer, string GroupName, int SortOrder);
public sealed record SaveFaqRequest(string Question, string Answer, string GroupName, int SortOrder);

public sealed record SettingDto(string Key, string? Value, string? Description, bool IsPublic);
public sealed record UpdateSettingRequest(string? Value);

public sealed record CreateEnquiryRequest(string Name, string Email, string? Phone, string Subject, string Message);
public sealed record EnquiryDto(Guid Id, string Name, string Email, string? Phone, string Subject, string Message, EnquiryStatus Status, string? ReplyNote, DateTime? RepliedAtUtc, DateTime CreatedAtUtc);
public sealed record UpdateEnquiryRequest(EnquiryStatus Status, string? ReplyNote);

public sealed class EnquiryQuery : PageQuery
{
    public EnquiryStatus? Status { get; set; }
}
