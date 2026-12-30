using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;
using Texture = Microsoft.Xna.Framework.Graphics.Texture;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// How a part of a model is drawn: its shader, its pictures and its settings, as the model file names them.
    /// </summary>
    public sealed class StageMaterial
    {
        // SoftEdged is hair: it fills a pixel as much as its picture says. Glowing is a hologram, whose shader does a part of the blending.
        public enum Coverages { Solid, Cut, SoftEdged, Blended, Glowing }

        // Settings the shaders need other than zero when a material does not give them.
        private static readonly Dictionary<string, Vector4> DicPlainValue = new Dictionary<string, Vector4>()
        {
            { "AlphaChannel", new Vector4(0, 0, 0, 1) },
            { "BackChannel", new Vector4(0, 0, 0, 1) },
            { "BackColor", Vector4.One },
            { "BaseColor", Vector4.One },
            { "ColorDepth", new Vector4(0, 1, 0, 0) },
            { "ColorLimit", Vector4.One },
            { "ColorScale", Vector4.One },
            { "DetailFadeChannel", new Vector4(0, 1, 0, 0) },
            { "DetailGain", new Vector4(0, 0, 0, 1) },
            { "DetailNormalPower", Vector4.One },
            { "EdgeShine", new Vector4(2, 0, 0, 0) },
            { "FresnelBias", Vector4.One },
            { "GlowGain", Vector4.One },
            { "HeightFogRange", new Vector4(0, 1, 0, 0) },
            { "LayerNormalPower", Vector4.One },
            { "NormalPower", Vector4.One },
            { "OwnLightChannel", new Vector4(0, 1, 0, 0) },
            { "OverColor", Vector4.One },
            { "ReflectionColor", Vector4.One },
            { "ReflectionMaskRange", new Vector4(0, 1, 0, 0) },
            { "Reflectivity", Vector4.One },
            { "ShineColor", Vector4.One },
            { "ShineRange", new Vector4(64, 1, 0, 0) },
            { "StandingShadowColor", Vector4.One },
            { "StrandBack", new Vector4(1, 0, 0, 0) },
            { "WaterScale", Vector4.One },
        };

        private readonly List<EffectParameter> ListSetting;
        private readonly List<Vector4> ListSettingValue;
        private readonly List<EffectParameter> ListPictureSetting;
        private readonly List<Texture> ListPicture;
        private readonly EffectParameter ColorPictureSetting;
        private readonly StagePictures Pictures;
        // Filled by the place around the model; null when the shader doesn't show it or the material brings its own picture.
        private readonly EffectParameter SurroundingsSetting;
        private readonly int SurroundingsIndex;
        // The scenery that reflects the place mixes two views of it; the one that has its own picture sees it twice.
        private readonly EffectParameter OtherSurroundingsSetting;
        private readonly bool SeesPlace;
        private readonly EffectParameter AmbientSetting;
        // Those of the weather, which move.
        private readonly List<EffectParameter> ListWeatherSetting;
        private readonly List<string> ListWeatherRole;

        public readonly StageEffect DrawEffect;
        public readonly string TechniqueName;
        public readonly int MaterialIndex;
        public readonly Coverages Coverage;
        public readonly float AlphaCutoff;
        public readonly bool IsTwoSided;
        public readonly Texture AlphaPicture;
        public readonly Vector4 AlphaChannel;
        public readonly Vector4 AlphaPlace;

        public StageMaterial(Material FileMaterial, string TechniqueName, string FolderPath, StagePictures Pictures, StageEffect DrawEffect)
        {
            this.Pictures = Pictures;
            this.DrawEffect = DrawEffect;
            ListSetting = new List<EffectParameter>();
            ListSettingValue = new List<Vector4>();
            ListPictureSetting = new List<EffectParameter>();
            ListPicture = new List<Texture>();
            ListWeatherSetting = new List<EffectParameter>();
            ListWeatherRole = new List<string>();
            MaterialIndex = FileMaterial.LogicalIndex;
            this.TechniqueName = TechniqueName;
            Coverage = GetCoverage(FileMaterial.Alpha);
            AlphaCutoff = FileMaterial.AlphaCutoff;

            JsonNode Values = FileMaterial.Extras["Values"];
            JsonNode Textures = FileMaterial.Extras["Textures"];
            IsTwoSided = ReadValue(Values, "TwoSided").X > 0;
            AlphaChannel = ReadValue(Values, "AlphaChannel");
            AlphaPlace = ReadValue(Values, "AlphaPlace");
            SurroundingsIndex = ReadSurroundingsIndex(Values);
            SeesPlace = ReadValue(Values, "SeesPlace").X > 0;
            AlphaPicture = ReadPicture(Textures, "Alpha", FolderPath, Pictures);
            ColorPictureSetting = DrawEffect.Shader.Parameters["ColorPicture"];
            foreach (EffectParameter ShaderSetting in DrawEffect.Shader.Parameters)
            {
                if (ShaderSetting.ParameterClass == EffectParameterClass.Object)
                {
                    string Role = ShaderSetting.Name.Replace("Picture", string.Empty);
                    if (Role == "Surroundings" && Textures[Role] == null)
                    {
                        SurroundingsSetting = ShaderSetting;
                    }
                    else if (Role == "OtherSurroundings")
                    {
                        if (Textures["Surroundings"] == null)
                        {
                            OtherSurroundingsSetting = ShaderSetting;
                        }
                        else
                        {
                            ListPictureSetting.Add(ShaderSetting);
                            ListPicture.Add(ReadPicture(Textures, "Surroundings", FolderPath, Pictures));
                        }
                    }
                    else if (Role == "Ambient" && Textures[Role] == null)
                    {
                        AmbientSetting = ShaderSetting;
                    }
                    else if (StageWeather.IsWeatherPicture(Role))
                    {
                        ListWeatherSetting.Add(ShaderSetting);
                        ListWeatherRole.Add(Role);
                    }
                    else if (Role != "Shadow" && Role != "Distance")
                    {
                        ListPictureSetting.Add(ShaderSetting);
                        ListPicture.Add(ReadPicture(Textures, Role, FolderPath, Pictures));
                    }
                }
                else if (StageEffect.IsMaterialSetting(ShaderSetting))
                {
                    ListSetting.Add(ShaderSetting);
                    ListSettingValue.Add(ReadValue(Values, ShaderSetting.Name));
                }
            }
        }

        private Coverages GetCoverage(AlphaMode FileCoverage)
        {
            switch (FileCoverage)
            {
                case AlphaMode.MASK:
                    if (TechniqueName == "Hair" || TechniqueName.StartsWith("Soft", StringComparison.Ordinal))
                    {
                        return Coverages.SoftEdged;
                    }

                    return Coverages.Cut;

                case AlphaMode.BLEND:
                    if (TechniqueName == "Hologram")
                    {
                        return Coverages.Glowing;
                    }

                    return Coverages.Blended;

                default:
                    return Coverages.Solid;
            }
        }

        private static Vector4 ReadValue(JsonNode Values, string Name)
        {
            JsonNode Value = Values[Name];
            if (Value == null)
            {
                DicPlainValue.TryGetValue(Name, out Vector4 PlainValue);
                return PlainValue;
            }

            float[] ArrayComponent = new float[4];
            for (int C = 0; C < Value.AsArray().Count && C < ArrayComponent.Length; C++)
            {
                ArrayComponent[C] = Value[C].GetValue<float>();
            }

            return new Vector4(ArrayComponent[0], ArrayComponent[1], ArrayComponent[2], ArrayComponent[3]);
        }

        private static int ReadSurroundingsIndex(JsonNode Values)
        {
            JsonNode Value = Values["Surroundings"];
            if (Value == null)
            {
                return 0;
            }

            return Value.GetValue<int>();
        }

        private static Texture ReadPicture(JsonNode Textures, string Role, string FolderPath, StagePictures Pictures)
        {
            JsonNode PicturePath = Textures[Role];
            if (PicturePath == null)
            {
                return Pictures.GetPlainPicture(Role);
            }

            return Pictures.Read(Path.Combine(FolderPath, PicturePath.GetValue<string>()));
        }

        private Texture GetSurroundings(bool IsFirst)
        {
            if (SeesPlace)
            {
                return Pictures.GetView(IsFirst);
            }

            return Pictures.GetSurroundings(SurroundingsIndex);
        }

        /// <summary>
        /// Gives the shader the pictures and settings of the material. A replaced colour picture comes from the scene.
        /// </summary>
        public void Apply(Texture2D ReplacedColorPicture)
        {
            for (int S = 0; S < ListSetting.Count; S++)
            {
                ListSetting[S].SetValue(ListSettingValue[S]);
            }

            for (int P = 0; P < ListPicture.Count; P++)
            {
                ListPictureSetting[P].SetValue(ListPicture[P]);
            }

            if (SurroundingsSetting != null)
            {
                SurroundingsSetting.SetValue(GetSurroundings(true));
            }

            if (OtherSurroundingsSetting != null)
            {
                OtherSurroundingsSetting.SetValue(GetSurroundings(false));
            }

            if (AmbientSetting != null)
            {
                AmbientSetting.SetValue(Pictures.Ambient);
            }

            for (int W = 0; W < ListWeatherSetting.Count; W++)
            {
                ListWeatherSetting[W].SetValue(Pictures.GetWeatherPicture(ListWeatherRole[W]));
            }

            if (ReplacedColorPicture != null && ColorPictureSetting != null)
            {
                ColorPictureSetting.SetValue(ReplacedColorPicture);
            }

            DrawEffect.ApplyTechnique(TechniqueName);
        }
    }
}
