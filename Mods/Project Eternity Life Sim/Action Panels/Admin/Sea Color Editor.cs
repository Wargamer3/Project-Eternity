using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Environment tab's sea panel: a preset to start from, then the hue, saturation and brightness of the shallow, middle and
    // deep colors, and the clarity. Every change is one undoable SeaColorsEdit on the world's sea, which world.bin saves.
    internal sealed class SeaColorEditor
    {
        public enum Settings { Hue, Saturation, Brightness, Clarity }

        const float HueStep = 5f;
        const float SaturationStep = .05f;
        const float BrightnessStep = .02f;
        const float ClarityStep = .25f;

        readonly WorldEditHistory History;
        internal bool Open;
        internal SeaColors.Layers SelectedLayer;
        private readonly MeadowEditor Zones;
        // The panel shows the sea of the zone chosen in the zone panel instead of the one of the world.
        private bool ShowsZone;

        internal SeaColorEditor(WorldEditHistory History, MeadowEditor Zones)
        {
            this.History = History;
            this.Zones = Zones;
        }

        // Opens the sea of the chosen zone.
        public void OpenZone()
        {
            Open = true;
            ShowsZone = true;
        }

        public bool IsOfZone()
        {
            return ShowsZone && Zones.GetSelectedZone() != null && Zones.GetSelectedZone().Sea != null;
        }

        // The colors the panel shows.
        public SeaColors GetSea()
        {
            if (IsOfZone())
            {
                return Zones.GetSelectedZone().Sea;
            }

            return WorldStream.Slot.Sea;
        }

        // The panel's buttons. Returns the status line.
        internal string Activate(EditorButton Button)
        {
            switch (Button.Control)
            {
                case EditorControls.SeaPanel:
                    Open = Button.Value == 1;
                    ShowsZone = false;
                    return "";

                case EditorControls.SeaPreset:
                    return ApplyPreset(GetPreset(Button.Value));

                case EditorControls.SeaLayer:
                    SelectedLayer = GetLayer(Button.Value);
                    return "";

                case EditorControls.SeaSetting:
                    int Direction = -1;
                    if (Button.Value % 2 == 1)
                    {
                        Direction = 1;
                    }
                    return ChangeSetting(GetSetting(Button.Value / 2), Direction);
            }

            return "";
        }

        internal static SeaLooks GetPreset(int Value)
        {
            if (Value == 1)
            {
                return SeaLooks.Tropical;
            }
            return SeaLooks.Northern;
        }

        internal static SeaColors.Layers GetLayer(int Value)
        {
            if (Value == 1)
            {
                return SeaColors.Layers.Middle;
            }
            if (Value == 2)
            {
                return SeaColors.Layers.Deep;
            }
            return SeaColors.Layers.Shallow;
        }

        internal static Settings GetSetting(int Value)
        {
            if (Value == 1)
            {
                return Settings.Saturation;
            }
            if (Value == 2)
            {
                return Settings.Brightness;
            }
            if (Value == 3)
            {
                return Settings.Clarity;
            }
            return Settings.Hue;
        }

        internal bool IsPresetShown(SeaLooks Preset)
        {
            SeaColors PresetColors = new SeaColors(Preset);
            return PresetColors.IsSame(GetSea());
        }

        string ApplyPreset(SeaLooks Preset)
        {
            return Commit(new SeaColors(Preset), "Sea colors: " + Preset.ToString());
        }

        string ChangeSetting(Settings Setting, int Direction)
        {
            SeaColors Sea = new SeaColors(GetSea());
            if (Setting == Settings.Clarity)
            {
                float Clarity = MathF.Round((Sea.Clarity + Direction * ClarityStep) / ClarityStep) * ClarityStep;
                Sea.Clarity = Math.Clamp(Clarity, SeaColors.LowestClarity, SeaColors.HighestClarity);
                Commit(Sea, "Sea clarity");
                return GetSettingLabel(Setting);
            }

            float Hue;
            float Saturation;
            float Brightness;
            GetHsv(Sea.GetLayer(SelectedLayer), out Hue, out Saturation, out Brightness);
            if (Setting == Settings.Hue)
            {
                Hue = MathF.Round((Hue + Direction * HueStep) / HueStep) * HueStep;
                Hue = (Hue % 360f + 360f) % 360f;
            }
            else if (Setting == Settings.Saturation)
            {
                Saturation = Math.Clamp(MathF.Round((Saturation + Direction * SaturationStep) / SaturationStep) * SaturationStep, 0f, 1f);
            }
            else
            {
                Brightness = Math.Clamp(MathF.Round((Brightness + Direction * BrightnessStep) / BrightnessStep) * BrightnessStep, 0f, 1f);
            }
            Sea.SetLayer(SelectedLayer, GetRgb(Hue, Saturation, Brightness));
            Commit(Sea, "Sea " + Setting.ToString().ToLowerInvariant());
            return GetSettingLabel(Setting);
        }

        // Adds the change to the history unless it changed nothing, such as a step past the end of a range.
        string Commit(SeaColors Changed, string Label)
        {
            if (Changed.IsSame(GetSea()))
            {
                return Label;
            }

            if (IsOfZone())
            {
                Zones.ChangeSea(Changed);
                return Label;
            }

            SeaColors Before = new SeaColors(WorldStream.Slot.Sea);
            WorldStream.Slot.Sea.CopyFrom(Changed);
            History.Add(new SeaColorsEdit(Label, Before, Changed));
            WorldStream.Slot.LooksNeedSave = true;
            return Label;
        }

        internal string GetLayerLabel()
        {
            return SelectedLayer.ToString() + " color";
        }

        internal string GetSettingLabel(Settings Setting)
        {
            SeaColors Sea = GetSea();
            if (Setting == Settings.Clarity)
            {
                return "Clarity " + Sea.Clarity.ToString("0.00");
            }

            float Hue;
            float Saturation;
            float Brightness;
            GetHsv(Sea.GetLayer(SelectedLayer), out Hue, out Saturation, out Brightness);
            if (Setting == Settings.Hue)
            {
                return "Hue " + Hue.ToString("0");
            }
            if (Setting == Settings.Saturation)
            {
                return "Saturation " + (Saturation * 100f).ToString("0") + "%";
            }
            return "Brightness " + (Brightness * 100f).ToString("0") + "%";
        }

        // Hue in degrees, saturation and brightness from 0 to 1.
        static void GetHsv(Vector3 Color, out float Hue, out float Saturation, out float Brightness)
        {
            float Highest = MathF.Max(Color.X, MathF.Max(Color.Y, Color.Z));
            float Lowest = MathF.Min(Color.X, MathF.Min(Color.Y, Color.Z));
            float Spread = Highest - Lowest;
            Brightness = Highest;
            Saturation = 0f;
            if (Highest > 0f)
            {
                Saturation = Spread / Highest;
            }

            Hue = 0f;
            if (Spread <= 0f)
            {
                return;
            }
            if (Highest == Color.X)
            {
                Hue = 60f * ((Color.Y - Color.Z) / Spread);
            }
            else if (Highest == Color.Y)
            {
                Hue = 60f * ((Color.Z - Color.X) / Spread + 2f);
            }
            else
            {
                Hue = 60f * ((Color.X - Color.Y) / Spread + 4f);
            }
            if (Hue < 0f)
            {
                Hue += 360f;
            }
        }

        static Vector3 GetRgb(float Hue, float Saturation, float Brightness)
        {
            float Chroma = Brightness * Saturation;
            float Sector = Hue / 60f;
            float Second = Chroma * (1f - MathF.Abs(Sector % 2f - 1f));
            float Floor = Brightness - Chroma;
            Vector3 Color = new Vector3(Chroma, 0f, Second);
            if (Sector < 1f)
            {
                Color = new Vector3(Chroma, Second, 0f);
            }
            else if (Sector < 2f)
            {
                Color = new Vector3(Second, Chroma, 0f);
            }
            else if (Sector < 3f)
            {
                Color = new Vector3(0f, Chroma, Second);
            }
            else if (Sector < 4f)
            {
                Color = new Vector3(0f, Second, Chroma);
            }
            else if (Sector < 5f)
            {
                Color = new Vector3(Second, 0f, Chroma);
            }
            return Color + new Vector3(Floor);
        }
    }
}
