// The transfer ring: one closed tube of glass that fills with colour, a glass bead at the head of the colour, and a
// glass disc in the middle that reaches out to the bead after each file. The element's own drawing (icon, percentage)
// lies under the disc. Lengths are in device-independent pixels from the centre; colours are premultiplied.
// The same sum is done for four points at once (a float4 holds one coordinate of each): that keeps it short enough
// for shader 3.0. Compile with build-shaders.ps1.
sampler2D Input : register(s0);
float4 State : register(c0);  // place on the ring, stretch, merge, grown (all 0-1)
float4 Look : register(c1);   // end (0-1), light theme (0/1), whether there are marks (0/1), size
float4 Turn : register(c2);   // sine and cosine of the place, direction of the light (x, y)
float4 Accent : register(c3); // red, green, blue
float4 Marks1 : register(c4); // where files begin (0-1); unused ones repeat the first
float4 Marks2 : register(c5);
float4 Marks3 : register(c6);

static const float TAU = 6.2831853;

float ringRadius() { float f = Look.x; return lerp(lerp(52, 84, State.w), 50, f * f * (3 - 2 * f)); }

float4 toMarks(float4 t, float4 marks)
{
    float4 a = min(abs(frac(t - marks.x + 0.5) - 0.5), abs(frac(t - marks.y + 0.5) - 0.5));
    float4 b = min(abs(frac(t - marks.z + 0.5) - 0.5), abs(frac(t - marks.w + 0.5) - 0.5));
    return min(a, b);
}

// The tube at four points: how much white, how much accent colour, how opaque
void tube(float4 x, float4 y, out float4 white, out float4 colour, out float4 alpha)
{
    float R = ringRadius(), lite = Look.y;
    float4 r = max(sqrt(x * x + y * y), 0.001), t = frac(atan2(x, -y) / TAU);

    // Thinner where one file ends and the next begins
    float4 away = min(min(toMarks(t, Marks1), toMarks(t, Marks2)), toMarks(t, Marks3)) * TAU * R;
    float4 w = 7 * (1 - 0.52 * Look.z * exp(-away * away / 26));
    float4 off = r - R, dist = abs(off) - w, cover = smoothstep(0.6, -0.6, dist);

    // Empty glass: a thin shade, lit on the side that faces the light and where the light leaves again
    float4 toLight = (x * Turn.z + y * Turn.w) / r, side = toLight * sign(off);
    float4 rim = smoothstep(0.35, 1, abs(off / w)) * (0.62 * pow(max(side, 0), 2) + 0.3 * pow(max(-side, 0), 2));
    white = ((1 - lite) * 0.1 + rim * lerp(0.8, 0.9, lite)) * cover;
    alpha = max(0.1, rim * 0.9) * cover;

    // The colour inside it, brightest right behind the bead
    float4 inner = w - 1.7, behind = (State.x - t) * TAU * R, along = t * TAU * R;
    float closed = smoothstep(0.985, 1, State.x);
    float4 cap = min(along - inner, 0) * (1 - closed);
    float4 fill = smoothstep(0.6, -0.6, sqrt(cap * cap + off * off) - inner) * smoothstep(-7, 6, behind);
    float4 u = off / inner, dome = 1 - u * u, streak = (u - 0.42 * sign(toLight)) / 0.22;
    float4 shine = 0.3 * exp(-max(behind, 0) / 34) * dome + 0.32 * exp(-streak * streak) * smoothstep(0, 0.4, abs(toLight)) * (0.35 + 0.65 * abs(toLight));
    white = lerp(white, shine, fill);
    colour = (0.8 + 0.2 * dome) * fill;
    alpha = lerp(alpha, 1, fill);

    // It shines a little beyond the glass
    float4 glow = exp(-max(dist, 0) / 4.5) * lerp(0.2, 0.12, lite) * smoothstep(-2, 8, behind)
        * lerp(smoothstep(0, 12, along), 1, closed) * (1 - cover);
    colour += glow;
    alpha = max(alpha, glow);

    float fade = State.w * (1 - smoothstep(0.35, 0.95, Look.x));
    white *= fade; colour *= fade; alpha *= fade;
}

float3 spectrum(float a) { return 0.55 + 0.45 * cos(TAU * (float3(0, 0.33, 0.67) + a)); }

float4 main(float2 uv : TEXCOORD) : COLOR
{
    float size = Look.w, lite = Look.y, end = Look.x, stretch = State.y, merge = State.z;
    float2 p = (uv - 0.5) * size, light = Turn.zw;
    float2 bead = float2(Turn.x, -Turn.y) * lerp(ringRadius() - 7 * merge, 0, smoothstep(0.1, 0.75, end));

    // Distance to the glass at: here, a little above (for the shadow), a step to the right, a step down
    float4 x = p.x + float4(0, 0, 0.5, 0), y = p.y + float4(0, -2.5, 0, 0.5);
    float4 dx = x - bead.x, dy = y - bead.y;
    float2 reach = float2(14 + 9 * stretch, 12.8 - 2 * stretch) * lerp(0.4, 1, State.w);
    float corner = min(reach.x, reach.y);
    float4 q1 = abs(dx * Turn.y + dy * Turn.x) - reach.x + corner, q2 = abs(dx * Turn.x - dy * Turn.y) - reach.y + corner;
    float4 m1 = max(q1, 0), m2 = max(q2, 0);
    float4 toBead = sqrt(m1 * m1 + m2 * m2) + min(max(q1, q2), 0) - corner;
    float4 toDisc = sqrt(x * x + y * y) - 56 - 2.2 * sin(end * 3.14) - 1.2 * merge;
    // Close to each other the two flow together
    float k = 9 + 46 * max(merge, smoothstep(0, 0.3, end));
    float4 join = max(k - abs(toBead - toDisc), 0) / k;
    float4 dist = min(toBead, toDisc) - join * join * k * 0.25;
    float d = dist.x;
    float2 n = dist.zw - d;
    n /= max(length(n), 0.0001);

    // Convex edge: Snell's law through glass (n = 1.5). The bead is thicker and magnifies.
    float isBead = smoothstep(9, -9, toBead.x - toDisc.x);
    float bezel = lerp(15, 11, isBead), thick = lerp(16, 13, isBead);
    float u = 1 - saturate(-d / bezel), flat = max(1 - u * u * u * u, 0.004), h = pow(flat, 0.25);
    float slope = min(u * u * u * h / flat * thick / bezel, 6);
    float3 ray = refract(float3(0, 0, -1), normalize(float3(n * slope, 1)), 1 / 1.5);
    float2 bend = ray.xy / -ray.z * (h + 0.6) * thick;
    float2 at = lerp(p, bead + (p - bead) / 1.2, isBead);
    float split = 0.13 + 0.3 * stretch + 0.2 * merge;

    // Red, green and blue are bent differently; the fourth point is the plain ring here
    float4 how = float4(1 - split, 1, 1 + split, 0);
    float4 sx = float4(at.xxx + bend.x * how.xyz, p.x), sy = float4(at.yyy + bend.y * how.xyz, p.y);
    float4 white, colour, alpha;
    tube(sx, sy, white, colour, alpha);
    float4 outside = float4(white.w + colour.w * Accent.rgb, alpha.w);

    float4 r = tex2Dlod(Input, float4(float2(sx.x, sy.x) / size + 0.5, 0, 0));
    float4 g = tex2Dlod(Input, float4(float2(sx.y, sy.y) / size + 0.5, 0, 0));
    float4 b = tex2Dlod(Input, float4(float2(sx.z, sy.z) / size + 0.5, 0, 0));
    float3 ink = float3(r.a, g.a, b.a);
    float3 seen = (white.xyz + colour.xyz * Accent.rgb) * (1 - ink) + float3(r.r, g.g, b.b);
    float3 solid = alpha.xyz * (1 - ink) + ink;
    float4 glass = float4(seen, max(solid.x, max(solid.y, solid.z)));

    glass += lerp(0.075, 0.3, lite) * (1 - glass.a);
    glass.rgb *= 1 - lerp(0.2, 0.12, lite) * exp(d / 3);
    float front = pow(max(dot(n, light), 0), 2.5), back = pow(max(dot(n, -light), 0), 2.5);
    float3 hue = lerp(1, spectrum(n.x * 0.3 + n.y * 0.2 + d * 0.05), 0.2 + 0.45 * stretch + 0.3 * merge);
    float2 spot = p - bead - light * 6;
    float3 lit = hue * (exp(d / 1.05) * (0.2 + 0.85 * front + 0.5 * back) + exp(d / 5) * (0.2 * front + 0.13 * back))
        + 0.5 * isBead * exp(-dot(spot, spot) / 7);
    // The ring's colour reaches into the glass next to it
    float3 shine = Accent.rgb * exp(-length(p - bead) / 22) * (1 - 0.6 * isBead) * (0.3 + 0.5 * merge) * lerp(1, 0.5, lite) * State.w;
    float3 more = lit + shine;
    glass.rgb += more;
    glass.a = saturate(max(glass.a, max(glass.r, max(glass.g, glass.b)))); // or the brightest channel would be cut off and shift the hue

    // The end: the colour spreads through the disc from where the bead sank in
    float spread = smoothstep(-5, 5, smoothstep(0.25, 0.95, end) * 132 - length(p + float2(0, 56))) * step(0.02, end);
    glass = lerp(glass, float4(Accent.rgb * (0.94 + 0.1 * dot(n, light) * exp(d / 9)) + lit * 0.5 * (1 - end), 1), spread);

    float shadow = lerp(0.34, 0.16, lite) * exp(-max(dist.y, 0) / 5) * smoothstep(-1, 1, d);
    outside = float4(outside.rgb * (1 - shadow), outside.a * (1 - shadow) + shadow);
    float4 result = lerp(outside, saturate(glass), smoothstep(0.55, -0.55, d));
    return float4(min(result.rgb, result.a), result.a);
}
