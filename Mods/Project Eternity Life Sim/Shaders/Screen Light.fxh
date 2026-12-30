// Goes from what the screen shows to the amount of light that shows it, and back, as ScreenLight does in the code. The lights that reach a
// surface are added as amounts, then its color is multiplied by what the screen shows of their sum.
float3 LightFromScreen(float3 Shown)
{
    return pow(max(Shown, 0.0), 2.2);
}

float3 LightToScreen(float3 Light)
{
    return pow(max(Light, 0.000001), 1.0 / 2.2);
}
