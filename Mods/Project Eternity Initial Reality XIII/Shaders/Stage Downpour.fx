// The rain that falls around the camera, and the drops it leaves on the lens.

cbuffer Frame
{
    float4x4 ViewProjection;
    float4 CameraPosition;
    // The size of the block of rain around the camera, then how far the drops have fallen.
    float4 RainBlock;
    // Where the drops fall, then how long their trail is.
    float4 Fall;
    // Half of the width of a trail in metres, the least it has for each metre from the camera, then how much it shows.
    float4 Trail;
    float4 RainColor;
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

struct RainInput
{
    // Where the drop is in the block of rain, each number from 0 to 1.
    float3 Place : POSITION0;
    // Which side of the trail, how far along it, then two numbers drawn by lot.
    float4 Corner : TEXCOORD0;
};

struct RainOutput
{
    float4 Position : SV_POSITION;
    float3 Look : TEXCOORD0;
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
    float3 Way = normalize(Fall.xyz + float3(Input.Corner.z - 0.5, 0, Input.Corner.w - 0.5) * 0.06);
    float3 Place = Input.Place * RainBlock.xyz + Fall.xyz * RainBlock.w * (1 + floor(Input.Corner.w * 3) * 0.25);
    float3 Around = Place - CameraPosition.xyz;
    Around -= RainBlock.xyz * floor(Around / RainBlock.xyz + 0.5);
    Place = CameraPosition.xyz + Around;

    float Distance = length(Around);
    float3 Across = normalize(cross(Way, Around));
    float Width = max(Trail.x, Trail.y * Distance);
    float3 Corner = Place + Way * (Input.Corner.y - 0.5) * Fall.w * (0.6 + Input.Corner.z * 0.8) + Across * Input.Corner.x * Width;

    float Strength = Trail.z * Trail.x / Width * (0.35 + 0.65 * Input.Corner.w);
    Strength *= smoothstep(0.5, 1.5, Distance) * saturate((1 - 2 * Distance / RainBlock.x) * 4);
    Strength *= step(ReadRoof(Place.xz), Place.y);
    Output.Look = float3(Input.Corner.xy, Strength);
    Output.Position = mul(float4(Corner, 1), ViewProjection);
    // A drop that is not seen has no size.
    Output.Position = lerp(float4(0, 0, 0, 1), Output.Position, step(0.001, Strength));
    return Output;
}

float4 RainPS(RainOutput Input) : SV_TARGET0
{
    float Shape = (1 - Input.Look.x * Input.Look.x) * saturate(sin(Input.Look.y * 3.14159) * 1.6);
    return float4(RainColor.rgb * DrawnLight.x, saturate(Input.Look.z * Shape));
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
    return float4(Drop.rgb * RainColor.rgb * DrawnLight.x, Drop.a * Input.Look.z);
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
