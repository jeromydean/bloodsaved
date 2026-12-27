using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;

namespace BloodSaved.Controls
{
  /// <summary>A frosted pane. <see cref="BloodGlass"/> paints the frosting behind it.</summary>
  public class GlassPanel : Border
  {
    private static readonly List<GlassPanel> s_attached = new();

    /// <summary>Every pane currently in a window. Only used on the UI thread.</summary>
    internal static IReadOnlyList<GlassPanel> Attached => s_attached;

    protected override Type StyleKeyOverride => typeof(GlassPanel);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
      base.OnAttachedToVisualTree(e);
      s_attached.Add(this);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
      s_attached.Remove(this);
      base.OnDetachedFromVisualTree(e);
    }
  }
}