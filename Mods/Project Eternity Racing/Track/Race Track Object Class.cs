using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What a kind of track object is, from the objectClasses of the scenery's PE_race_tracks. An object of the class is scaled by the class's
    /// DrawScale times its own scale. A checkpoint's gate is a rectangle across its local X and Z axes, GateWidth by GateHeight before that scale,
    /// crossed along GateDirection. The trigger is the box, in the object's local space before that scale, that detects the ships.
    /// The components are what an object of the class draws and blocks rigid bodies with. Vectors are in simulation axes.
    /// </summary>
    public class RaceTrackObjectClass
    {
        public readonly float DrawScale;
        public readonly bool HasGate;
        public readonly float GateWidth;
        public readonly float GateHeight;
        public readonly Vector3 GateDirection;
        public readonly bool HasTrigger;
        public readonly Vector3 TriggerMin;
        public readonly Vector3 TriggerMax;
        /// <summary>
        /// A weapon gate's gap between the leader and the last ship at which it draws from every rank, 0 for the other classes.
        /// </summary>
        public readonly float ScaleDistance;
        public readonly List<RaceTrackObjectComponent> ListComponent;

        public RaceTrackObjectClass(JsonObject ClassContent)
        {
            DrawScale = ClassContent["drawScale"].GetValue<float>();
            ListComponent = new List<RaceTrackObjectComponent>();
            foreach (JsonNode ComponentContent in ClassContent["components"].AsArray())
            {
                ListComponent.Add(new RaceTrackObjectComponent(ComponentContent.AsObject()));
            }

            if (ClassContent.ContainsKey("gate"))
            {
                JsonObject GateContent = ClassContent["gate"].AsObject();
                HasGate = true;
                GateWidth = GateContent["width"].GetValue<float>();
                GateHeight = GateContent["height"].GetValue<float>();
                GateDirection = RaceTrackLayout.ReadSimulationVector(GateContent["direction"].AsArray());
            }

            if (ClassContent.ContainsKey("trigger"))
            {
                JsonObject TriggerContent = ClassContent["trigger"].AsObject();
                HasTrigger = true;
                TriggerMin = RaceTrackLayout.ReadSimulationVector(TriggerContent["min"].AsArray());
                TriggerMax = RaceTrackLayout.ReadSimulationVector(TriggerContent["max"].AsArray());
            }

            if (ClassContent.ContainsKey("scaleDistance"))
            {
                ScaleDistance = ClassContent["scaleDistance"].GetValue<float>();
            }
        }
    }
}
