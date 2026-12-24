using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The fires and the flares of a Dark Cloud 2 map (DrawFireEffect): each fire is a flame, drawn anew every tick, in a glow turned to red, and each
    /// flare a glow in its own colour, ten units nearer the camera so that the lamp does not cut it. All of them add to what is behind.
    /// </summary>
    public class GridFireEffect
    {
        private const string FlameName = "fire_wrk";
        private const string GlowName = "lightling";
        private const float FullColor = 128f;
        private const float FlameSize = 20f;
        private const float FlameRise = 0.4f;
        private const float FireGlowSize = 30f;
        private const float FireGlowRise = 0.3f;
        private const float FlareSize = 20f;
        private const float GlowTremble = 0.05f;
        private const float CameraPull = 10f;

        /// <summary>
        /// The glow of a fire keeps half of its green and a quarter of its blue.
        /// </summary>
        private static readonly Vector3 FireGlowTint = new Vector3(1f, 0.5f, 0.25f);

        private readonly GridMapTextures FlameTextures;
        private readonly Texture2D GlowSheet;
        private readonly BillboardSprite Billboard;
        private readonly GridFireHaze Haze;
        private readonly Random Dice;
        private Matrix DrawnView;
        private Matrix DrawnProjection;
        private Vector3 CameraPosition;
        private float FireGlowWidth;
        private float FlareWidth;
        private float FogStart;
        private float FogEnd;

        public GridFireEffect(GraphicsDevice g)
        {
            FlameTextures = new GridMapTextures(g, BrightSky2Content.FireEffectPath);
            GlowSheet = LoadGlow(g);
            Billboard = new BillboardSprite(g);
            Haze = new GridFireHaze(g);
            Dice = new Random();
        }

        private static Texture2D LoadGlow(GraphicsDevice g)
        {
            string GlowPath = BrightSky2Content.GetTexturePath(BrightSky2Content.FireEffectPath, GlowName);
            if (!File.Exists(GlowPath))
            {
                return null;
            }

            FileStream GlowStream = File.OpenRead(GlowPath);
            Texture2D LoadedGlow = Texture2D.FromStream(g, GlowStream);
            GlowStream.Close();
            return LoadedGlow;
        }

        /// <summary>
        /// The next picture of the flame, and the hot air above the fires a tick further.
        /// </summary>
        public void Step()
        {
            FlameTextures.Step();
            Haze.Step();
        }

        /// <summary>
        /// CMap::DrawFireEffect: the fires of the map and of its parts nearer than ShownDistance. Like the game's black fog, the map's takes their colour
        /// away without giving its own. ScreenPicture is what has been drawn so far, null when it cannot be read.
        /// </summary>
        public void Draw(GraphicsDevice g, GridFloorLights Lights, Matrix View, Matrix Projection, Vector3 ViewCenter, float ShownDistance, RenderTarget2D ScreenPicture)
        {
            if (GlowSheet == null || !FlameTextures.HasMovingPicture)
            {
                return;
            }

            DrawnView = View;
            DrawnProjection = Projection;
            CameraPosition = Matrix.Invert(View).Translation;
            FireGlowWidth = FireGlowSize * (1f + GlowTremble * ((float)Dice.NextDouble() - 0.5f));
            FlareWidth = FlareSize * (1f + GlowTremble * ((float)Dice.NextDouble() - 0.5f));
            SetFog(Lights.Map.Light);
            Haze.Start();
            float Hour = Lights.Map.ShownHour;
            DrawFires(g, Lights.Map.ListFire, Matrix.Identity, Hour);
            foreach (GridPartLight ActivePart in Lights.ListPart)
            {
                if (ActivePart.ListFire.Count == 0 || !ActivePart.IsShown)
                {
                    continue;
                }

                Matrix World = ActivePart.GetWorld();
                Vector3 Difference = World.Translation - ViewCenter;
                if (Difference.X * Difference.X + Difference.Z * Difference.Z <= ShownDistance * ShownDistance)
                {
                    DrawFires(g, ActivePart.ListFire, World, Hour);
                }
            }

            Haze.Draw(g, View, Projection, ScreenPicture);
        }

        private void DrawFires(GraphicsDevice g, List<GridMapFire> ListFire, Matrix World, float Hour)
        {
            foreach (GridMapFire ActiveFire in ListFire)
            {
                if (!ActiveFire.IsOn(Hour))
                {
                    continue;
                }

                Vector3 Position = Vector3.Transform(ActiveFire.Position, World);
                float Depth = -Vector3.Transform(Position, DrawnView).Z;
                float FogShare = GetFogShare(Depth);
                if (Depth <= CameraPull || FogShare >= 1f)
                {
                    continue;
                }

                Vector3 FireColor = ActiveFire.FireColor / FullColor * (1f - FogShare);
                if (ActiveFire.IsFlare)
                {
                    DrawGlow(g, Position, FlareWidth, ActiveFire.Scale, FireColor, 0f);
                    continue;
                }

                Vector3 FlameCenter = Position + new Vector3(0f, FlameRise * FlameSize * ActiveFire.Scale.Y, 0f);
                Billboard.DrawColored(g, DrawnView, DrawnProjection, FlameCenter, FlameSize * ActiveFire.Scale.X, FlameSize * ActiveFire.Scale.Y,
                    FlameTextures.GetDrawnPicture(FlameName), FlameTextures.GetDrawnPicture(FlameName).Bounds, FireColor);
                if (ActiveFire.HasGlow)
                {
                    DrawGlow(g, Position, FireGlowWidth, ActiveFire.Scale, FireColor * FireGlowTint, FireGlowRise);
                }

                if (ActiveFire.HasShimmer)
                {
                    Haze.Add(Position, ActiveFire.Scale, CameraPosition);
                }
            }
        }

        private void DrawGlow(GraphicsDevice g, Vector3 Position, float Width, Vector3 Scale, Vector3 GlowColor, float Rise)
        {
            Vector3 Center = Position + Vector3.Normalize(CameraPosition - Position) * CameraPull;
            Center.Y += Rise * Width * Scale.Y;
            Billboard.DrawColored(g, DrawnView, DrawnProjection, Center, Width * Scale.X, Width * Scale.Y, GlowSheet, GlowSheet.Bounds, GlowColor);
        }

        private void SetFog(GridMapLight MapLight)
        {
            FogStart = MapLight.FogNear;
            FogEnd = MapLight.FogFar;
            if (!MapLight.IsFogShown)
            {
                FogEnd = FogStart;
            }
        }

        private float GetFogShare(float Depth)
        {
            if (FogEnd <= FogStart)
            {
                return 0f;
            }

            return MathHelper.Clamp((Depth - FogStart) / (FogEnd - FogStart), 0f, 1f);
        }
    }
}
