using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using BloodSaved.Parsing.Enums;

namespace BloodSaved.Controls
{
  /// <summary>A lancet window whose panes light up from the bottom as <see cref="Fraction"/> grows.</summary>
  public class StainedGlassWindow : Control
  {
    private const int Columns = 4;
    private const int Rows = 6;
    private const double DesignWidth = 62d;
    private const double DesignHeight = 104d;

    public static readonly StyledProperty<double> FractionProperty =
      AvaloniaProperty.Register<StainedGlassWindow, double>(nameof(Fraction));

    public static readonly StyledProperty<ItemCategory> CategoryProperty =
      AvaloniaProperty.Register<StainedGlassWindow, ItemCategory>(nameof(Category), ItemCategory.ConjureShards);

    private static readonly Geometry s_arch = Geometry.Parse("M0,104 V42 C0,22 14,8 31,0 C48,8 62,22 62,42 V104 Z");
    private static readonly IBrush s_lead = new SolidColorBrush(Color.FromRgb(5, 4, 9)).ToImmutable();
    private static readonly IPen s_leadPen = new Pen(s_lead, 2).ToImmutable();

    //the first color is an unlit pane, the others are shades of a lit one
    private static readonly Dictionary<ItemCategory, IBrush[]> s_palettes = new()
    {
      [ItemCategory.ConjureShards] = Palette("#2b0b11", "#8f1420", "#cf2a35", "#f2606a"),
      [ItemCategory.ManipulativeShards] = Palette("#0b1530", "#1c419c", "#3570dc", "#7fb0ff"),
      [ItemCategory.DirectionalShards] = Palette("#1d0d30", "#5a2496", "#8a46d0", "#bd8bf2"),
      [ItemCategory.PassiveShards] = Palette("#2b1f08", "#a26f10", "#dba02a", "#ffd877"),
      [ItemCategory.FamiliarShards] = Palette("#08241a", "#116848", "#22a06f", "#6fdcab"),
      [ItemCategory.SkillShards] = Palette("#1c1d24", "#6b6f80", "#a2a7b8", "#e2e5f0")
    };

    static StainedGlassWindow()
    {
      AffectsRender<StainedGlassWindow>(FractionProperty, CategoryProperty);
    }

    public double Fraction
    {
      get => GetValue(FractionProperty);
      set => SetValue(FractionProperty, value);
    }

    public ItemCategory Category
    {
      get => GetValue(CategoryProperty);
      set => SetValue(CategoryProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
      return new Size(DesignWidth, DesignHeight);
    }

    public override void Render(DrawingContext context)
    {
      if (!s_palettes.TryGetValue(Category, out IBrush[]? palette))
      {
        return;
      }

      int seed = (int)Category * 31 + 5;
      List<Point[]> panes = CreatePanes(seed);
      int litCount = Fraction > 0 ? Math.Max(1, (int)Math.Round(Fraction * panes.Count)) : 0;

      using (context.PushGeometryClip(s_arch))
      {
        context.FillRectangle(s_lead, new Rect(0, 0, DesignWidth, DesignHeight));
        for (int i = 0; i < panes.Count; i++)
        {
          IBrush brush = i < litCount ? palette[1 + (int)(Noise(seed + i * 3) * 3)] : palette[0];
          context.DrawGeometry(brush, s_leadPen, new PolylineGeometry(panes[i], true));
        }
      }
    }

    //the noise is fixed per category, so a window always has the same shape
    private static List<Point[]> CreatePanes(int seed)
    {
      Point[,] corners = new Point[Columns + 1, Rows + 1];
      for (int y = 0; y <= Rows; y++)
      {
        for (int x = 0; x <= Columns; x++)
        {
          double offsetX = x % Columns != 0 ? (Noise(seed + x + y * 9) - .5) * 9 : 0;
          double offsetY = y % Rows != 0 ? (Noise(seed + x * 5 + y * 3 + 50) - .5) * 11 : 0;
          corners[x, y] = new Point(x * DesignWidth / Columns + offsetX, y * DesignHeight / Rows + offsetY);
        }
      }

      List<Point[]> panes = new();
      for (int y = Rows - 1; y >= 0; y--)
      {
        for (int x = 0; x < Columns; x++)
        {
          Point a = corners[x, y];
          Point b = corners[x + 1, y];
          Point c = corners[x + 1, y + 1];
          Point d = corners[x, y + 1];
          if (Noise(seed + x * 7 + y * 13) > .5)
          {
            panes.Add([a, c, d]);
            panes.Add([a, b, c]);
          }
          else
          {
            panes.Add([b, c, d]);
            panes.Add([a, b, d]);
          }
        }
      }

      return panes;
    }

    private static double Noise(double value)
    {
      double x = Math.Sin(value * 91.7 + 4.1) * 9301.7;
      return x - Math.Floor(x);
    }

    private static IBrush[] Palette(params string[] colors)
    {
      return Array.ConvertAll(colors, color => (IBrush)new SolidColorBrush(Color.Parse(color)).ToImmutable());
    }
  }
}