using Avalonia.Controls;

namespace BloodSaved.Services
{
  public interface INotificationService
  {
    /// <summary>Sets the window that shows the notifications. Call it before the window opens.</summary>
    void Attach(TopLevel host);

    /// <summary>Shows a message that disappears by itself.</summary>
    void ShowSuccess(string title, string message);

    /// <summary>Shows a message that stays until the user dismisses it.</summary>
    void ShowError(string title, string message);

    /// <summary>Removes messages that no longer apply, such as an error from an earlier attempt.</summary>
    void Clear();
  }
}