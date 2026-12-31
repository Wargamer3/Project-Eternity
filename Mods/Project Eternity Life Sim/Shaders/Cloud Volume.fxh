// The clouds of the sky with their height: a flat underside, and billows that rise over it where Cloud Layer.fxh says the layer is thick.
// Everything is in world units.
float CloudHeight = 18000.0;

// How far the puffs have risen through the clouds, which keeps changing their shapes.
float CloudRise;

// Over a cube that repeats, by Cloud Grain.fx: billows in red, puffs in green and soft swells in blue, each from 0 to 1.
Texture3D CloudGrain;
sampler3D CloudGrainSampler = sampler_state
{
    Texture = <CloudGrain>;
    MinFilter = Linear;
    MagFilter = Linear;
    MipFilter = Linear;
    AddressU = Wrap;
    AddressV = Wrap;
    AddressW = Wrap;
};

static const float BillowScale = 1.0 / 37000.0;
static const float PuffScale = 1.0 / 9100.0;
static const float WispScale = 1.0 / 2900.0;
// Far clouds gather into banks this wide, with clear sky between them, and rise less high: many small ones would crowd over the horizon.
static const float BankScale = 1.0 / 150000.0;

// How far the puffs push the sides of a cloud in and out.
static const float Bulge = 5500.0;

// How much cloud there is at a place, from 0 to 1. Up is how high over the underside it is, from 0 to 1, and Level the mipmap of the grain for its distance.
// Fine adds the small puffs, which the light on its way to a place can do without.
float CloudAmount(float3 World, float Up, int Octaves, float Far, float Level, bool Fine)
{
    Up /= lerp(1.0, 0.42, Far);
    if (Up <= 0.0 || Up >= 1.0)
    {
        return 0.0;
    }

    float3 Place = World - float3(CloudDrift.x, 0, CloudDrift.y);
    float3 Rising = Place - float3(0, CloudRise, 0);
    float3 Puff = tex3Dlod(CloudGrainSampler, float4(Rising.zyx * PuffScale + 0.31, Level)).rgb;
    // The heaps narrow as they rise, and only the thick parts of the layer rise high.
    float Layer = CloudDensity(World.xz + (Puff.rb - 0.5) * Bulge * saturate(Up * 6.0), Octaves, 0.0);
    // A closed sky has hardly any gap left, down to the horizon.
    float Closed = saturate((Cloud - 0.6) * 2.9);
    Layer += Closed * 0.9;
    if (Far > 0.0)
    {
        float2 Bank = Place.xz * BankScale;
        Layer = max(Layer + (CloudNoise(Bank) * 0.65 + CloudNoise(Bank * 2.3 + 5.7) * 0.35 - 0.56) * 6.5 * Far * (1.0 - Closed), 0.0);
    }

    float Room = saturate(Layer * 1.5 - Up * Up * 1.7 - Up * 0.35) * saturate(Up * 18.0);
    if (Room <= 0.01)
    {
        return 0.0;
    }

    float Billow = tex3Dlod(CloudGrainSampler, float4(Place * BillowScale, Level)).r;
    float Amount = saturate((lerp(Billow, 0.75, Far * 0.6) - (1.0 - Room) * 0.85) / max(Room * 1.3, 0.05));
    if (Amount <= 0.0)
    {
        return 0.0;
    }

    // Puffs, and smaller ones on them, are eaten out of its sides. The underside is torn into wisps instead.
    float Small = 0.42;
    if (Fine)
    {
        Small = tex3Dlod(CloudGrainSampler, float4(Rising.yxz * WispScale + 0.57, Level + 0.5)).g;
    }

    float Grain = Puff.g * 0.62 + Small * 0.38;
    Grain = lerp(1.0 - Grain, Grain, saturate(Up * 5.0));
    float Eaten = (1.0 - Grain) * lerp(0.6, 0.4, Far);
    return saturate((Amount - Eaten) / (1.0 - Eaten) * 2.0);
}
