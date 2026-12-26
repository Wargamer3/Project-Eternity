// The rain that falls around the camera, and the drops it leaves on the lens.

cbuffer Frame
{
    float4x4 ViewProjection;
    float4 CameraPlace;
    // The way the camera looks.
    float4 CameraAhead;
    // The frame, then how much the rain shows.
    float4 RainTime;
    // The lowest corner of the box of the world that this rain fills, then its size.
    float4 RainBox;
    // Where this rain begins and ends in front of the camera, then 0 for the near one and 1 for the one behind.
    float4 RainPlace;
    // The corner of the picture of the roofs in the world, one over its size, then the height of its darkest dot.
    float4 RoofPlace;
    // How high the brightest dot is over the darkest one.
    float4 RoofHeight;
    float4 DrawnLight;
};

texture RoofPicture;
sampler RoofSampler = sampler_state
{
    Texture = <RoofPicture>;
    MinFilter = Point;
    MagFilter = Point;
    MipFilter = Point;
    AddressU = Clamp;
    AddressV = Clamp;
};

texture TrailPicture;
sampler TrailSampler = sampler_state
{
    Texture = <TrailPicture>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Clamp;
    AddressV = Wrap;
};

texture TrailNoisePicture;
sampler TrailNoiseSampler = sampler_state
{
    Texture = <TrailNoisePicture>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
};

texture DropPicture;
sampler DropSampler = sampler_state
{
    Texture = <DropPicture>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};

// The numbers of the effect of the game (we_wea07_rain), for the near rain then for the one behind it.
// How many frames a trail lives, how long it is in metres, how wide, then how bright.
static const float4 TrailLook[2] = { float4(5, 1.7, 0.00504, 0.7), float4(7, 1.5, 0.0108, 1) };
// The part of the picture that each trail shows: where the first one begins, how far the others are, how much of it, then how strong it is.
static const float4 TrailPart[2] = { float4(-0.053, 0.16, 0.08, 1), float4(0, 1, 0.8, 2) };
// How far the noise moves this part, which stretches some dashes and squeezes others; the near trails have none that shows. Then how big the noise is beside the trail.
static const float TrailNoise[2] = { 0, 0.4 };
static const float2 NoiseSize = float2(0.2, 2);
// The colour of the drops on the lens.
static const float3 DropColor = float3(0.72, 0.8, 0.84);
// The frames that a trail takes to appear and to go away.
static const float2 TrailFade = float2(2, 3);
// How much a trail can lean on each side.
static const float MostLean = 0.035;
// How far from the place where a rain begins, then from the one where it ends, it shows fully.
static const float2 PlaceFade = float2(0.5, 1);
// A trail that dies comes back elsewhere: these three numbers never bring it back to the same place.
static const float3 NextPlace = float3(0.7548777, 0.5698403, 0.3247180);

struct RainInput
{
    // Where the trail is in the box, each number from 0 to 1.
    float3 Place : POSITION0;
    // Which side of the trail, how far along it, then two numbers drawn by lot.
    float4 Corner : TEXCOORD0;
};

struct RainOutput
{
    float4 Position : SV_POSITION;
    // The place in the picture of the trails, then how strong it is and how bright.
    float4 Look : TEXCOORD0;
    // The place in the noise, how far it moves the first one, then how high this place is over the roof below it.
    float4 Noise : TEXCOORD1;
};

// The height of what covers a place; nothing is over what is outside of the picture.
float ReadRoof(float2 Place)
{
    float2 Uv = (Place - RoofPlace.xy) * RoofPlace.z;
    float4 Dot = tex2Dlod(RoofSampler, float4(Uv, 0, 0));
    float IsInside = step(0, min(min(Uv.x, Uv.y), min(1 - Uv.x, 1 - Uv.y)));
    float Height = RoofPlace.w + (Dot.g * 255 * 256 + Dot.b * 255) / 65535 * RoofHeight.x;
    return lerp(-10000, Height, IsInside * step(0.5, Dot.r));
}

RainOutput RainVS(RainInput Input)
{
    RainOutput Output;
    float4 Look = TrailLook[RainPlace.z];
    float4 Part = TrailPart[RainPlace.z];
    float Lives = RainTime.x / Look.x + Input.Corner.z;
    float Age = frac(Lives) * Look.x;
    // Each place is repeated from box to box: the one that is in this box does not move when the box does.
    float3 Place = Input.Place + floor(Lives) * NextPlace - RainBox.xyz / RainBox.w;
    float3 Middle = RainBox.xyz + frac(Place) * RainBox.w;

    // The trail follows the rain in the world and turns its flat side to the camera.
    float2 Lean = float2(Input.Corner.w, frac(Input.Corner.z * 7.31)) * 2 - 1;
    float3 Down = normalize(float3(Lean.x * MostLean, -1, Lean.y * MostLean));
    float3 Side = normalize(cross(Down, Middle - CameraPlace.xyz));
    float3 World = Middle + Side * (Input.Corner.x - 0.5) * Look.z + Down * (Input.Corner.y - 0.5) * Look.y;

    float Strength = Part.w * RainTime.y * saturate(Age / TrailFade.x) * saturate((Look.x - Age) / TrailFade.y);
    float Distance = dot(Middle - CameraPlace.xyz, CameraAhead.xyz);
    Strength *= saturate((Distance - RainPlace.x) / PlaceFade.x) * saturate((RainPlace.y - Distance) / PlaceFade.y);
    float Roof = ReadRoof(Middle.xz);
    Strength *= step(Roof, Middle.y + Look.y / 2);
    Output.Look = float4(lerp(0.16, 0.71, Input.Corner.x), Part.x + Input.Corner.w * Part.y + Input.Corner.y * Part.z, Strength, Look.w);
    Output.Noise = float4(Output.Look.xy * NoiseSize + float2(Input.Corner.z, 0), TrailNoise[RainPlace.z], World.y - Roof);
    Output.Position = mul(float4(World, 1), ViewProjection);
    // A trail that is not seen has no size.
    Output.Position = lerp(float4(0, 0, 0, 1), Output.Position, step(0.001, Strength));
    return Output;
}

float4 RainPS(RainOutput Input) : SV_TARGET0
{
    float2 Moved = (tex2D(TrailNoiseSampler, Input.Noise.xy).rg - 0.5) * Input.Noise.z;
    float4 Trail = tex2D(TrailSampler, Input.Look.xy + Moved);
    // It stops at the roof.
    return float4(Trail.rgb * Input.Look.w * DrawnLight.x, saturate(Trail.a * Input.Look.z) * step(0, Input.Noise.w));
}

struct DropInput
{
    float3 Place : POSITION0;
    float4 Uv : TEXCOORD0;
};

struct DropOutput
{
    float4 Position : SV_POSITION;
    float3 Look : TEXCOORD0;
};

DropOutput DropVS(DropInput Input)
{
    DropOutput Output;
    Output.Position = float4(Input.Place.xy, 0, 1);
    Output.Look = float3(Input.Uv.xy, Input.Place.z);
    return Output;
}

float4 DropPS(DropOutput Input) : SV_TARGET0
{
    float4 Drop = tex2D(DropSampler, Input.Look.xy);
    return float4(Drop.rgb * DropColor * DrawnLight.x, Drop.a * Input.Look.z);
}

technique Rain
{
    pass P0
    {
        VertexShader = compile vs_4_0 RainVS();
        PixelShader = compile ps_4_0 RainPS();
    }
}

technique LensDrop
{
    pass P0
    {
        VertexShader = compile vs_4_0 DropVS();
        PixelShader = compile ps_4_0 DropPS();
    }
}
