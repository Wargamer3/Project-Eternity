using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One light of a map (a LIGHT_SET): the colour behind it, its fog, its ambient and its lights, and how CHARA_LIGHT_ADJUST turns
    /// those into the characters' (CMap::GetCharaLight): the lights dimmed, the ambient raised, none of its channels under a share of full.
    /// Colours are on the PS2's scale, 128 full for a light and 255 for the background and the fog.
    /// </summary>
    public class GridMapLight
    {
        private const float FullColor = 255f;
        private const float BrightestLight = 255f;
        private const float HoursPerDay = 24f;
        private const float SunHeight = 1900f;
        private const float SunSide = 700f;
        private const float LowestSun = 0.2f;

        /// <summary>
        /// How much of the first light a lit effect's sprites take on top of the ambient (CEffectScriptMan's light_flag).
        /// </summary>
        private const float SpriteLightRate = 0.3f;

        /// <summary>
        /// The share of a point light a character takes at its power's distance (CMap::GetCharaLight's 0.4 * power / distance), and the light of the
        /// four it takes.
        /// </summary>
        private const float PointLightRate = 0.4f;
        private const int PointLightNumber = 4;

        /// <summary>
        /// The lights from that one on give their places to the lamps near a character.
        /// </summary>
        private const int FirstLampPlace = 2;

        /// <summary>
        /// The least a fog hides of what is far for it to be drawn.
        /// </summary>
        private const float LightestFogShare = 0.1f;

        public Color BackColor;

        /// <summary>
        /// BGCOLOR2: the foot of the sky, BackColor being its top.
        /// </summary>
        public Color SkyFootColor;
        public Vector3 Ambient;
        public readonly List<Vector3> ListLightDirection;
        public readonly List<Vector3> ListLightColor;
        public bool HasFog;
        public float FogNear;
        public float FogFar;
        public Vector3 FogColor;

        /// <summary>
        /// How much of a model the fog hides at most, however far it is (mgSetFogParam keeps it between the values of the near and the far distance).
        /// </summary>
        public float FogShare;
        public float CharacterLightRate;
        public float CharacterAmbientRate;
        public float CharacterMinimumRate;

        /// <summary>
        /// PLIGHT: the light set's point lights, whole up to their power and then less with the square of the distance.
        /// </summary>
        public readonly List<PointLight> ListPointLight;

        public GridMapLight()
        {
            BackColor = Color.Black;
            SkyFootColor = Color.Black;
            Ambient = new Vector3(CharacterModel.FullIntensity);
            ListLightDirection = new List<Vector3>();
            ListLightColor = new List<Vector3>();
            HasFog = false;
            FogNear = 0f;
            FogFar = 0f;
            FogColor = Vector3.Zero;
            FogShare = 0f;
            CharacterLightRate = 1f;
            CharacterAmbientRate = 1f;
            CharacterMinimumRate = 0f;
            ListPointLight = new List<PointLight>();
        }

        /// <summary>
        /// A statement of the LIGHT_SET.
        /// </summary>
        public void Read(GridMapStatement ActiveStatement)
        {
            switch (ActiveStatement.Tag)
            {
                case "BGCOLOR":
                    BackColor = new Color(ActiveStatement.GetInteger(0), ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2));
                    break;

                case "BGCOLOR2":
                    SkyFootColor = new Color(ActiveStatement.GetInteger(0), ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2));
                    if (SkyFootColor == Color.Black)
                    {
                        SkyFootColor = BackColor;
                    }

                    break;

                case "AMBIENT":
                    Ambient = ReadVector(ActiveStatement, 0);
                    break;

                case "LIGHT":
                    ListLightDirection.Add(ReadVector(ActiveStatement, 1));
                    ListLightColor.Add(ReadVector(ActiveStatement, 4));
                    break;

                case "PLIGHT":
                    ListPointLight.Add(CreatePointLight(ActiveStatement.GetNumber(1), ReadVector(ActiveStatement, 2), ReadVector(ActiveStatement, 5)));
                    break;

                case "FOG_ENABLE":
                    HasFog = ActiveStatement.GetInteger(0) != 0;
                    break;

                case "FOG":
                    FogNear = ActiveStatement.GetNumber(0);
                    FogFar = FogNear + (ActiveStatement.GetNumber(1) - FogNear) * GetFogStretch(ActiveStatement.GetNumber(5), ActiveStatement.GetNumber(6));
                    FogColor = ReadVector(ActiveStatement, 2) / FullColor;
                    FogShare = 1f - ActiveStatement.GetNumber(5) / FullColor;
                    break;
            }
        }

        /// <summary>
        /// FOG ends with how much of the model is left at the far distance and at the near one, of 255: the far distance at which none would be left is
        /// this many times farther.
        /// </summary>
        private static float GetFogStretch(float FarShare, float NearShare)
        {
            if (NearShare <= FarShare)
            {
                return 1f;
            }

            return FullColor / (NearShare - FarShare);
        }

        /// <summary>
        /// GetLightInfo with TIME_FLAG's second part: the first light comes from the sun of the hour, straight above at noon, never lower than a fifth.
        /// </summary>
        public void SetSun(float Hour)
        {
            if (ListLightDirection.Count == 0)
            {
                return;
            }

            float Angle = Hour * MathHelper.TwoPi / HoursPerDay;
            Vector3 Direction = Vector3.Normalize(Vector3.Transform(new Vector3(0f, -SunHeight, SunSide), Matrix.CreateRotationZ(Angle)));
            Direction.Y = Math.Max(Direction.Y, LowestSun);
            ListLightDirection[0] = Vector3.Normalize(Direction);
        }

        /// <summary>
        /// CMap::GetLightInfo of two sets: the light between the set of the hour and the next one, NextShare being the next one's. A set without fog takes
        /// from the fog of the other.
        /// </summary>
        public GridMapLight CreateBlend(GridMapLight NextLight, float NextShare)
        {
            GridMapLight Blend = new GridMapLight();
            Blend.BackColor = Color.Lerp(BackColor, NextLight.BackColor, NextShare);
            Blend.SkyFootColor = Color.Lerp(SkyFootColor, NextLight.SkyFootColor, NextShare);
            Blend.Ambient = Vector3.Lerp(Ambient, NextLight.Ambient, NextShare);
            Blend.CharacterLightRate = CharacterLightRate;
            Blend.CharacterAmbientRate = CharacterAmbientRate;
            Blend.CharacterMinimumRate = CharacterMinimumRate;
            Blend.ListPointLight.AddRange(ListPointLight);
            Blend.AddLights(this, 1f - NextShare);
            Blend.AddLights(NextLight, NextShare);
            for (int L = 0; L < Blend.ListLightDirection.Count; ++L)
            {
                if (Blend.ListLightDirection[L] != Vector3.Zero)
                {
                    Blend.ListLightDirection[L] = Vector3.Normalize(Blend.ListLightDirection[L]);
                }
            }

            return Blend;
        }

        private void AddLights(GridMapLight AddedLight, float Share)
        {
            for (int L = 0; L < AddedLight.ListLightDirection.Count; ++L)
            {
                if (L == ListLightDirection.Count)
                {
                    ListLightDirection.Add(Vector3.Zero);
                    ListLightColor.Add(Vector3.Zero);
                }

                ListLightDirection[L] += AddedLight.ListLightDirection[L] * Share;
                ListLightColor[L] += AddedLight.ListLightColor[L] * Share;
            }

            if (AddedLight.HasFog)
            {
                HasFog = true;
                FogNear += AddedLight.FogNear * Share;
                FogFar += AddedLight.FogFar * Share;
                FogColor += AddedLight.FogColor * Share;
                FogShare += AddedLight.FogShare * Share;
            }
        }

        /// <summary>
        /// mgRENDER_INFO::SetPlight: a light that reaches as far as its strongest channel lets it.
        /// </summary>
        public static PointLight CreatePointLight(float Power, Vector3 Position, Vector3 LightColor)
        {
            float Reach = Power * (float)Math.Sqrt(Math.Max(LightColor.X, Math.Max(LightColor.Y, LightColor.Z)));
            return new PointLight(Position, LightColor / CharacterModel.FullIntensity, Reach, Power);
        }

        private static Vector3 ReadVector(GridMapStatement ActiveStatement, int First)
        {
            return new Vector3(ActiveStatement.GetNumber(First), ActiveStatement.GetNumber(First + 1), ActiveStatement.GetNumber(First + 2));
        }

        public bool IsFogShown
        {
            get
            {
                return HasFog && FogShare >= LightestFogShare;
            }
        }

        /// <summary>
        /// DngMainDraw's fog, on all the map's models: clear at the near distance, only fog at the far one. The effect's fog hides everything in the
        /// end, so a fog that hides next to nothing however far (the circus tent's) is left out.
        /// </summary>
        public void SetFog(AlphaTestEffect ModelEffect)
        {
            ModelEffect.FogEnabled = IsFogShown;
            ModelEffect.FogStart = FogNear;
            ModelEffect.FogEnd = FogFar;
            ModelEffect.FogColor = FogColor;
        }

        /// <summary>
        /// Where the first light comes from, straight above on a map without lights.
        /// </summary>
        public Vector3 GetFirstDirection()
        {
            if (ListLightDirection.Count == 0)
            {
                return Vector3.Up;
            }

            return ListLightDirection[0];
        }

        /// <summary>
        /// The colour of the lit effects' sprites: they are drawn once the map's own light is back, not under the characters'.
        /// </summary>
        public Vector3 GetSpriteColor()
        {
            if (ListLightColor.Count == 0)
            {
                return Ambient;
            }

            return SpriteLightRate * ListLightColor[0] + Ambient;
        }

        /// <summary>
        /// The point light as it reaches a character: it comes from its place, stronger the nearer it is.
        /// </summary>
        public void SetPointLighting(DungeonLighting Lighting, Vector3 CharacterPosition)
        {
            if (ListPointLight.Count == 0)
            {
                return;
            }

            PointLight FirstLight = ListPointLight[0];
            Vector3 Direction = FirstLight.Position - CharacterPosition;
            float Level = CharacterModel.FullIntensity * PointLightRate * FirstLight.FullDistance / Math.Max(1f, Direction.Length());
            Lighting.SetLight(PointLightNumber, Direction, Vector3.Min(FirstLight.Color * Level, new Vector3(BrightestLight)));
        }

        /// <summary>
        /// Gives back the characters' last lights, whose places the lamps near them take.
        /// </summary>
        public void SetLastCharacterLights(DungeonLighting Lighting)
        {
            for (int L = FirstLampPlace; L < DungeonLighting.LightCount; ++L)
            {
                SetCharacterLight(Lighting, L);
            }
        }

        private void SetCharacterLight(DungeonLighting Lighting, int LightIndex)
        {
            if (LightIndex >= ListLightDirection.Count)
            {
                Lighting.SetLight(LightIndex + 1, Vector3.Zero, Vector3.Zero);
                return;
            }

            Lighting.SetLight(LightIndex + 1, ListLightDirection[LightIndex], Vector3.Min(ListLightColor[LightIndex] * CharacterLightRate, new Vector3(BrightestLight)));
        }

        /// <summary>
        /// The characters' light on this map.
        /// </summary>
        public void SetCharacterLighting(DungeonLighting Lighting)
        {
            for (int L = 0; L < DungeonLighting.LightCount; ++L)
            {
                SetCharacterLight(Lighting, L);
            }

            Lighting.Ambient = GetCharacterAmbient(Ambient);
        }

        /// <summary>
        /// CScene::GetCharaLighting: what a character takes of the ambient of the map around it.
        /// </summary>
        public Vector3 GetCharacterAmbient(Vector3 MapAmbient)
        {
            Vector3 CharacterAmbient = MapAmbient * CharacterAmbientRate;
            float Lowest = Math.Min(CharacterAmbient.X, Math.Min(CharacterAmbient.Y, CharacterAmbient.Z));
            float Raise = Math.Max(0f, CharacterMinimumRate * CharacterModel.FullIntensity - Lowest);
            return Vector3.Min(CharacterAmbient + new Vector3(Raise), new Vector3(CharacterModel.FullIntensity));
        }
    }
}
