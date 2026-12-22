// Adds one of the sea's wave cascades, whose texels hold the sideways move in xz and the height in y. AlongX and AlongZ gather how the
// surface moves for each unit along x and along z.
void AddWave(sampler Map, float2 Xz, float Size, float Weight, inout float3 AlongX, inout float3 AlongZ, inout float Height)
{
    float E = Size * (1.0 / 64.0);
    float2 Uv = Xz / Size;
    float3 Center = tex2D(Map, Uv).xyz;
    AlongX += (tex2D(Map, Uv + float2(E, 0) / Size).xyz - Center) * (Weight / E);
    AlongZ += (tex2D(Map, Uv + float2(0, E) / Size).xyz - Center) * (Weight / E);
    Height += Center.y * Weight;
}
