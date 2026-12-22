using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The sky of a map in the open (CMapSky, map/def.sky): a ring of colour around the camera, from the light's BGCOLOR at its top to its BGCOLOR2 at
    /// the horizon, then the stars of the night, the sun or the moon, and the clouds of the hour, which turn slowly. All are drawn again upside down
    /// under the horizon, before anything else.
    /// </summary>
    public class GridSky
    {
        /// <summary>
        /// MAP_TIME_BAND, the numbers of def.sky's models.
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
        /// sky_bg.mds: a ring of eight sides.
        /// </summary>
        private const int SideCount = 8;
        private const float RingRadius = 13200f;
        private const float RingHeight = 6000f;
        private const float RingNearPlane = 10f;
        private const float RingFarPlane = 40000f;

        /// <summary>
        /// SKY_ANIME: the turn of the clouds in a tick, in degrees.
        /// </summary>
        private const float CloudTurn = 0.023f;
        private const string LowCloudNode = "kumo0";
        private const string HighCloudNode = "kumo1";

        /// <summary>
        /// The PS2's full colour, 128: a brighter one saturates.
        /// </summary>
        private const float ColorScale = 255f / 128f;

        private readonly VertexPositionColor[] ArrayVertex;
        private readonly BasicEffect RingEffect;
        private readonly CharacterModel[] ArraySkyModel;
        private readonly CharacterModel[] ArraySunModel;
        private readonly GridMapScript Map;
        private float CloudAngle;

        /// <summary>
        /// The sky and the sun models are those of the day, the evening, the night and the morning.
        /// </summary>
        public GridSky(GraphicsDevice g, CharacterModel[] ArraySkyModel, CharacterModel[] ArraySunModel, GridMapScript Map)
        {
            this.ArraySkyModel = ArraySkyModel;
            this.ArraySunModel = ArraySunModel;
            this.Map = Map;
            CloudAngle = 0f;
            RingEffect = new BasicEffect(g);
            RingEffect.VertexColorEnabled = true;
            RingEffect.LightingEnabled = false;
            RingEffect.FogEnabled = false;
            ArrayVertex = new VertexPositionColor[(SideCount + 1) * 2];
        }

        /// <summary>
        /// The ring in the colours of the light the map has now.
        /// </summary>
        private void SetRing()
        {
            Color TopColor = GetBrightColor(Map.Light.BackColor);
            Color FootColor = GetBrightColor(Map.Light.SkyFootColor);
            for (int S = 0; S <= SideCount; ++S)
            {
                float Angle = S * MathHelper.TwoPi / SideCount;
                Vector3 Foot = new Vector3((float)Math.Sin(Angle) * RingRadius, 0f, (float)Math.Cos(Angle) * RingRadius);
                ArrayVertex[S * 2] = new VertexPositionColor(Foot, FootColor);
                ArrayVertex[S * 2 + 1] = new VertexPositionColor(Foot + new Vector3(0f, RingHeight, 0f), TopColor);
            }
        }

        private static Color GetBrightColor(Color MapColor)
        {
            return new Color(MapColor.ToVector3() * ColorScale);
        }

        public static DayBands GetDayBand(int Hour)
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

        public void Step()
        {
            CloudAngle = MathHelper.WrapAngle(CloudAngle + MathHelper.ToRadians(CloudTurn));
        }

        /// <summary>
        /// The sky of the hour around the camera, its horizon at the map's height for it. What comes after is drawn over it.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix CameraProjection, Vector3 CameraPosition, int Hour)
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
            int ShownHour = Map.GetShownHour(Hour);
            DayBands Band = GetDayBand(ShownHour);
            CharacterModel SkyModel = ArraySkyModel[(int)Band];
            if (Band == DayBands.Night)
            {
                DrawModel(g, gameTime, ModelEffect, View, SkyProjection, SkyModel, Place);
                DrawModel(g, gameTime, ModelEffect, View, SkyProjection, SkyModel, MirroredPlace);
                DrawSun(g, gameTime, ModelEffect, View, SkyProjection, Center, ShownHour, Band);
            }
            else
            {
                DrawSun(g, gameTime, ModelEffect, View, SkyProjection, Center, ShownHour, Band);
                Matrix Turn = Matrix.Identity;
                if (Band == DayBands.Day)
                {
                    SkyModel.SetNodeTurn(LowCloudNode, new Vector3(0f, CloudAngle, 0f));
                    SkyModel.SetNodeTurn(HighCloudNode, new Vector3(0f, -CloudAngle, 0f));
                }
                else
                {
                    Turn = Matrix.CreateRotationY(CloudAngle);
                }

                DrawModel(g, gameTime, ModelEffect, View, SkyProjection, SkyModel, Turn * Place);
                DrawModel(g, gameTime, ModelEffect, View, SkyProjection, SkyModel, Turn * MirroredPlace);
            }

            g.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            g.DepthStencilState = DepthStencilState.Default;
        }

        private static void DrawModel(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix SkyProjection, CharacterModel DrawnModel,
            Matrix World)
        {
            DrawnModel.SetUnlit();
            DrawnModel.SetColor(new Vector3(CharacterModel.FullIntensity));
            DrawnModel.Draw(g, gameTime, ModelEffect, View, SkyProjection, World, 1f);
        }

        /// <summary>
        /// The sun, or at night the moon across from it, facing the camera while it is over the horizon; the sun again under it.
        /// </summary>
        private void DrawSun(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix SkyProjection, Vector3 Center, int ShownHour,
            DayBands Band)
        {
            Matrix HourTurn = Matrix.CreateRotationZ(ShownHour * MathHelper.TwoPi / HoursPerDay) * Matrix.CreateRotationY(Map.SunAngle);
            Vector3 Place = SunDistance * Vector3.Normalize(Vector3.Transform(new Vector3(0f, -SunHeight, SunSide), HourTurn));
            Place.Y += Center.Y;
            if (Band == DayBands.Night)
            {
                Place.Y = -Place.Y;
            }

            if (Place.Y <= Center.Y)
            {
                return;
            }

            Matrix Facing = View;
            Facing.Translation = Vector3.Zero;
            Facing = Matrix.Transpose(Facing);
            CharacterModel SunModel = ArraySunModel[(int)Band];
            DrawModel(g, gameTime, ModelEffect, View, SkyProjection, SunModel,
                Facing * Matrix.CreateTranslation(Center.X + Place.X, Place.Y, Center.Z + Place.Z));
            if (Band != DayBands.Night)
            {
                DrawModel(g, gameTime, ModelEffect, View, SkyProjection, SunModel,
                    Facing * Matrix.CreateTranslation(Center.X + Place.X, Center.Y - Place.Y, Center.Z + Place.Z));
            }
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
