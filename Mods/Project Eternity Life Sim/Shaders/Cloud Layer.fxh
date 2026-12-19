// One cloud layer shared by the sky and the surfaces under it, so each shadow lies under the cloud that casts it.
// Places are absolute world positions: a surface adds CloudAnchor to its anchored position.
float Cloud = 0.22;
float CloudTime;
// How far the layer has drifted with the wind, and its height in world units: 1200 m above sea level by default, at 32 units a metre.
float2 CloudDrift;
float CloudBase = 38400.0;
float2 CloudAnchor;

static const float CloudScale = 1.0 / 12000.0;

float CloudHash(float2 p)
{
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
}

float CloudNoise(float2 p)
{
    float2 cell = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = CloudHash(cell);
    float b = CloudHash(cell + float2(1, 0));
    float c = CloudHash(cell + float2(0, 1));
    float d = CloudHash(cell + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

// How thick the layer is over a place: 0 for clear sky, 1 where a cloud turns opaque, and more toward the core of a thick cloud.
// Detail fades the octaves past the third, which keeps far clouds from shimmering and lets shadows keep the same shapes.
float CloudDensity(float2 Place, int Octaves, float Detail)
{
    float2 p = (Place - CloudDrift) * CloudScale;
    float2 Warp = float2(CloudNoise(p * 0.5 + float2(3.1, 9.4)), CloudNoise(p * 0.5 + float2(7.7, 1.3))) - 0.5;
    p += Warp * 0.35;
    float Shape = 0.0;
    float Weight = 0.5;
    float Total = 0.0;
    [unroll]
    for (int O = 0; O < 5; O++)
    {
        if (O < Octaves)
        {
            float Kept = 1.0;
            if (O >= 3)
            {
                Kept = Detail;
            }

            Shape += (CloudNoise(p) - 0.5) * Weight * Kept;
            Total += Weight;
        }

        p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6) + float2(17.3, -4.1);
        Weight *= 0.55;
    }

    Shape = Shape / Total + 0.5;
    float Threshold = lerp(0.64, 0.3, saturate(Cloud));
    return max((Shape - Threshold) / lerp(0.12, 0.26, saturate(Cloud)), 0.0);
}
