using System;
using System.Diagnostics;
using System.IO;
using Avalonia;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.Composition;
using Avalonia.Skia;
using SkiaSharp;

namespace BloodSaved.Controls
{
  /// <summary>Draws <see cref="BloodGlass"/> on the render thread.</summary>
  internal sealed class BloodGlassVisualHandler : CompositionCustomVisualHandler
  {
    public static readonly object StartMessage = new();
    public static readonly object StopMessage = new();

    private const double MaxPixelScale = 1.5d;
    private const float SoftwarePixelScale = .4f;
    private const int FrostDivisor = 4;
    private const float PaneCornerRadius = 3f;
    //the blood is already running when the window opens
    private const double StartSeconds = 60d;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(33);
    private static readonly SKColor s_fallbackColor = new(7, 7, 13);
    private static readonly SKColor s_paneTint = new(13, 10, 20, 168);

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private Rect[] _panes = Array.Empty<Rect>();
    private bool _running;
    private bool _loaded;
    private bool _frameDue = true;
    private TimeSpan _lastFrame;
    private TimeSpan _interval = s_frameInterval;

    private SKRuntimeEffect? _effect;
    private SKImage? _sharpImage;
    private SKImage? _frostImage;
    private SKShader? _sharpShader;
    private SKShader? _frostShader;

    private GRContext? _surfaceContext;
    private SKSurface? _sceneSurface;
    private SKSurface? _frostSurface;
    private SKImage? _scene;
    private SKImage? _frostedScene;

    public override void OnMessage(object message)
    {
      if (ReferenceEquals(message, StartMessage))
      {
        _running = true;
        RegisterForNextAnimationFrameUpdate();
      }
      else if (ReferenceEquals(message, StopMessage))
      {
        _running = false;
      }
      else if (message is Rect[] panes)
      {
        _panes = panes;
        Invalidate();
      }
    }

    public override void OnAnimationFrameUpdate()
    {
      if (!_running)
      {
        return;
      }

      if (_clock.Elapsed - _lastFrame >= _interval)
      {
        _frameDue = true;
        Invalidate();
      }

      RegisterForNextAnimationFrameUpdate();
    }

    public override void OnRender(ImmediateDrawingContext drawingContext)
    {
      if (drawingContext.TryGetFeature(typeof(ISkiaSharpApiLeaseFeature)) is not ISkiaSharpApiLeaseFeature feature)
      {
        return;
      }

      using (ISkiaSharpApiLease lease = feature.Lease())
      {
        SKCanvas canvas = lease.SkCanvas;
        SKRect bounds = new(0, 0, (float)EffectiveSize.X, (float)EffectiveSize.Y);
        if (bounds.Width < 1 || bounds.Height < 1)
        {
          return;
        }

        Load();
        if (_effect == null)
        {
          canvas.Clear(s_fallbackColor);
          return;
        }

        float scale = lease.GrContext == null
          ? SoftwarePixelScale
          : (float)Math.Clamp(canvas.TotalMatrix.ScaleX, 1d, MaxPixelScale);
        if (EnsureSurfaces(lease.GrContext, bounds, scale) || _frameDue)
        {
          RenderScene(scale);
        }

        DrawScene(canvas, bounds);
      }
    }

    private void Load()
    {
      if (_loaded)
      {
        return;
      }

      _loaded = true;
      using (Stream stream = AssetLoader.Open(new Uri("avares://BloodSaved/Assets/blood.sksl")))
      using (StreamReader reader = new(stream))
      {
        _effect = SKRuntimeEffect.CreateShader(reader.ReadToEnd(), out string errors);
        if (_effect == null)
        {
          Trace.TraceError($"The blood shader did not compile: {errors}");
          return;
        }
      }

      _sharpImage = LoadImage("castle-sharp.jpg");
      _frostImage = LoadImage("castle-frost.jpg");
      SKSamplingOptions sampling = new(SKFilterMode.Linear);
      _sharpShader = _sharpImage.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, sampling);
      _frostShader = _frostImage.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, sampling);
    }

    private static SKImage LoadImage(string name)
    {
      using (Stream stream = AssetLoader.Open(new Uri($"avares://BloodSaved/Assets/{name}")))
      {
        return SKImage.FromEncodedData(stream);
      }
    }

    //returns true when the surfaces are new and still empty
    private bool EnsureSurfaces(GRContext? context, SKRect bounds, float scale)
    {
      SKImageInfo sceneInfo = new((int)Math.Ceiling(bounds.Width * scale), (int)Math.Ceiling(bounds.Height * scale));
      if (_sceneSurface != null
        && ReferenceEquals(_surfaceContext, context)
        && _sceneSurface.Canvas.DeviceClipBounds.Size == sceneInfo.Size)
      {
        return false;
      }

      _scene?.Dispose();
      _frostedScene?.Dispose();
      _sceneSurface?.Dispose();
      _frostSurface?.Dispose();
      _scene = null;
      _frostedScene = null;

      SKImageInfo frostInfo = new(Math.Max(1, sceneInfo.Width / FrostDivisor), Math.Max(1, sceneInfo.Height / FrostDivisor));
      _surfaceContext = context;
      _sceneSurface = context == null ? SKSurface.Create(sceneInfo) : SKSurface.Create(context, true, sceneInfo);
      _frostSurface = context == null ? SKSurface.Create(frostInfo) : SKSurface.Create(context, true, frostInfo);
      return true;
    }

    private void RenderScene(float scale)
    {
      if (_sceneSurface == null || _frostSurface == null)
      {
        return;
      }

      TimeSpan started = _clock.Elapsed;
      _frameDue = false;
      _lastFrame = started;

      SKSizeI size = _sceneSurface.Canvas.DeviceClipBounds.Size;
      SKRuntimeEffectUniforms uniforms = new(_effect!)
      {
        ["R"] = new[] { (float)size.Width, (float)size.Height },
        ["S"] = scale,
        ["t"] = (float)(StartSeconds + started.TotalSeconds)
      };
      SKRuntimeEffectChildren children = new(_effect!)
      {
        ["sharpT"] = _sharpShader!,
        ["frostT"] = _frostShader!
      };

      using (SKShader shader = _effect!.ToShader(uniforms, children))
      using (SKPaint paint = new() { Shader = shader })
      {
        _sceneSurface.Canvas.DrawRect(0, 0, size.Width, size.Height, paint);
      }

      _scene?.Dispose();
      _scene = _sceneSurface.Snapshot();

      SKSizeI frostSize = _frostSurface.Canvas.DeviceClipBounds.Size;
      float sigma = 8f * scale / FrostDivisor;
      using (SKImageFilter blur = SKImageFilter.CreateBlur(sigma, sigma, SKShaderTileMode.Clamp))
      using (SKColorFilter dim = SKColorFilter.CreateColorMatrix(CreateDimMatrix(.5f, 1.3f)))
      using (SKPaint paint = new() { ImageFilter = blur, ColorFilter = dim })
      {
        _frostSurface.Canvas.DrawImage(_scene, new SKRect(0, 0, frostSize.Width, frostSize.Height),
          new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None), paint);
      }

      _frostedScene?.Dispose();
      _frostedScene = _frostSurface.Snapshot();

      //without a GPU a frame takes long enough to notice, so leave most of the time to the rest of the UI
      TimeSpan slowInterval = (_clock.Elapsed - started) * 6;
      _interval = slowInterval > s_frameInterval ? slowInterval : s_frameInterval;
    }

    private void DrawScene(SKCanvas canvas, SKRect bounds)
    {
      if (_scene == null || _frostedScene == null)
      {
        canvas.Clear(s_fallbackColor);
        return;
      }

      SKSamplingOptions sampling = new(SKFilterMode.Linear);
      canvas.DrawImage(_scene, bounds, sampling);

      using (SKPaint tint = new() { Color = s_paneTint })
      {
        foreach (Rect pane in _panes)
        {
          SKRect rect = new((float)pane.Left, (float)pane.Top, (float)pane.Right, (float)pane.Bottom);
          canvas.Save();
          using (SKRoundRect clip = new(rect, PaneCornerRadius))
          {
            canvas.ClipRoundRect(clip, SKClipOperation.Intersect, true);
          }
          canvas.DrawImage(_frostedScene, bounds, sampling);
          canvas.DrawRect(rect, tint);
          canvas.Restore();
        }
      }
    }

    private static float[] CreateDimMatrix(float brightness, float saturation)
    {
      float r = .2126f * (1 - saturation);
      float g = .7152f * (1 - saturation);
      float b = .0722f * (1 - saturation);
      return
      [
        brightness * (r + saturation), brightness * g, brightness * b, 0, 0,
        brightness * r, brightness * (g + saturation), brightness * b, 0, 0,
        brightness * r, brightness * g, brightness * (b + saturation), 0, 0,
        0, 0, 0, 1, 0
      ];
    }
  }
}