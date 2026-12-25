using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;

namespace Notchwick.Effects;

/// <summary>The open notch as a sheet of glass over a picture of the desktop (see Glass.hlsl).</summary>
public sealed class GlassEffect : ShaderEffect
{
    private static readonly PixelShader Shader = ShaderSupport.Load("Glass");

    public static readonly DependencyProperty InputProperty = RegisterPixelShaderSamplerProperty("Input", typeof(GlassEffect), 0);
    public static readonly DependencyProperty FrameProperty = Constant(nameof(Frame), 0);
    public static readonly DependencyProperty TintProperty = Constant(nameof(Tint), 1);
    public static readonly DependencyProperty PointerProperty = Constant(nameof(Pointer), 2);
    public static readonly DependencyProperty ThemeProperty = Constant(nameof(Theme), 3);

    public Brush Input { get => (Brush)GetValue(InputProperty); set => SetValue(InputProperty, value); }
    /// <summary>Width and height of the picture, then of the notch.</summary>
    public Point4D Frame { get => (Point4D)GetValue(FrameProperty); set => SetValue(FrameProperty, value); }
    /// <summary>Theme colour (0–1 each) and its amount.</summary>
    public Point4D Tint { get => (Point4D)GetValue(TintProperty); set => SetValue(TintProperty, value); }
    /// <summary>Cursor x, y, whether it is over the notch (0/1), and the corner radius.</summary>
    public Point4D Pointer { get => (Point4D)GetValue(PointerProperty); set => SetValue(PointerProperty, value); }
    /// <summary>Light theme (0/1).</summary>
    public Point4D Theme { get => (Point4D)GetValue(ThemeProperty); set => SetValue(ThemeProperty, value); }

    public GlassEffect()
    {
        PixelShader = Shader;
        UpdateShaderValue(InputProperty);
        UpdateShaderValue(FrameProperty);
        UpdateShaderValue(TintProperty);
        UpdateShaderValue(PointerProperty);
        UpdateShaderValue(ThemeProperty);
    }

    private static DependencyProperty Constant(string name, int register) => DependencyProperty.Register(
        name, typeof(Point4D), typeof(GlassEffect), new UIPropertyMetadata(new Point4D(), PixelShaderConstantCallback(register)));
}
