using Microsoft.AspNetCore.Mvc;
using GroupProject325.Services;

namespace GroupProject325.Controllers;

public class LiveUpdatesController : Controller
{
    private readonly LiveNotifications _notifications;

    public LiveUpdatesController(LiveNotifications notifications)
    {
        _notifications = notifications;
    }

    [HttpGet("/live-updates")]
    public async Task GetUpdates()
    {
        Response.ContentType = "text/event-stream";
        
        var reader = _notifications.Subscribe();
        
        try
        {
          await foreach (var message in reader.ReadAllAsync(HttpContext.RequestAborted))
          {
              await Response.WriteAsync($"data: {message}\n\n", HttpContext.RequestAborted);
              await Response.Body.FlushAsync(HttpContext.RequestAborted);
          }  
        }
        catch (OperationCanceledException)
        {
            // Browser disconnected
        }
        finally
        {
            _notifications.Unsubscribe(reader);
        }
    }

    [HttpGet("/test-notification")]
    public IActionResult TestNotification()
    {
        _notifications.Notify("You are now connected to the live updates!");
        return Ok("Test notification sent.");
    }
} 