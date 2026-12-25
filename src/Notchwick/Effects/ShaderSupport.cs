using System.Windows.Media;
using System.Windows.Media.Effects;

namespace Notchwick.Effects;

/// <summary>What the glass effects share: loading, and whether this machine draws them.</summary>
public static class ShaderSupport
{
    /// <summary>False without graphics acceleration (some virtual machines and remote sessions): shader 3.0 then draws nothing.</summary>
    public static bool IsAvailable => RenderCapability.Tier >> 16 >= 2 && RenderCapability.IsPixelShaderVersionSupported(3, 0);

    internal static PixelShader Load(string name)
    {
        var shader = new PixelShader { UriSource = new Uri($"pack://application:,,,/Notchwick;component/Effects/{name}.ps") };
        shader.Freeze();
        return shader;
    }
}
