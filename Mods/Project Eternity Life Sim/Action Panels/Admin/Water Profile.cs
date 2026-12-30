using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A named water preset for the Pool and River brushes: the brush radius, the water's look and whether new bends curve.
    sealed class WaterProfile
    {
        public static readonly List<WaterProfile> ListProfiles;

        public readonly string Name;
        public readonly float Radius;
        public readonly WaterLook Look;
        public readonly bool Curved;

        static WaterProfile()
        {
            ListProfiles = new List<WaterProfile>();
            ListProfiles.Add(new WaterProfile("Brook", 12f, WaterLook.Northern, true));
            ListProfiles.Add(new WaterProfile("River", 28f, WaterLook.Northern, true));
            ListProfiles.Add(new WaterProfile("Wide river", 60f, WaterLook.Northern, true));
            ListProfiles.Add(new WaterProfile("Canal", 20f, WaterLook.Northern, false));
            ListProfiles.Add(new WaterProfile("Lagoon", 44f, WaterLook.Tropical, true));
            ListProfiles.Add(new WaterProfile("Cave stream", 16f, WaterLook.Cave, true));
            ListProfiles.Add(new WaterProfile("Clear river", 28f, WaterLook.Clear, true));
            ListProfiles.Add(new WaterProfile("Pebble stream", 16f, WaterLook.Stream, true));
        }

        WaterProfile(string Name, float Radius, WaterLook Look, bool Curved)
        {
            this.Name = Name;
            this.Radius = Radius;
            this.Look = Look;
            this.Curved = Curved;
        }
    }
}
