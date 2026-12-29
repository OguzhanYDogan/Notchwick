using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;

namespace Notchwick.Effects;

/// <summary>Two glass lenses over an element: they bend what is under them (see Lens.hlsl).</summary>
public sealed class LensEffect : ShaderEffect
{
    private static readonly PixelShader Shader = ShaderSupport.Load("Lens");

    public static readonly DependencyProperty InputProperty = RegisterPixelShaderSamplerProperty("Input", typeof(LensEffect), 0);
    public static readonly DependencyProperty FrameProperty = Constant(nameof(Frame), 0);
    public static readonly DependencyProperty BeadProperty = Constant(nameof(Bead), 1);
    public static readonly DependencyProperty BeadMoveProperty = Constant(nameof(BeadMove), 2);
    public static readonly DependencyProperty RowProperty = Constant(nameof(Row), 3);
    public static readonly DependencyProperty RowMoveProperty = Constant(nameof(RowMove), 4);
    public static readonly DependencyProperty PointerProperty = Constant(nameof(Pointer), 5);

    public Brush Input { get => (Brush)GetValue(InputProperty); set => SetValue(InputProperty, value); }
    /// <summary>Width, height, light theme (0/1), where the pill's area begins (y).</summary>
    public Point4D Frame { get => (Point4D)GetValue(FrameProperty); set => SetValue(FrameProperty, value); }
    /// <summary>The thick lens: centre x, y, half width, half height; no width hides it.</summary>
    public Point4D Bead { get => (Point4D)GetValue(BeadProperty); set => SetValue(BeadProperty, value); }
    /// <summary>Direction × energy (x, y), energy (0–1), magnification.</summary>
    public Point4D BeadMove { get => (Point4D)GetValue(BeadMoveProperty); set => SetValue(BeadMoveProperty, value); }
    /// <summary>The flat lens, as <see cref="Bead"/>.</summary>
    public Point4D Row { get => (Point4D)GetValue(RowProperty); set => SetValue(RowProperty, value); }
    /// <summary>As <see cref="BeadMove"/>.</summary>
    public Point4D RowMove { get => (Point4D)GetValue(RowMoveProperty); set => SetValue(RowMoveProperty, value); }
    /// <summary>Cursor x, y, and how much it lights the rims (0–1), and the corner radius of the flat lens (0: round ends).</summary>
    public Point4D Pointer { get => (Point4D)GetValue(PointerProperty); set => SetValue(PointerProperty, value); }

    public LensEffect()
    {
        PixelShader = Shader;
        UpdateShaderValue(InputProperty);
        UpdateShaderValue(FrameProperty);
        UpdateShaderValue(BeadProperty);
        UpdateShaderValue(BeadMoveProperty);
        UpdateShaderValue(RowProperty);
        UpdateShaderValue(RowMoveProperty);
        UpdateShaderValue(PointerProperty);
    }

    private static DependencyProperty Constant(string name, int register) => DependencyProperty.Register(
        name, typeof(Point4D), typeof(LensEffect), new UIPropertyMetadata(new Point4D(), PixelShaderConstantCallback(register)));
}
