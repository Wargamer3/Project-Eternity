// The windows of closed rooms that shine at night. The near houses and the far ones shine alike: no window changes where one takes over from the other.

// The windows whose rank is under this one shine. See Window Panes.cs.
float LitWindowRanks;

static const float WindowNumberCount = 250.0;

// The same as GetRank in Window Panes.cs. A pane without a number, or a surface that is no window, never shines.
float GetWindowRank(float PaneNumber, float HouseNumber)
{
    if (PaneNumber > WindowNumberCount - 0.5 || HouseNumber < -0.5)
    {
        return 255.0;
    }

    float Haste = max(1.0, fmod(HouseNumber, 4.0));
    return min(fmod(PaneNumber + HouseNumber, WindowNumberCount) * Haste, WindowNumberCount - 1.0);
}

// What the eye sees of a window: its picture lit from outside, or the lamp behind it. The cloth of the curtains lets some of the light through, in its own tint.
float3 ShineWindow(float3 Outside, float3 Picture, float Rank)
{
    if (Rank >= LitWindowRanks)
    {
        return Outside;
    }

    float Bright = dot(Picture, float3(0.3, 0.5, 0.2));
    float Cloth = saturate((Picture.r - Picture.b) * 6.0);
    float3 Lamp = lerp(float3(1.0, 0.66, 0.3), float3(1.0, 0.82, 0.52), frac(Rank * 0.381966));
    float3 Room = Lamp * (0.62 + Bright * 0.9);
    float3 Curtain = Lamp * Picture * 2.3;
    return max(Outside, saturate(lerp(Room, Curtain, Cloth)));
}
