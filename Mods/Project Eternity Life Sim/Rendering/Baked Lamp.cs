using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One lamp a structure's bake holds, with the bulb and the light it was baked with, so a lamp moved or edited since then shows that the
    // bake no longer fits it.
    public class BakedLamp
    {
        public readonly FurnitureItem Lamp;
        // In the structure's frame, with the reach in w.
        public readonly Vector4 Bulb;
        // The lamp's color times its intensity.
        public readonly Vector3 LightColor;

        public BakedLamp(FurnitureItem Lamp)
        {
            this.Lamp = Lamp;
            Vector4 CurrentBulb;
            LampGlow.HasLampLight(Lamp, Vector3.Zero, out CurrentBulb);
            Bulb = CurrentBulb;
            LightColor = LampGlow.ScaledLightColor(Lamp);
        }

        // The lamp still lights at every hour, from the same bulb, with the same light.
        public bool IsCurrent()
        {
            Vector4 CurrentBulb;
            if (!LampGlow.IsAlwaysOn(Lamp) || !LampGlow.HasLampLight(Lamp, Vector3.Zero, out CurrentBulb))
            {
                return false;
            }

            return CurrentBulb == Bulb && LampGlow.ScaledLightColor(Lamp) == LightColor;
        }
    }
}
