using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// How an effect draws again the one who carries it: which of its parts, and what they look like.
    /// </summary>
    public sealed class StageVfxCoat
    {
        // Warp: its picture is pushed around by another one. Ice: a glass that shows the scene in pieces.
        private enum Looks { Plain, Warp, Ice }

        private readonly Looks Look;
        // Empty for all of them.
        private readonly List<string> ListPartName;
        // Seen in the edges of the glass, the way the camera looks.
        private readonly Texture SurroundingsPicture;

        public bool ShowsScene => Look == Looks.Ice;
        public bool IsPushed => Look != Looks.Plain;

        public string TechniqueName
        {
            get
            {
                switch (Look)
                {
                    case Looks.Warp:
                        return "AuraWarp";

                    case Looks.Ice:
                        return "AuraIce";

                    default:
                        return "Aura";
                }
            }
        }

        public StageVfxCoat(JsonNode Settings, Texture SurroundingsPicture)
        {
            this.SurroundingsPicture = SurroundingsPicture;
            ListPartName = new List<string>();
            if (Settings["Parts"] != null)
            {
                foreach (JsonNode PartName in Settings["Parts"].AsArray())
                {
                    ListPartName.Add(PartName.GetValue<string>());
                }
            }

            if (Settings["Coat"] != null)
            {
                Look = Enum.Parse<Looks>(Settings["Coat"].GetValue<string>());
            }
        }

        /// <summary>
        /// Whether the effect draws that part. The parts that nothing but an effect draws are only drawn by the one that names them.
        /// </summary>
        public bool Covers(StageModelPart ModelPart)
        {
            if (ListPartName.Count == 0)
            {
                return !ModelPart.IsOnlyInEffects;
            }

            return ListPartName.Contains(ModelPart.Name);
        }

        /// <summary>
        /// Gives the shader what the look needs more than the plain one.
        /// </summary>
        public void Apply(StageEffect CoatEffect, StageVfxLayer Layer, float LayerTime)
        {
            switch (Look)
            {
                case Looks.Warp:
                    CoatEffect.SetValue("Push", Layer.GetPush(LayerTime));
                    CoatEffect.SetValue("PushSize", Layer.GetPushSize(LayerTime));
                    CoatEffect.SetValue("PushMove", Layer.GetPushMove(LayerTime));
                    CoatEffect.SetPicture("PushPicture", Layer.PushPicture);
                    break;

                case Looks.Ice:
                    CoatEffect.SetValue("IceShape", Layer.IceShape);
                    CoatEffect.SetValue("IceContrast", Layer.IceContrast);
                    CoatEffect.SetValue("IceMix", Layer.IceMix);
                    CoatEffect.SetPicture("SeenPicture", Layer.SeenPicture);
                    CoatEffect.SetPicture("SurroundingsPicture", SurroundingsPicture);
                    break;
            }
        }
    }
}
