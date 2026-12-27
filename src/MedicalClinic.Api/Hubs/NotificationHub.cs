using AutoMapper;
using Microsoft.AspNetCore.SignalR;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Api.Hubs;
using Microsoft.AspNetCore.SignalR;
using MedicalClinic.Core.Enums;

namespace MedicalClinic.Api.Hubs;

public class NotificationHub : Hub
{
    private static readonly Dictionary<string, Guid> _connections = new();

    public override async Task OnConnectedAsync()
    {
        var userIdClaim = Context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
        if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId))
        {
            _connections[Context.ConnectionId] = userId;
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (_connections.TryGetValue(Context.ConnectionId, out var userId))
        {
            _connections.Remove(Context.ConnectionId);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user_{userId}");
        }
        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinDoctorGroup(Guid doctorId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"doctor_{doctorId}");
    }

    public async Task LeaveDoctorGroup(Guid doctorId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"doctor_{doctorId}");
    }

    public async Task JoinQueueGroup(Guid doctorId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"queue_{doctorId}");
    }

    public async Task LeaveQueueGroup(Guid doctorId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"queue_{doctorId}");
    }
}

public static class NotificationHubExtensions
{
    public static async Task SendNotificationToUser(this IHubContext<NotificationHub> hubContext, Guid userId, object notification)
    {
        await hubContext.Clients.Group($"user_{userId}").SendAsync("ReceiveNotification", notification);
    }

    public static async Task SendQueueUpdate(this IHubContext<NotificationHub> hubContext, Guid doctorId, object queueUpdate)
    {
        await hubContext.Clients.Group($"queue_{doctorId}").SendAsync("QueueUpdated", queueUpdate);
    }

    public static async Task SendAppointmentUpdate(this IHubContext<NotificationHub> hubContext, Guid doctorId, object appointmentUpdate)
    {
        await hubContext.Clients.Group($"doctor_{doctorId}").SendAsync("AppointmentUpdated", appointmentUpdate);
    }

    public static async Task SendToAll(this IHubContext<NotificationHub> hubContext, string method, object data)
    {
        await hubContext.Clients.All.SendAsync(method, data);
    }
}
