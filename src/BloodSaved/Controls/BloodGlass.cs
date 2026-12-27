using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Rendering.Composition;

namespace BloodSaved.Controls
{
  /// <summary>
  /// The window backdrop: blood running down glass in front of the castle, with a frosted copy
  /// under every <see cref="GlassPanel"/> of the same window.
  /// </summary>
  public class BloodGlass : Control
  {
    private CompositionCustomVisual? _visual;
    private TopLevel? _topLevel;
    private Rect[] _panes = Array.Empty<Rect>();

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
      base.OnAttachedToVisualTree(e);

      Compositor? compositor = ElementComposition.GetElementVisual(this)?.Compositor;
      _topLevel = TopLevel.GetTopLevel(this);
      if (compositor == null || _topLevel == null)
      {
        return;
      }

      _visual = compositor.CreateCustomVisual(new BloodGlassVisualHandler());
      ElementComposition.SetElementChildVisual(this, _visual);
      UpdateSize();
      _visual.SendHandlerMessage(BloodGlassVisualHandler.StartMessage);
      _topLevel.LayoutUpdated += TopLevelLayoutUpdated;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
      if (_topLevel != null)
      {
        _topLevel.LayoutUpdated -= TopLevelLayoutUpdated;
        _topLevel = null;
      }

      _visual?.SendHandlerMessage(BloodGlassVisualHandler.StopMessage);
      ElementComposition.SetElementChildVisual(this, null);
      _visual = null;
      _panes = Array.Empty<Rect>();
      base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
      base.OnPropertyChanged(change);
      if (change.Property == BoundsProperty)
      {
        UpdateSize();
      }
    }

    private void UpdateSize()
    {
      if (_visual != null)
      {
        _visual.Size = new Vector(Bounds.Width, Bounds.Height);
      }
    }

    private void TopLevelLayoutUpdated(object? sender, EventArgs e)
    {
      List<Rect> panes = new();
      foreach (GlassPanel panel in GlassPanel.Attached)
      {
        if (panel.IsEffectivelyVisible
          && TopLevel.GetTopLevel(panel) == _topLevel
          && panel.TranslatePoint(default, this) is Point origin)
        {
          panes.Add(new Rect(origin, panel.Bounds.Size));
        }
      }

      if (!panes.SequenceEqual(_panes))
      {
        _panes = panes.ToArray();
        _visual?.SendHandlerMessage(_panes);
      }
    }
  }
}