using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;

namespace Notchwick.Effects;

/// <summary>The glass ring of a transfer around what its element draws (see Ring.hlsl).</summary>
public sealed class RingEffect : ShaderEffect
{
    private static readonly PixelShader Shader = ShaderSupport.Load("Ring");

    public static readonly DependencyProperty InputProperty = RegisterPixelShaderSamplerProperty("Input", typeof(RingEffect), 0);
    public static readonly DependencyProperty StateProperty = Constant(nameof(State), 0);
    public static readonly DependencyProperty LookProperty = Constant(nameof(Look), 1);
    public static readonly DependencyProperty TurnProperty = Constant(nameof(Turn), 2);
    public static readonly DependencyProperty AccentProperty = Constant(nameof(Accent), 3);
    public static readonly DependencyProperty Marks1Property = Constant(nameof(Marks1), 4);
    public static readonly DependencyProperty Marks2Property = Constant(nameof(Marks2), 5);
    public static readonly DependencyProperty Marks3Property = Constant(nameof(Marks3), 6);

    public Brush Input { get => (Brush)GetValue(InputProperty); set => SetValue(InputProperty, value); }
    /// <summary>Place on the ring, stretch, merge, grown (all 0–1).</summary>
    public Point4D State { get => (Point4D)GetValue(StateProperty); set => SetValue(StateProperty, value); }
    /// <summary>End (0–1), light theme (0/1), whether there are marks (0/1), size.</summary>
    public Point4D Look { get => (Point4D)GetValue(LookProperty); set => SetValue(LookProperty, value); }
    /// <summary>Sine and cosine of the place, direction of the light (x, y).</summary>
    public Point4D Turn { get => (Point4D)GetValue(TurnProperty); set => SetValue(TurnProperty, value); }
    /// <summary>Red, green, blue (0–1).</summary>
    public Point4D Accent { get => (Point4D)GetValue(AccentProperty); set => SetValue(AccentProperty, value); }
    /// <summary>Where files begin (0–1), four in each; unused ones repeat the first.</summary>
    public Point4D Marks1 { get => (Point4D)GetValue(Marks1Property); set => SetValue(Marks1Property, value); }
    public Point4D Marks2 { get => (Point4D)GetValue(Marks2Property); set => SetValue(Marks2Property, value); }
    public Point4D Marks3 { get => (Point4D)GetValue(Marks3Property); set => SetValue(Marks3Property, value); }

    public RingEffect()
    {
        PixelShader = Shader;
        foreach (var property in new[] { InputProperty, StateProperty, LookProperty, TurnProperty, AccentProperty, Marks1Property, Marks2Property, Marks3Property })
            UpdateShaderValue(property);
    }

    private static DependencyProperty Constant(string name, int register) => DependencyProperty.Register(
        name, typeof(Point4D), typeof(RingEffect), new UIPropertyMetadata(new Point4D(), PixelShaderConstantCallback(register)));
}
