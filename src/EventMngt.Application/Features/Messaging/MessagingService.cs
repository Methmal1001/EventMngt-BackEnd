using EventMngt.Application.Common.Exceptions;
using EventMngt.Application.Common.Extensions;
using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Common;
using EventMngt.Application.Features.Notifications;
using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Messaging;
using EventMngt.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EventMngt.Application.Features.Messaging;

public sealed record AttachmentDto(Guid Id, string FileName, string Url, string? ContentType, long SizeBytes);
public sealed record MessageDto(Guid Id, ActorType SenderType, bool IsMine, string Body, bool IsRead, DateTime CreatedAtUtc, IReadOnlyList<AttachmentDto> Attachments);
public sealed record ConversationDto(Guid Id, Guid CustomerId, string CustomerName, Guid VendorId, string VendorName, string? VendorLogoUrl, string Subject,
    string? LastMessage, DateTime LastMessageAtUtc, int UnreadCount);
public sealed record AttachmentRequest(string FileName, string Url, string? ContentType, long SizeBytes);
/// <summary>Customers pass VendorId. A vendor messaging a customer passes their own VendorId plus CustomerId (needs a booking or quote request between them).</summary>
public sealed record StartConversationRequest(Guid VendorId, string Subject, string Body, Guid? CustomerId = null);
public sealed record SendMessageRequest(string Body, List<AttachmentRequest>? Attachments);

public sealed class StartConversationRequestValidator : AbstractValidator<StartConversationRequest>
{
    public StartConversationRequestValidator()
    {
        RuleFor(x => x.VendorId).NotEmpty();
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Body).NotEmpty().MaximumLength(4000);
    }
}

public sealed class SendMessageRequestValidator : AbstractValidator<SendMessageRequest>
{
    public SendMessageRequestValidator()
    {
        RuleFor(x => x.Body).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Attachments).Must(a => a is null || a.Count <= 5).WithMessage("Up to 5 attachments.");
        RuleForEach(x => x.Attachments).ChildRules(a =>
        {
            a.RuleFor(x => x.FileName).NotEmpty().MaximumLength(200);
            a.RuleFor(x => x.Url).NotEmpty().MaximumLength(1000);
            a.RuleFor(x => x.SizeBytes).InclusiveBetween(1, 10 * 1024 * 1024).WithMessage("Attachments can be up to 10 MB.");
        });
    }
}

public interface IMessagingService
{
    Task<IReadOnlyList<ConversationDto>> ConversationsAsync(CancellationToken ct);
    Task<ConversationDto> StartAsync(StartConversationRequest request, CancellationToken ct);
    Task<PagedResult<MessageDto>> MessagesAsync(Guid conversationId, PageQuery query, CancellationToken ct);
    Task<MessageDto> SendAsync(Guid conversationId, SendMessageRequest request, CancellationToken ct);
    Task MarkReadAsync(Guid conversationId, CancellationToken ct);
    Task<int> UnreadCountAsync(CancellationToken ct);
    Task DeleteConversationAsync(Guid conversationId, string? reason, CancellationToken ct);
}

public sealed class MessagingService(IAppDbContext db, ICurrentUser currentUser, TimeProvider clock, INotificationService notifications)
    : ServiceBase(db, currentUser, clock), IMessagingService
{
    public async Task<IReadOnlyList<ConversationDto>> ConversationsAsync(CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var vendorId = await MyVendorIdAsync(ct);
        return await Db.Conversations.AsNoTracking().Where(c => c.CustomerId == me || c.VendorId == vendorId).OrderByDescending(c => c.LastMessageAtUtc)
            .Select(c => new ConversationDto(c.Id, c.CustomerId, c.Customer.Name, c.VendorId, c.Vendor.Name, c.Vendor.LogoUrl, c.Subject,
                c.Messages.OrderByDescending(m => m.CreatedAtUtc).Select(m => m.Body).FirstOrDefault(), c.LastMessageAtUtc,
                c.Messages.Count(m => !m.IsRead && m.SenderUserId != me)))
            .ToListAsync(ct);
    }

    public async Task<ConversationDto> StartAsync(StartConversationRequest r, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var vendor = await Db.Vendors.FirstOrDefaultAsync(v => v.Id == r.VendorId && v.Status == AccountStatus.Active, ct) ?? throw new NotFoundException("Vendor", r.VendorId);
        var asVendor = vendor.OwnerUserId == me;
        var customerId = me;
        if (asVendor)
        {
            if (r.CustomerId is not { } cid || cid == me) throw new BusinessRuleException("You can't message your own business.");
            // Vendors can only open a thread with customers who have already contacted them.
            if (!await Db.Bookings.AnyAsync(b => b.VendorId == vendor.Id && b.CustomerId == cid, ct)) throw new ForbiddenException("You can message customers who have sent you a quote request.");
            customerId = cid;
        }
        // One thread per customer and vendor keeps the history in one place.
        var conversation = await Db.Conversations.FirstOrDefaultAsync(c => c.CustomerId == customerId && c.VendorId == vendor.Id, ct);
        if (conversation is null)
        {
            conversation = new Conversation { CustomerId = customerId, VendorId = vendor.Id, Subject = r.Subject.Trim(), LastMessageAtUtc = UtcNow };
            Db.Conversations.Add(conversation);
        }
        AddMessage(conversation, me, asVendor ? ActorType.Vendor : ActorType.Customer, r.Body, null);
        if (asVendor) notifications.Notify(customerId, NotificationType.Message, $"New message from {vendor.Name}", r.Subject, "/customer/messages");
        else notifications.Notify(vendor.OwnerUserId, NotificationType.Message, "New message", r.Subject, "/vendor/messages");
        await Db.SaveChangesAsync(ct);
        return (await ConversationsAsync(ct)).First(c => c.Id == conversation.Id);
    }

    public async Task<PagedResult<MessageDto>> MessagesAsync(Guid conversationId, PageQuery q, CancellationToken ct)
    {
        var (_, _) = await ParticipantAsync(conversationId, ct);
        var me = CurrentUser.RequireUserId();
        return await Db.Messages.AsNoTracking().Where(m => m.ConversationId == conversationId).OrderByDescending(m => m.CreatedAtUtc)
            .Select(m => new MessageDto(m.Id, m.SenderType, m.SenderUserId == me, m.Body, m.IsRead, m.CreatedAtUtc,
                m.Attachments.Select(a => new AttachmentDto(a.Id, a.FileName, a.Url, a.ContentType, a.SizeBytes)).ToList()))
            .ToPagedAsync(q, ct);
    }

    public async Task<MessageDto> SendAsync(Guid conversationId, SendMessageRequest r, CancellationToken ct)
    {
        var (conversation, role) = await ParticipantAsync(conversationId, ct);
        var me = CurrentUser.RequireUserId();
        var message = AddMessage(conversation, me, role, r.Body, r.Attachments);
        var recipient = role == ActorType.Customer ? await Db.Vendors.Where(v => v.Id == conversation.VendorId).Select(v => v.OwnerUserId).FirstAsync(ct) : conversation.CustomerId;
        notifications.Notify(recipient, NotificationType.Message, "New message", Preview(r.Body), role == ActorType.Customer ? "/vendor/messages" : "/customer/messages");
        await Db.SaveChangesAsync(ct);
        return new MessageDto(message.Id, role, true, message.Body, false, message.CreatedAtUtc,
            message.Attachments.Select(a => new AttachmentDto(a.Id, a.FileName, a.Url, a.ContentType, a.SizeBytes)).ToList());
    }

    public async Task MarkReadAsync(Guid conversationId, CancellationToken ct)
    {
        await ParticipantAsync(conversationId, ct);
        var me = CurrentUser.RequireUserId();
        var unread = await Db.Messages.Where(m => m.ConversationId == conversationId && !m.IsRead && m.SenderUserId != me).ToListAsync(ct);
        foreach (var m in unread) { m.IsRead = true; m.ReadAtUtc = UtcNow; }
        await Db.SaveChangesAsync(ct);
    }

    public async Task<int> UnreadCountAsync(CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var vendorId = await MyVendorIdAsync(ct);
        return await Db.Messages.CountAsync(m => !m.IsRead && m.SenderUserId != me && (m.Conversation.CustomerId == me || m.Conversation.VendorId == vendorId), ct);
    }

    public async Task DeleteConversationAsync(Guid conversationId, string? reason, CancellationToken ct)
    {
        await ParticipantAsync(conversationId, ct);
        await SoftDeleteAsync<Conversation>(conversationId, reason, null, ct);
    }

    private Message AddMessage(Conversation c, Guid sender, ActorType role, string body, List<AttachmentRequest>? attachments)
    {
        var message = new Message { ConversationId = c.Id, SenderUserId = sender, SenderType = role, Body = body.Trim(), CreatedAtUtc = UtcNow };
        foreach (var a in attachments ?? []) message.Attachments.Add(new MessageAttachment { MessageId = message.Id, FileName = a.FileName, Url = a.Url, ContentType = a.ContentType, SizeBytes = a.SizeBytes });
        c.Messages.Add(message);
        c.LastMessageAtUtc = UtcNow;
        return message;
    }

    private async Task<(Conversation, ActorType)> ParticipantAsync(Guid id, CancellationToken ct)
    {
        var me = CurrentUser.RequireUserId();
        var vendorId = await MyVendorIdAsync(ct);
        var c = await Db.Conversations.GetOrThrowAsync(id, ct);
        if (c.CustomerId == me) return (c, ActorType.Customer);
        if (c.VendorId == vendorId) return (c, ActorType.Vendor);
        throw new NotFoundException("Conversation", id);
    }

    private static string Preview(string body) => body.Length <= 80 ? body : body[..77] + "…";
}
