using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// A shader of the stage. A setting the shader does not use is left out by its compiler and ignored here.
    /// </summary>
    public sealed class StageEffect
    {
        // What the last material that was drawn gave to each of its settings. Giving one again costs time, and most of them are the same from a material to the next.
        private readonly List<Vector4> ListMaterialValue;

        public readonly Effect Shader;
        public readonly List<EffectParameter> ListMaterialSetting;

        public StageEffect(GraphicsDevice Device, ContentManager Content, string ShaderName)
        {
            Shader = new Effect(Device, File.ReadAllBytes(Path.Combine(Content.RootDirectory, "Initial Reality XIII", "Shaders", ShaderName + ".mgfx")));
            ListMaterialSetting = new List<EffectParameter>();
            ListMaterialValue = new List<Vector4>();
            foreach (EffectParameter ShaderSetting in Shader.Parameters)
            {
                if (IsMaterialSetting(ShaderSetting))
                {
                    ListMaterialSetting.Add(ShaderSetting);
                    ListMaterialValue.Add(new Vector4(float.NaN));
                }
            }
        }

        public void SetValue(string Name, Vector4 Value)
        {
            EffectParameter Setting = Shader.Parameters[Name];
            if (Setting != null)
            {
                Setting.SetValue(Value);
            }
        }

        public void SetValue(string Name, Matrix Value)
        {
            EffectParameter Setting = Shader.Parameters[Name];
            if (Setting != null)
            {
                Setting.SetValue(Value);
            }
        }

        public void SetValues(string Name, Vector4[] ArrayValue)
        {
            EffectParameter Setting = Shader.Parameters[Name];
            if (Setting != null)
            {
                Setting.SetValue(ArrayValue);
            }
        }

        public void SetValues(string Name, Matrix[] ArrayValue)
        {
            EffectParameter Setting = Shader.Parameters[Name];
            if (Setting != null)
            {
                Setting.SetValue(ArrayValue);
            }
        }

        /// <summary>
        /// Gives the settings of a material, in the order of ListMaterialSetting.
        /// </summary>
        public void SetMaterialValues(List<Vector4> ListValue)
        {
            for (int S = 0; S < ListMaterialSetting.Count; S++)
            {
                if (ListMaterialValue[S] != ListValue[S])
                {
                    ListMaterialSetting[S].SetValue(ListValue[S]);
                    ListMaterialValue[S] = ListValue[S];
                }
            }
        }

        public void SetPicture(string Name, Texture Picture)
        {
            EffectParameter Setting = Shader.Parameters[Name];
            if (Setting != null)
            {
                Setting.SetValue(Picture);
            }
        }

        /// <summary>
        /// Tells the settings of a material from those of the frame, which the stage gives.
        /// </summary>
        private static bool IsMaterialSetting(EffectParameter Setting)
        {
            if (Setting.ParameterClass != EffectParameterClass.Vector || Setting.Elements.Count > 0)
            {
                return false;
            }

            switch (Setting.Name)
            {
                case "AlphaRange":
                case "AmbientColor":
                case "CameraPosition":
                case "CatchDirection":
                case "DrawnLight":
                case "EffectLightNumber":
                case "FogColor":
                case "FogRange":
                case "LampColor":
                case "LampPlace":
                case "LightRoot":
                case "MeasuredLightRoot":
                case "Opacity":
                case "PlaceLampNumber":
                case "ScreenPixel":
                case "ShadowDarkness":
                case "ShadowLight":
                case "ShadowSettings":
                case "UvOffset":
                case "ViewMix":
                case "WeatherMove":
                    return false;

                default:
                    return true;
            }
        }

        public bool HasTechnique(string TechniqueName)
        {
            return Shader.Techniques[TechniqueName] != null;
        }

        public void ApplyTechnique(string TechniqueName)
        {
            Shader.CurrentTechnique = Shader.Techniques[TechniqueName];
            Shader.CurrentTechnique.Passes[0].Apply();
        }

        public void Dispose()
        {
            Shader.Dispose();
        }
    }
}
