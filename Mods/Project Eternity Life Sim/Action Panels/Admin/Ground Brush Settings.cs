using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the Terrain tab's Ground brush paints: grass of a color and a height, bare earth, or one of the layers of the world. They last for the session.
    public sealed class GroundBrushSettings
    {
        // Erase gives the ground back the look of its region.
        public enum Paints { Grass, Earth, Layer, Erase }

        public enum Settings { Red, Green, Blue, BladeHeight, Amount }

        // The buttons that are not a layer. A button of a layer has its place in the list.
        public const int GrassButton = -1;
        public const int EarthButton = -2;
        public const int EraseButton = -3;

        private const float TintStep = 0.05f;
        private const float LowestTint = 0.2f;
        private const float HighestTint = 1.95f;
        private const float ShareStep = 0.05f;

        public Paints Paint;
        // The place in WorldGrounds.ListLayer of the layer painted.
        private int Layer;
        public Vector3 Tint;
        public float BladeHeight;
        // How much of the earth or of the layer the brush leaves where it stays. 0 takes it away.
        public float Amount;

        public GroundBrushSettings()
        {
            Paint = Paints.Earth;
            Tint = Vector3.One;
            BladeHeight = 1f;
            Amount = 1f;
        }

        public GroundBrushSettings(GroundBrushSettings Source)
        {
            Paint = Source.Paint;
            Layer = Source.Layer;
            Tint = Source.Tint;
            BladeHeight = Source.BladeHeight;
            Amount = Source.Amount;
        }

        // The list may be shorter since it was chosen.
        public int GetLayer()
        {
            return Math.Clamp(Layer, 0, Math.Max(0, GroundPictures.GetGrounds().ListLayer.Count - 1));
        }

        public void Choose(int Button)
        {
            switch (Button)
            {
                case GrassButton:
                    Paint = Paints.Grass;
                    break;

                case EarthButton:
                    Paint = Paints.Earth;
                    break;

                case EraseButton:
                    Paint = Paints.Erase;
                    break;

                default:
                    Paint = Paints.Layer;
                    Layer = Button;
                    break;
            }
        }

        public string GetPaintLabel()
        {
            if (Paint == Paints.Layer && GroundPictures.GetGrounds().ListLayer.Count > 0)
            {
                return GroundPictures.GetGrounds().ListLayer[GetLayer()].Name;
            }

            return Paint.ToString();
        }

        // The look with one stamp of the brush over it. Weight goes from 0 to 1.
        public MeadowLook GetPainted(MeadowLook Look, float Weight, WorldGrounds Grounds)
        {
            switch (Paint)
            {
                case Paints.Grass:
                    Look.Tint = Vector3.Lerp(Look.Tint, Tint, Weight);
                    Look.BladeHeight = MathHelper.Lerp(Look.BladeHeight, BladeHeight, Weight);
                    Look.BareShare *= 1f - Weight;
                    ThinCovers(ref Look, WorldGrounds.MostLayers, Weight, Grounds);
                    return Look;

                case Paints.Earth:
                    Look.BareShare = MathHelper.Lerp(Look.BareShare, Amount, Weight);
                    ThinCovers(ref Look, WorldGrounds.MostLayers, Weight, Grounds);
                    return Look;

                case Paints.Layer:
                    if (Grounds.ListLayer.Count == 0)
                    {
                        return Look;
                    }

                    Look.SetLayerShare(Layer, MathHelper.Lerp(Look.GetLayerShare(Layer), Amount, Weight));
                    if (Grounds.ListLayer[Layer].Blending == GroundLayer.Blendings.Grows)
                    {
                        Look.Tint = Vector3.Lerp(Look.Tint, Tint, Weight);
                        Look.BladeHeight = MathHelper.Lerp(Look.BladeHeight, BladeHeight, Weight);
                    }

                    if (Grounds.ListLayer[Layer].Blending != GroundLayer.Blendings.Stains)
                    {
                        Look.BareShare *= 1f - Weight * Amount;
                        ThinCovers(ref Look, Layer, Weight * Amount, Grounds);
                    }

                    return Look;

                default:
                    return Look;
            }
        }

        // The other layers that take the place of the ground leave it to what is painted.
        private static void ThinCovers(ref MeadowLook Look, int KeptLayer, float Weight, WorldGrounds Grounds)
        {
            for (int L = 0; L < Grounds.ListLayer.Count; L++)
            {
                if (L != KeptLayer && Grounds.ListLayer[L].Blending != GroundLayer.Blendings.Stains)
                {
                    Look.SetLayerShare(L, Look.GetLayerShare(L) * (1f - Weight));
                }
            }
        }

        // Whether the layer painted is another grass, with a color and a height of its own.
        private bool PaintsOtherGrass()
        {
            List<GroundLayer> ListLayer = GroundPictures.GetGrounds().ListLayer;
            return Paint == Paints.Layer && ListLayer.Count > 0 && ListLayer[GetLayer()].Blending == GroundLayer.Blendings.Grows;
        }

        public bool UsesSetting(Settings Setting)
        {
            if (PaintsOtherGrass())
            {
                return true;
            }

            if (Paint == Paints.Grass)
            {
                return Setting != Settings.Amount;
            }

            return Setting == Settings.Amount && Paint != Paints.Erase;
        }

        public void ChangeSetting(Settings Setting, int Direction)
        {
            switch (Setting)
            {
                case Settings.Red:
                    Tint.X = GetSteppedTint(Tint.X, Direction);
                    break;

                case Settings.Green:
                    Tint.Y = GetSteppedTint(Tint.Y, Direction);
                    break;

                case Settings.Blue:
                    Tint.Z = GetSteppedTint(Tint.Z, Direction);
                    break;

                case Settings.BladeHeight:
                    BladeHeight = MathHelper.Clamp(MathF.Round((BladeHeight + Direction * ShareStep) / ShareStep) * ShareStep, 0f, GroundPaint.FullBlades);
                    break;

                default:
                    Amount = MathHelper.Clamp(MathF.Round((Amount + Direction * ShareStep) / ShareStep) * ShareStep, 0f, 1f);
                    break;
            }
        }

        private static float GetSteppedTint(float Value, int Direction)
        {
            return MathHelper.Clamp(MathF.Round((Value + Direction * TintStep) / TintStep) * TintStep, LowestTint, HighestTint);
        }

        public string GetSettingLabel(Settings Setting)
        {
            switch (Setting)
            {
                case Settings.Red:
                    return "Red " + GetPercent(Tint.X);

                case Settings.Green:
                    return "Green " + GetPercent(Tint.Y);

                case Settings.Blue:
                    return "Blue " + GetPercent(Tint.Z);

                case Settings.BladeHeight:
                    return "Grass height " + GetPercent(BladeHeight);

                default:
                    return "Amount " + GetPercent(Amount);
            }
        }

        private static string GetPercent(float Value)
        {
            return Convert.ToInt32(Value * 100f) + "%";
        }
    }
}
