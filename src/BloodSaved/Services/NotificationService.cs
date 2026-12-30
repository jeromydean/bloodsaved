using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Media;

namespace BloodSaved.Services
{
  public class NotificationService : INotificationService
  {
    private static readonly TimeSpan s_successDuration = TimeSpan.FromSeconds(5);

    private WindowNotificationManager? _manager;

    public void Attach(TopLevel host)
    {
      _manager = new WindowNotificationManager(host)
      {
        Position = NotificationPosition.TopRight,
        MaxItems = 3
      };
    }

    public void ShowSuccess(string title, string message)
    {
      _manager?.Show(new Notification(title, message, NotificationType.Success, s_successDuration));
    }

    public void ShowError(string title, string message)
    {
      //the standard layout cuts off long messages, which would hide the reason for the error
      StackPanel content = new()
      {
        Margin = new Thickness(12),
        Spacing = 6
      };
      content.Children.Add(new TextBlock { Text = title, FontWeight = FontWeight.Bold });
      content.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });

      //zero keeps it open until it is dismissed
      _manager?.Show(content, NotificationType.Error, TimeSpan.Zero);
    }

    public void Clear()
    {
      _manager?.CloseAll();
    }
  }
}