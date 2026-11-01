using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AlertSync.Web.Hubs;

[Authorize]
public class NotificationHub : Hub
{
}
