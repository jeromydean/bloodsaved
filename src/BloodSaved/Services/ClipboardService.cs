using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input.Platform;

namespace BloodSaved.Services
{
  public class ClipboardService : IClipboardService
  {
    public async Task SetTextAsync(string text)
    {
      if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktopApp
        && desktopApp.MainWindow?.Clipboard is IClipboard clipboard)
      {
        await clipboard.SetTextAsync(text);
        return;
      }

      throw new InvalidOperationException("The clipboard is not available.");
    }
  }
}