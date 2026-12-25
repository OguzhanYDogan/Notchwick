// The open notch as one sheet of glass over a softened picture of the desktop behind it.
// Lengths are in device-independent pixels. Compile with build-shaders.ps1.
sampler2D Input : register(s0);
float4 Frame : register(c0);   // width, height of the picture; width, height of the notch (centred at the top)
float4 Tint : register(c1);    // theme colour and its amount
float4 Pointer : register(c2); // x, y, on (0/1), corner radius
float4 Theme : register(c3);   // light theme (0/1)

float3 src(float2 p) { return tex2Dlod(Input, float4(clamp(p / Frame.xy, 0.002, 0.998), 0, 0)).rgb; }

float4 main(float2 uv : TEXCOORD) : COLOR
{
    float2 p = uv * Frame.xy;
    // The top corners lie above the screen: the notch grows out of its edge.
    float r = Pointer.w;
    float2 halfSize = float2(Frame.z * 0.5, Frame.w * 0.5 + 30);
    float2 q = p - float2(Frame.x * 0.5, Frame.w * 0.5 - 30);
    float2 e = abs(q) - halfSize + r;
    float d = length(max(e, 0)) + min(max(e.x, e.y), 0) - r;
    float2 corner = max(e, 0);
    float2 n = sign(q) * (max(e.x, e.y) > 0 ? corner / max(length(corner), 0.001) : (e.x > e.y ? float2(1, 0) : float2(0, 1)));

    float u = 1 - saturate(-d / 20);
    float k = max(1 - u * u * u * u, 0.004);
    float h = pow(k, 0.25);
    float slope = min(u * u * u * h / k * 1.3, 6);
    float3 ray = refract(float3(0, 0, -1), normalize(float3(n * slope, 1)), 1 / 1.5);
    float2 bend = ray.xy / -ray.z * (h + 0.6) * 26 * smoothstep(0, 0.2, u);
    float3 c = float3(src(p + bend * 0.9).r, src(p + bend).g, src(p + bend * 1.1).b);
    c = lerp(c, Tint.rgb, Tint.a);

    // Only the stretch of the edge next to the cursor lights up (about 45 px each way); the rest stays quiet.
    float2 away = p - Pointer.xy;
    float near = exp(-dot(away, away) / 2000) * Pointer.z * step(2, p.y) * lerp(1, 0.5, Theme.x);
    c += near * (exp(d / 5) * 0.10 + exp(d / 0.9) * 0.45);
    float a = smoothstep(0.5, -0.5, d);
    return float4(saturate(c) * a, a);
}
