// The spray a fast hull throws up, drawn on the GPU. Each particle keeps a fixed random seed and belongs to one of the last places the hull passed;
// its own place comes from how long ago the hull threw it. Positions start from the world anchor.
float4x4 ViewProjection;
float3 Eye;
float3 CameraRight;
float3 CameraUp;
float Time;
// The hull's last places: where it was in xy, how high the water stood in z, and when it was there in w.
float4 Places[16];
// The way it went there in xy, its speed in z, and in w how hard it threw the water, from 0 to 1.
float4 Motions[16];
// Half the hull's width and length.
float2 HullHalf;
float FogStart = 520;
float FogSpan = 24000;
float3 FogColor;
#include "Screen Light.fxh"

float3 SkyLight;
float3 SunLight;
float3 SunDir = float3(0.35, 0.86, 0.25);

texture CloudMap;
sampler CloudSampler = sampler_state
{
    Texture = (CloudMap); MinFilter = Linear; MagFilter = Linear; MipFilter = Linear;
    AddressU = Clamp; AddressV = Clamp;
};

static const float Gravity = 314.0;
// How long the hull stays near one of its places before the next one.
static const float PlaceSeconds = 0.1;

struct SprayInput
{
    float4 Seed : TEXCOORD0;
    float2 Corner : TEXCOORD1;
};

struct SprayOutput
{
    float4 Clip : SV_Position;
    float2 Uv : TEXCOORD0;
    float4 Color : COLOR0;
};

float SprayHash(float N)
{
    return frac(sin(N) * 43758.5453);
}

SprayOutput SprayVS(SprayInput input)
{
    SprayOutput output;
    float4 Seed = input.Seed;
    int PlaceIndex = (int)(Seed.w * 15.999);
    float4 Place = Places[PlaceIndex];
    float4 Motion = Motions[PlaceIndex];
    // The same particle does not leave the same way from one place to the next.
    float Turn = SprayHash(Place.w * 7.13 + PlaceIndex * 3.1);
    float4 Pick = frac(float4(Seed.xyz, SprayHash(Seed.x * 71.3 + Seed.y * 13.1 + Seed.z * 5.7)) + Turn * float4(1.0, 1.7, 2.3, 3.1));
    float4 Shape = frac(Pick.wxyz * float4(17.0, 23.0, 31.0, 41.0));
    float Leaves = Pick.x * PlaceSeconds;
    float Age = Time - Place.w - Leaves;
    float Speed = Motion.z;
    float2 Ahead = Motion.xy;
    float2 Right = float2(-Ahead.y, Ahead.x);
    float Side = Pick.y < 0.5 ? -1.0 : 1.0;
    // Most of it leaves the bow in a sheet to each side, and the rest boils up behind the stern.
    float Stern = step(0.78, Shape.x);
    float2 From = Place.xy + Ahead * (Speed * Leaves + HullHalf.y * lerp(lerp(1.05, -0.1, Shape.y * Shape.y), -1.05, Stern));
    From += Right * Side * HullHalf.x * lerp(1.02, Shape.y * 0.8, Stern);
    float Push = lerp(0.55, 1.0, Shape.z);
    // Higher than this limit, the spray would still be up when a newer place takes its slot.
    float Rise = min(Speed * lerp(lerp(0.1, 0.34, Shape.w * Shape.w), lerp(0.14, 0.4, Shape.w), Stern) * Push, 210.0);
    float2 Thrown = Right * Side * Speed * lerp(lerp(0.16, 0.42, Shape.z), 0.05, Stern);
    Thrown += Ahead * Speed * lerp(lerp(0.12, 0.5, Pick.z), 0.3, Stern);
    // The air slows the drops sideways, the finest the most.
    float Drag = lerp(1.0, 2.6, Pick.w);
    float Carried = (1.0 - exp(-Drag * Age)) / Drag;
    float Height = Rise * Age - 0.5 * Gravity * Age * Age;
    float Life = 2.0 * Rise / Gravity + 0.12;
    float Passed = saturate(Age / Life);
    float Strength = Motion.w;
    float Shown = step(0.0, Age) * step(Age, Life) * step(frac(Pick.y * 57.0), Strength) * smoothstep(0.0, 0.05, Age) * (1.0 - Passed * Passed);
    // Most of it hangs together as a thin sheet, and the rest flies off as small thick drops.
    float Drops = step(0.7, Pick.w);
    float Radius = HullHalf.x * lerp(lerp(0.2, 0.4, Shape.w) * (0.6 + 1.5 * sqrt(Passed)), lerp(0.05, 0.1, Shape.w), Drops) * step(0.001, Shown);
    float3 Center = float3(From.x + Thrown.x * Carried, Place.z + 1.0 + Height, From.y + Thrown.y * Carried);
    // Each particle stretches along the way it flies across the view.
    float2 Drift = Thrown * exp(-Drag * Age);
    float3 Flight = float3(Drift.x, Rise - Gravity * Age, Drift.y);
    float2 Seen = float2(dot(Flight, CameraRight), dot(Flight, CameraUp));
    float SeenSpeed = max(length(Seen), 0.01);
    Seen /= SeenSpeed;
    float2 Corner = Seen * input.Corner.y * (1.0 + saturate(SeenSpeed / 200.0) * 1.3) + float2(-Seen.y, Seen.x) * input.Corner.x;
    float3 World = Center + (CameraRight * Corner.x + CameraUp * Corner.y) * Radius;
    float S;
    float C;
    sincos(Pick.z * 6.2832, S, C);
    float Distance = length(Center - Eye);
    float Fog = saturate((Distance - FogStart) / FogSpan);
    // Drops between the eye and the sun light up as they scatter it forward.
    float Glow = pow(saturate(dot((Center - Eye) / max(Distance, 0.001), normalize(SunDir))), 4.0);
    float3 Light = LightToScreen(SkyLight + SunLight * (saturate(SunDir.y) * 0.75 + 0.2 + Glow * 0.6));
    // Too close to the eye, one particle would cover the view.
    float Near = smoothstep(Radius, Radius * 3.0, Distance);
    output.Clip = mul(float4(World, 1), ViewProjection);
    output.Uv = float2(input.Corner.x * C - input.Corner.y * S, input.Corner.x * S + input.Corner.y * C) * 0.5 + 0.5;
    output.Color = float4(lerp(float3(0.86, 0.91, 0.94) * Light, FogColor, Fog * Fog), Shown * Near * lerp(lerp(0.24, 0.1, Shape.w), 0.7, Drops) * (1.0 - Fog * 0.7));
    return output;
}

float4 SprayPS(SprayOutput input) : SV_Target0
{
    // Fades out before the edges of the quad, which would show as squares once the texture blurs.
    float2 Corner = input.Uv * 2.0 - 1.0;
    float Round = smoothstep(0.0, 0.5, 1.0 - dot(Corner, Corner));
    float Alpha = tex2D(CloudSampler, input.Uv).a * Round * input.Color.a;
    return float4(input.Color.rgb * Alpha, Alpha);
}

technique Spray
{
    pass
    {
        VertexShader = compile vs_4_0 SprayVS();
        PixelShader = compile ps_4_0 SprayPS();
    }
}
