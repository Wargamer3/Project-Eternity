using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The sky of a map in the open (CMapSky, the map's own .sky or map/def.sky): a ring of colour around the camera, from the light's BGCOLOR at its top to its BGCOLOR2 at
    /// the horizon, then the stars of the night, the sun or the moon, and the clouds of the hour, which turn slowly. All are drawn again upside down
    /// under the horizon, before anything else.
    /// </summary>
    public class GridSky
    {
        /// <summary>
        /// MAP_TIME_BAND, the numbers of a .sky's models.
        /// </summary>
        public enum DayBands { Day, Evening, Night, Morning }

        private const int MorningHour = 6;
        private const int DayHour = 9;
        private const int EveningHour = 17;
        private const int NightHour = 21;

        /// <summary>
        /// GetSunPoint and GetSunPosition: where the sun stands at midnight, turned by the hour, this far from the camera.
        /// </summary>
        private const float SunHeight = 1900f;
        private const float SunSide = 700f;
        private const float SunDistance = 5000f;
        private const float HoursPerDay = 24f;

        /// <summary>
        /// GetLightingSunRatio: the moon fades from the first of these hours and is gone at the second; the morning's sun only comes with the morning.
        /// </summary>
        private const float MoonFadeHour = 3f;
        private const float MoonEndHour = 4f;
        private const int BandCount = 4;

        /// <summary>
        /// DrawLensFlare's colours by part of the day, 1 leaving the light as it is; none at night.
        /// </summary>
        private static readonly Vector3[] ArrayFlareColor = { Vector3.One, new Vector3(1.5f, 0.75f, 0f), Vector3.Zero, Vector3.One };

        /// <summary>
        /// sky_bg.mds: a ring of eight sides.
        /// </summary>
        private const int SideCount = 8;
        private const float RingRadius = 13200f;
        private const float RingHeight = 6000f;
        private const float RingNearPlane = 10f;
        private const float RingFarPlane = 40000f;

        private readonly VertexPositionColor[] ArrayVertex;
        private readonly BasicEffect RingEffect;
        private readonly GridSkyScript SkyScript;

        /// <summary>
        /// By part of the day, null where the sky has none.
        /// </summary>
        private readonly CharacterModel[] ArraySkyModel;
        private readonly CharacterModel[] ArrayBackModel;
        private readonly CharacterModel[] ArraySunModel;
        private readonly GridMapScript Map;

        /// <summary>
        /// How much of each part of the day's sky, then of its sun or moon, the hour shows.
        /// </summary>
        private readonly float[] ArrayBandShare;
        private readonly float[] ArraySunShare;
        private int Age;

        public GridSky(GraphicsDevice g, GridSkyScript SkyScript, CharacterModel[] ArraySkyModel, CharacterModel[] ArrayBackModel, CharacterModel[] ArraySunModel,
            GridMapScript Map)
        {
            this.SkyScript = SkyScript;
            this.ArraySkyModel = ArraySkyModel;
            this.ArrayBackModel = ArrayBackModel;
            this.ArraySunModel = ArraySunModel;
            this.Map = Map;
            Age = 0;
            ArrayBandShare = new float[BandCount];
            ArraySunShare = new float[BandCount];
            RingEffect = new BasicEffect(g);
            RingEffect.VertexColorEnabled = true;
            RingEffect.LightingEnabled = false;
            RingEffect.FogEnabled = false;
            ArrayVertex = new VertexPositionColor[(SideCount + 1) * 2];
        }

        /// <summary>
        /// The ring in the colours of the light the map has now. It has no texture, so its colours are the screen's own and its top meets the cleared
        /// background without a seam.
        /// </summary>
        private void SetRing()
        {
            Color TopColor = Map.Light.BackColor;
            Color FootColor = Map.Light.SkyFootColor;
            for (int S = 0; S <= SideCount; ++S)
            {
                float Angle = S * MathHelper.TwoPi / SideCount;
                Vector3 Foot = new Vector3((float)Math.Sin(Angle) * RingRadius, 0f, (float)Math.Cos(Angle) * RingRadius);
                ArrayVertex[S * 2] = new VertexPositionColor(Foot, FootColor);
                ArrayVertex[S * 2 + 1] = new VertexPositionColor(Foot + new Vector3(0f, RingHeight, 0f), TopColor);
            }
        }

        public static DayBands GetDayBand(float Hour)
        {
            if (Hour >= MorningHour && Hour < DayHour)
            {
                return DayBands.Morning;
            }

            if (Hour >= DayHour && Hour < EveningHour)
            {
                return DayBands.Day;
            }

            if (Hour >= EveningHour && Hour < NightHour)
            {
                return DayBands.Evening;
            }

            return DayBands.Night;
        }

        /// <summary>
        /// How far the last hour of a part of the day has turned it into the next one, 0 before that hour.
        /// </summary>
        private static float GetNextShare(float ShownHour, out DayBands Band, out DayBands NextBand)
        {
            Band = GetDayBand(ShownHour);
            NextBand = GetDayBand((ShownHour + 1f) % HoursPerDay);
            if (NextBand == Band)
            {
                return 0f;
            }

            return ShownHour - (float)Math.Floor(ShownHour);
        }

        /// <summary>
        /// GetLightingRatio and GetLightingSunRatio.
        /// </summary>
        private void SetShares(float ShownHour)
        {
            const int Night = (int)DayBands.Night;
            DayBands Band;
            DayBands NextBand;
            float NextShare = GetNextShare(ShownHour, out Band, out NextBand);
            Array.Clear(ArrayBandShare, 0, BandCount);
            ArrayBandShare[(int)NextBand] = NextShare;
            ArrayBandShare[(int)Band] = 1f - NextShare;
            ArrayBandShare.CopyTo(ArraySunShare, 0);
            if (ShownHour < MorningHour)
            {
                if (ShownHour > MoonEndHour)
                {
                    ArraySunShare[Night] = 0f;
                    ArraySunShare[(int)DayBands.Morning] = 0f;
                }
                else if (ShownHour > MoonFadeHour)
                {
                    ArraySunShare[Night] = MoonEndHour - ShownHour;
                }
            }

            if (ArraySunShare[Night] > 0f)
            {
                ArraySunShare[(int)DayBands.Morning] = 0f;
                ArraySunShare[(int)DayBands.Evening] = 0f;
            }
        }

        public void Step()
        {
            ++Age;
        }

        /// <summary>
        /// The sky of the hour around the camera, its horizon at the map's height for it. What comes after is drawn over it.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix CameraProjection, Vector3 CameraPosition, float Hour)
        {
            SetRing();
            Matrix SkyProjection = CameraProjection;
            SkyProjection.M33 = RingFarPlane / (RingNearPlane - RingFarPlane);
            SkyProjection.M43 = RingNearPlane * RingFarPlane / (RingNearPlane - RingFarPlane);
            Vector3 Center = new Vector3(CameraPosition.X, Map.SkyHeight, CameraPosition.Z);
            Matrix Place = Matrix.CreateTranslation(Center);
            Matrix MirroredPlace = Matrix.CreateScale(1f, -1f, 1f) * Place;
            g.DepthStencilState = DepthStencilState.None;
            RingEffect.View = View;
            RingEffect.Projection = SkyProjection;
            DrawRing(g, Place);
            DrawRing(g, MirroredPlace);
            ModelEffect.FogEnabled = false;
            float ShownHour = Map.GetShownHour(Hour);
            SetShares(ShownHour);
            for (int B = 0; B < BandCount; ++B)
            {
                CharacterModel BackModel = ArrayBackModel[B];
                if (BackModel != null && ArrayBandShare[B] > 0f)
                {
                    Matrix Turn = Matrix.CreateRotationY(GetTurnAngle(SkyScript.ArrayBackSpeed[B]));
                    TurnClouds(BackModel, SkyScript.ListBackTurn, B);
                    DrawModel(g, gameTime, ModelEffect, View, SkyProjection, BackModel, Turn * Place, ArrayBandShare[B]);
                    DrawModel(g, gameTime, ModelEffect, View, SkyProjection, BackModel, Turn * MirroredPlace, ArrayBandShare[B]);
                }
            }

            for (int B = 0; B < BandCount; ++B)
            {
                if (ArraySunModel[B] != null && ArraySunShare[B] > 0f)
                {
                    DrawSun(g, gameTime, ModelEffect, View, SkyProjection, Center, ShownHour, B);
                }
            }

            for (int B = 0; B < BandCount; ++B)
            {
                CharacterModel SkyModel = ArraySkyModel[B];
                if (SkyModel != null && ArrayBandShare[B] > 0f)
                {
                    Matrix Turn = Matrix.CreateRotationY(GetTurnAngle(SkyScript.ArraySkySpeed[B]));
                    TurnClouds(SkyModel, SkyScript.ListSkyTurn, B);
                    DrawModel(g, gameTime, ModelEffect, View, SkyProjection, SkyModel, Turn * Place, ArrayBandShare[B]);
                    DrawModel(g, gameTime, ModelEffect, View, SkyProjection, SkyModel, Turn * MirroredPlace, ArrayBandShare[B]);
                }
            }

            g.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            g.DepthStencilState = DepthStencilState.Default;
        }

        private float GetTurnAngle(float Speed)
        {
            return MathHelper.WrapAngle(Age * Speed);
        }

        private void TurnClouds(CharacterModel LayerModel, List<GridSkyTurn> ListTurn, int Band)
        {
            foreach (GridSkyTurn ActiveTurn in ListTurn)
            {
                if (ActiveTurn.Band == Band)
                {
                    LayerModel.SetNodeTurn(ActiveTurn.NodeName, new Vector3(0f, GetTurnAngle(ActiveTurn.Speed), 0f));
                }
            }
        }

        private static void DrawModel(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix SkyProjection, CharacterModel DrawnModel,
            Matrix World, float Share)
        {
            DrawnModel.SetUnlit();
            DrawnModel.SetColor(new Vector3(CharacterModel.FullIntensity));
            DrawnModel.Draw(g, gameTime, ModelEffect, View, SkyProjection, World, Share);
        }

        /// <summary>
        /// The sun, or while any of the night shows the moon across from it, facing the camera while it is over the horizon; the sun again under it.
        /// </summary>
        private void DrawSun(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix SkyProjection, Vector3 Center, float ShownHour,
            int Band)
        {
            DayBands PlaceBand = DayBands.Day;
            if (ArrayBandShare[(int)DayBands.Night] > 0f)
            {
                PlaceBand = DayBands.Night;
            }

            Vector3 Place = GetSunOffset(Center, ShownHour, PlaceBand);
            if (Place.Y <= Center.Y)
            {
                return;
            }

            Matrix Facing = View;
            Facing.Translation = Vector3.Zero;
            Facing = Matrix.Transpose(Facing);
            CharacterModel SunModel = ArraySunModel[Band];
            DrawModel(g, gameTime, ModelEffect, View, SkyProjection, SunModel,
                Facing * Matrix.CreateTranslation(Center.X + Place.X, Place.Y, Center.Z + Place.Z), ArraySunShare[Band]);
            if (Band != (int)DayBands.Night)
            {
                DrawModel(g, gameTime, ModelEffect, View, SkyProjection, SunModel,
                    Facing * Matrix.CreateTranslation(Center.X + Place.X, Center.Y - Place.Y, Center.Z + Place.Z), ArraySunShare[Band]);
            }
        }

        /// <summary>
        /// Where the sun or the moon stands from the camera, its height being the world's.
        /// </summary>
        private Vector3 GetSunOffset(Vector3 Center, float ShownHour, DayBands Band)
        {
            Matrix HourTurn = Matrix.CreateRotationZ(ShownHour * MathHelper.TwoPi / HoursPerDay) * Matrix.CreateRotationY(Map.SunAngle);
            Vector3 Place = SunDistance * Vector3.Normalize(Vector3.Transform(new Vector3(0f, -SunHeight, SunSide), HourTurn));
            Place.Y += Center.Y;
            if (Band == DayBands.Night)
            {
                Place.Y = -Place.Y;
            }

            return Place;
        }

        public DayBands GetShownBand(float Hour)
        {
            return GetDayBand(Map.GetShownHour(Hour));
        }

        /// <summary>
        /// Where the sun or the moon of the hour is in the world. False when the sky shows none.
        /// </summary>
        public bool GetSunPlace(Vector3 CameraPosition, float Hour, out Vector3 Place)
        {
            DayBands Band = GetShownBand(Hour);
            Vector3 Center = new Vector3(CameraPosition.X, Map.SkyHeight, CameraPosition.Z);
            Vector3 Offset = GetSunOffset(Center, Map.GetShownHour(Hour), Band);
            Place = new Vector3(Center.X + Offset.X, Offset.Y, Center.Z + Offset.Z);
            return ArraySunModel[(int)Band] != null && Offset.Y > Center.Y;
        }

        /// <summary>
        /// GetLightingFlareRatio: the colour of the sun's glare, the last hour of each part of the day turning it into the next part's.
        /// </summary>
        public Vector3 GetFlareColor(float Hour)
        {
            float ShownHour = Map.GetShownHour(Hour);
            DayBands Band;
            DayBands NextBand;
            float Blend = GetNextShare(ShownHour, out Band, out NextBand);
            return Vector3.Lerp(ArrayFlareColor[(int)Band], ArrayFlareColor[(int)NextBand], Blend);
        }

        /// <summary>
        /// GetSunPosition for the glare, whether the sun is over the horizon or not.
        /// </summary>
        public Vector3 GetFlarePlace(Vector3 CameraPosition, float Hour)
        {
            Vector3 Center = new Vector3(CameraPosition.X, Map.SkyHeight, CameraPosition.Z);
            Vector3 Offset = GetSunOffset(Center, Map.GetShownHour(Hour), DayBands.Day);
            return new Vector3(Center.X + Offset.X, Offset.Y, Center.Z + Offset.Z);
        }

        private void DrawRing(GraphicsDevice g, Matrix World)
        {
            RingEffect.World = World;
            foreach (EffectPass ActivePass in RingEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserPrimitives(PrimitiveType.TriangleStrip, ArrayVertex, 0, SideCount * 2);
            }
        }

        public void Dispose()
        {
            RingEffect.Dispose();
        }
    }
}
