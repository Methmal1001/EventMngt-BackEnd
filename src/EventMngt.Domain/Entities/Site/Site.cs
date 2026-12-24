using EventMngt.Domain.Common;
using EventMngt.Domain.Enums;

namespace EventMngt.Domain.Entities.Site;

public class ContactEnquiry : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public EnquiryStatus Status { get; set; } = EnquiryStatus.New;
    public string? ReplyNote { get; set; }
    public DateTime? RepliedAtUtc { get; set; }
    public Guid? UserId { get; set; }
}

public class Faq : BaseEntity
{
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public string GroupName { get; set; } = "General";
    public int SortOrder { get; set; }
}

/// <summary>Site-wide key/value settings (announcement bar, contact details…).</summary>
public class SiteSetting : BaseEntity
{
    public string Key { get; set; } = string.Empty;
    public string? Value { get; set; }
    public string? Description { get; set; }
    public bool IsPublic { get; set; }
}
