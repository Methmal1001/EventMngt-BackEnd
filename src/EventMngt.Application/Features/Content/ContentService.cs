using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Extensions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Common;
using EventMngt.Domain.Entities.Site;
using EventMngt.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventMngt.Application.Features.Content;

public interface IContentService
{
    Task<IReadOnlyList<FaqDto>> FaqsAsync(CancellationToken ct);
    Task<FaqDto> CreateFaqAsync(SaveFaqRequest request, CancellationToken ct);
    Task<FaqDto> UpdateFaqAsync(Guid id, SaveFaqRequest request, CancellationToken ct);
    Task DeleteFaqAsync(Guid id, string? reason, CancellationToken ct);

    Task<IReadOnlyList<SettingDto>> SettingsAsync(bool publicOnly, CancellationToken ct);
    Task<SettingDto> UpdateSettingAsync(string key, UpdateSettingRequest request, CancellationToken ct);

    Task<Guid> CreateEnquiryAsync(CreateEnquiryRequest request, CancellationToken ct);
    Task<PagedResult<EnquiryDto>> EnquiriesAsync(EnquiryQuery query, CancellationToken ct);
    Task<EnquiryDto> UpdateEnquiryAsync(Guid id, UpdateEnquiryRequest request, CancellationToken ct);
    Task DeleteEnquiryAsync(Guid id, string? reason, CancellationToken ct);
}

public sealed class ContentService(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock, IEmailSender email)
    : ServiceBase(db, currentUser, clock), IContentService
{
    public async Task<IReadOnlyList<FaqDto>> FaqsAsync(CancellationToken ct) =>
        await Db.Faqs.AsNoTracking().OrderBy(f => f.GroupName).ThenBy(f => f.SortOrder)
            .Select(f => new FaqDto(f.Id, f.Question, f.Answer, f.GroupName, f.SortOrder)).ToListAsync(ct);

    public async Task<FaqDto> CreateFaqAsync(SaveFaqRequest r, CancellationToken ct)
    {
        var f = new Faq { Question = r.Question.Trim(), Answer = r.Answer.Trim(), GroupName = r.GroupName.Trim(), SortOrder = r.SortOrder };
        Db.Faqs.Add(f);
        await Db.SaveChangesAsync(ct);
        return new FaqDto(f.Id, f.Question, f.Answer, f.GroupName, f.SortOrder);
    }

    public async Task<FaqDto> UpdateFaqAsync(Guid id, SaveFaqRequest r, CancellationToken ct)
    {
        var f = await Db.Faqs.GetOrThrowAsync(id, ct);
        (f.Question, f.Answer, f.GroupName, f.SortOrder) = (r.Question.Trim(), r.Answer.Trim(), r.GroupName.Trim(), r.SortOrder);
        await Db.SaveChangesAsync(ct);
        return new FaqDto(f.Id, f.Question, f.Answer, f.GroupName, f.SortOrder);
    }

    public Task DeleteFaqAsync(Guid id, string? reason, CancellationToken ct) => SoftDeleteAsync<Faq>(id, reason, null, ct);

    public async Task<IReadOnlyList<SettingDto>> SettingsAsync(bool publicOnly, CancellationToken ct) =>
        await Db.SiteSettings.AsNoTracking().Where(s => !publicOnly || s.IsPublic).OrderBy(s => s.Key)
            .Select(s => new SettingDto(s.Key, s.Value, s.Description, s.IsPublic)).ToListAsync(ct);

    public async Task<SettingDto> UpdateSettingAsync(string key, UpdateSettingRequest r, CancellationToken ct)
    {
        var s = await Db.SiteSettings.FirstOrDefaultAsync(x => x.Key == key, ct) ?? throw new NotFoundException("Setting", key);
        s.Value = r.Value;
        await Db.SaveChangesAsync(ct);
        return new SettingDto(s.Key, s.Value, s.Description, s.IsPublic);
    }

    public async Task<Guid> CreateEnquiryAsync(CreateEnquiryRequest r, CancellationToken ct)
    {
        var e = new ContactEnquiry { Name = r.Name.Trim(), Email = r.Email.Trim(), Phone = r.Phone?.Trim(), Subject = r.Subject.Trim(), Message = r.Message.Trim(), UserId = CurrentUser.UserId };
        Db.ContactEnquiries.Add(e);
        await Db.SaveChangesAsync(ct);
        await email.SendAsync(e.Email, "We received your message", $"Hi {e.Name}, thanks for contacting VELORA. We usually reply within one working day.", ct);
        return e.Id;
    }

    public Task<PagedResult<EnquiryDto>> EnquiriesAsync(EnquiryQuery q, CancellationToken ct)
    {
        var query = Db.ContactEnquiries.AsNoTracking().WithInactive(q.IncludeInactive);
        if (q.Status is { } status) query = query.Where(e => e.Status == status);
        if (!string.IsNullOrWhiteSpace(q.Search)) query = query.Where(e => e.Name.Contains(q.Search) || e.Email.Contains(q.Search) || e.Subject.Contains(q.Search));
        return query.OrderByDescending(e => e.CreatedAtUtc)
            .Select(e => new EnquiryDto(e.Id, e.Name, e.Email, e.Phone, e.Subject, e.Message, e.Status, e.ReplyNote, e.RepliedAtUtc, e.CreatedAtUtc))
            .ToPagedAsync(q, ct);
    }

    public async Task<EnquiryDto> UpdateEnquiryAsync(Guid id, UpdateEnquiryRequest r, CancellationToken ct)
    {
        var e = await Db.ContactEnquiries.GetOrThrowAsync(id, ct);
        e.Status = r.Status;
        if (r.ReplyNote is not null) e.ReplyNote = r.ReplyNote;
        if (r.Status == EnquiryStatus.Replied && e.RepliedAtUtc is null) e.RepliedAtUtc = UtcNow;
        await Db.SaveChangesAsync(ct);
        return new EnquiryDto(e.Id, e.Name, e.Email, e.Phone, e.Subject, e.Message, e.Status, e.ReplyNote, e.RepliedAtUtc, e.CreatedAtUtc);
    }

    public Task DeleteEnquiryAsync(Guid id, string? reason, CancellationToken ct) => SoftDeleteAsync<ContactEnquiry>(id, reason, null, ct);
}
