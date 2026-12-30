using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// How an effect draws again the one who carries it: which of its parts, and what they look like.
    /// </summary>
    public sealed class StageVfxCoat
    {
        // Warp: its picture is pushed around by another one. Ice: a glass that shows the scene in pieces. Dissolve: a noise eats it away, with bright edges.
        private enum Looks { Plain, Warp, Ice, Dissolve }

        private readonly Looks Look;
        // Empty for all of them.
        private readonly List<string> ListPartName;
        // Seen in the edges of the glass, the way the camera looks.
        private readonly Texture SurroundingsPicture;
        // How its pictures go on the model: the noise, the picture itself, then the one of the edges. Null for the other looks.
        private readonly StageVfxPicturePlace[] ArrayDissolvePlace;
        private readonly Vector4[] ArrayDissolveStart;
        private readonly Vector4[] ArrayDissolveAxis;
        // How much of it is eaten, then how much is left at the left and at the right of the pictures.
        private readonly StageVfxCurve Dissolving;
        // The colour of the edges, then how much of their own colour they keep.
        private readonly StageVfxCurve EdgeColor;
        // How much the first colour of the noise counts, how much is seen where it is eaten and where it is whole, and how bright the edges are.
        private readonly Vector4 DissolveShape;

        public bool ShowsScene => Look == Looks.Ice;
        public bool IsPushed => Look == Looks.Warp || Look == Looks.Ice;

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

                    case Looks.Dissolve:
                        return "AuraDissolve";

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

            if (Look == Looks.Dissolve)
            {
                JsonArray Places = Settings["DissolveUv"].AsArray();
                ArrayDissolvePlace = new StageVfxPicturePlace[Places.Count];
                for (int P = 0; P < ArrayDissolvePlace.Length; P++)
                {
                    ArrayDissolvePlace[P] = new StageVfxPicturePlace(Places[P]);
                }

                ArrayDissolveStart = new Vector4[ArrayDissolvePlace.Length];
                ArrayDissolveAxis = new Vector4[ArrayDissolvePlace.Length];
                Dissolving = StageVfxCurve.Read(Settings, "Dissolve", 3);
                EdgeColor = StageVfxCurve.Read(Settings, "EdgeColour", 4);
                float[] ArrayShape = StageVfxCurve.ReadNumbers(Settings["DissolveShape"]);
                DissolveShape = new Vector4(ArrayShape[0], ArrayShape[1], ArrayShape[2], ArrayShape[3]);
            }
        }

        /// <summary>
        /// Whether the effect draws that part. The parts that nothing but an effect draws are only drawn by the one that names them.
        /// </summary>
        public bool Covers(StageModel Carrier, StageModelPart ModelPart)
        {
            if (ListPartName.Count == 0)
            {
                return !ModelPart.IsOnlyInEffects;
            }

            return ListPartName.Contains(ModelPart.Name) || Carrier.IsOfOutfit(ModelPart);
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

                case Looks.Dissolve:
                    ReadDissolvePlaces(LayerTime);
                    // The place on the model as it is.
                    CoatEffect.SetValue("PushStart", Vector4.Zero);
                    CoatEffect.SetValue("PushUv", new Vector4(1, 0, 0, 1));
                    CoatEffect.SetValues("DissolveStart", ArrayDissolveStart);
                    CoatEffect.SetValues("DissolveAxis", ArrayDissolveAxis);
                    CoatEffect.SetValue("Dissolving", Dissolving.GetValue(LayerTime));
                    CoatEffect.SetValue("EdgeColor", EdgeColor.GetValue(LayerTime));
                    CoatEffect.SetValue("DissolveShape", DissolveShape);
                    CoatEffect.SetPicture("PushPicture", Layer.PushPicture);
                    CoatEffect.SetPicture("SeenPicture", Layer.SeenPicture);
                    break;
            }
        }

        private void ReadDissolvePlaces(float LayerTime)
        {
            for (int P = 0; P < ArrayDissolvePlace.Length; P++)
            {
                ArrayDissolvePlace[P].Read(LayerTime);
                Vector2 PictureStart = ArrayDissolvePlace[P].Move(Vector2.Zero);
                Vector2 Across = ArrayDissolvePlace[P].Move(Vector2.UnitX) - PictureStart;
                Vector2 Down = ArrayDissolvePlace[P].Move(Vector2.UnitY) - PictureStart;
                ArrayDissolveStart[P] = new Vector4(PictureStart, 0, 0);
                ArrayDissolveAxis[P] = new Vector4(Across, Down.X, Down.Y);
            }
        }
    }
}
