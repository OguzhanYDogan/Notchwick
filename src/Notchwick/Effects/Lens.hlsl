// Up to two glass lenses over whatever they sit on: a bead (thick, magnifies) and a pill (flat, marks a choice).
// Lengths are in device-independent pixels. Colours are premultiplied. Compile with build-shaders.ps1.
sampler2D Input : register(s0);
float4 Frame : register(c0);    // width, height, light theme (0/1), where the pill's area begins (y)
float4 Bead : register(c1);     // centre x, y, half width, half height (0 = hidden)
float4 BeadMove : register(c2); // direction × energy (x, y), energy (0-1), magnification
float4 Row : register(c3);
float4 RowMove : register(c4);
float4 Pointer : register(c5);  // cursor x, y, how much it lights (0-1), corner radius of the pill (0 = round ends)

float4 src(float2 p) { return tex2Dlod(Input, float4(p / Frame.xy, 0, 0)); }

float4 over(float4 c, float3 colour, float a) { a = saturate(a); return c * (1 - a) + float4(colour * a, a); }

float3 spectrum(float a) { return 0.55 + 0.45 * cos(6.283 * (float3(0, 0.33, 0.67) + a)); }

float4 lens(float4 c, float2 p, float4 L, float2 v, float energy, float zoom, float bezel, float thick, float glow, float corner)
{
    float r = min(min(L.z, L.w), corner);
    float2 q = p - L.xy, core = L.zw - r;
    float2 near = q - clamp(q, -core, core);
    float dist = length(near), d = dist - r;
    float2 n = near / max(dist, 0.001);
    float outside = smoothstep(-0.5, 0.5, d);

    // Light thrown behind a moving lens, and its shadow
    float2 back = q + v * 14; back -= clamp(back, -core, core);
    float trail = max(length(back) - r, 0) / 8;
    c = over(c, spectrum(dot(q, v) * 0.03 + 0.1), exp(-trail * trail) * energy * glow * outside);
    float2 below = q - float2(0, 1.5); below -= clamp(below, -core, core);
    c = over(c, 0, 0.24 * exp(-max(length(below) - r, 0) / 3) * outside * (zoom - 1) * 8);

    // Convex rim: Snell's law through glass (n = 1.5); flat, so undistorted, away from the edge
    float u = 1 - saturate(-d / bezel);
    float k = max(1 - u * u * u * u, 0.004);
    float h = pow(k, 0.25);
    float slope = min(u * u * u * h / k * thick / bezel, 6);
    float3 ray = refract(float3(0, 0, -1), normalize(float3(n * slope, 1)), 1 / 1.5);
    float2 bend = ray.xy / -ray.z * (h + 0.6) * thick;
    float2 at = L.xy + q / zoom;
    float split = 0.1 + 0.3 * energy;
    float4 red = src(at + bend * (1 - split)), green = src(at + bend), blue = src(at + bend * (1 + split));
    float4 g = float4(red.r, green.g, blue.b, max(red.a, max(green.a, blue.a)));

    float lite = Frame.z;
    g = over(g, 1, 0.05);
    g = over(g, 0, lerp(0.10, 0.20, lite) * exp(d / 2.5));
    // A steady light from the upper left, and more only right next to the cursor
    float facing = abs(dot(n, float2(-0.59, -0.81))); facing *= facing * facing;
    float2 away = p - Pointer.xy;
    float close = exp(-dot(away, away) / 900) * Pointer.z;
    float lead = saturate(dot(n, v)); lead *= lead;
    float3 hue = lerp(1, spectrum(n.x * 0.3 + n.y * 0.2 + d * 0.05), saturate(0.12 + energy * 0.9));
    g = over(g, hue, exp(d / 1.1) * (0.20 + 0.4 * facing + 0.4 * close + 0.7 * lead) + exp(d / 4.5) * (facing * 0.06 + close * 0.08 + lead * 0.4));
    return lerp(g, c, outside);
}

float4 main(float2 uv : TEXCOORD) : COLOR
{
    float2 p = uv * Frame.xy;
    float4 c = src(p);
    float4 plain = c;
    c = lens(c, p, Bead, BeadMove.xy, BeadMove.z, BeadMove.w, 11, 11, 0.24, 999);
    c = lerp(plain, c, step(0.5, Bead.z));
    // The pill scrolls with the list, so it ends where the list does.
    float4 l = lens(c, p, Row, RowMove.xy, RowMove.z, RowMove.w, 5, 5, 0.07, Pointer.w > 0 ? Pointer.w : 999);
    return lerp(c, l, step(0.5, Row.z) * smoothstep(Frame.w - 2, Frame.w + 2, p.y));
}
