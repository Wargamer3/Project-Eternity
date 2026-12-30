// The clear water of a stream: three thin layers that slide over its bed, one over the other. What lies under them shows through.

// What a stream and its bed look like together from far away.
static const float3 StreamFarColor = float3(0.215, 0.315, 0.245);

float3 AcrossStream(float From, float3 Middle, float3 Near, float3 Edge)
{
    return lerp(lerp(Middle, Near, saturate(From / 0.65)), Edge, saturate((From - 0.65) / 0.35));
}
