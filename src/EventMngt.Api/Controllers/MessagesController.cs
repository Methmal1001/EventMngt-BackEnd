using EventMngt.Application.Common.Models;
using EventMngt.Application.Features.Messaging;
using EventMngt.Application.Features.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMngt.Api.Controllers;

/// <summary>Customer ↔ vendor conversations.</summary>
[Route("api/v{version:apiVersion}/conversations")]
[Authorize]
public sealed class ConversationsController(IMessagingService messaging) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ConversationDto>>>> List(CancellationToken ct) => Success(await messaging.ConversationsAsync(ct));

    [HttpGet("unread-count")]
    public async Task<ActionResult<ApiResponse<int>>> Unread(CancellationToken ct) => Success(await messaging.UnreadCountAsync(ct));

    /// <summary>Customer starts a conversation with a vendor, or a vendor with a customer who sent them a request (or continues the existing one).</summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<ConversationDto>>> Start(StartConversationRequest request, CancellationToken ct) => CreatedData(await messaging.StartAsync(request, ct));

    [HttpGet("{id:guid}/messages")]
    public async Task<ActionResult<ApiResponse<PagedResult<MessageDto>>>> Messages(Guid id, [FromQuery] PageQuery query, CancellationToken ct) => Success(await messaging.MessagesAsync(id, query, ct));

    [HttpPost("{id:guid}/messages")]
    public async Task<ActionResult<ApiResponse<MessageDto>>> Send(Guid id, SendMessageRequest request, CancellationToken ct) => CreatedData(await messaging.SendAsync(id, request, ct));

    [HttpPost("{id:guid}/read")]
    public async Task<ActionResult<ApiResponse<object>>> MarkRead(Guid id, CancellationToken ct)
    {
        await messaging.MarkReadAsync(id, ct);
        return Done("Marked as read.");
    }

    [HttpPost("{id:guid}/delete")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, DeleteRequest? request, CancellationToken ct)
    {
        await messaging.DeleteConversationAsync(id, request?.Reason, ct);
        return Done(Deleted);
    }
}

/// <summary>In-app notifications.</summary>
[Route("api/v{version:apiVersion}/notifications")]
[Authorize]
public sealed class NotificationsController(INotificationService notifications) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<NotificationDto>>>> Mine([FromQuery] PageQuery query, [FromQuery] bool unreadOnly, CancellationToken ct) => Success(await notifications.MineAsync(query, unreadOnly, ct));

    [HttpGet("unread-count")]
    public async Task<ActionResult<ApiResponse<UnreadCountDto>>> Unread(CancellationToken ct) => Success(await notifications.UnreadCountAsync(ct));

    [HttpPost("{id:guid}/read")]
    public async Task<ActionResult<ApiResponse<object>>> Read(Guid id, CancellationToken ct)
    {
        await notifications.MarkReadAsync(id, ct);
        return Done("Marked as read.");
    }

    [HttpPost("read-all")]
    public async Task<ActionResult<ApiResponse<object>>> ReadAll(CancellationToken ct)
    {
        await notifications.MarkAllReadAsync(ct);
        return Done("All marked as read.");
    }

    [HttpPost("{id:guid}/delete")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, DeleteRequest? request, CancellationToken ct)
    {
        await notifications.DeleteAsync(id, request?.Reason, ct);
        return Done(Deleted);
    }
}
