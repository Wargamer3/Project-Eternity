using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The wakes around the eye, drawn from above into two maps before the scene: how they raise and tilt the water, and their froth. The
    // sea and the lakes read the maps, so a wake costs them the same however long it is and however many there are.
    public static class WakeMap
    {
        const int Size = 1024;
        // How many units the maps span.
        const float Span = 3072f;
        const double Texel = Span / (double)Size;
        // How tall a swimmer's ripples stand, and how fast and how wide they spread, as Wake Map.fx draws them.
        const float RippleHeight = 0.9f;
        const float RippleSpeed = 12f;
        const float RippleReach = 90f;

        static readonly WakeBatch Ripples = new WakeBatch("Ripples");
        static readonly WakeBatch Froth = new WakeBatch("Froth");

        static Effect MapEffect;
        static BlendState WakeBlend;
        static RenderTarget2D HeightTarget;
        static RenderTarget2D FrothTarget;
        static double CornerX;
        static double CornerZ;
        static bool HasWakes;

        public static void Prepare(GraphicsDevice Device, Matrix View)
        {
            HasWakes = WaterTrails.Live.Count > 0;
            if (!HasWakes)
            {
                return;
            }

            Ensure(Device);
            // The maps lie mostly ahead of the eye, on whole texels so the wakes do not swim as it moves.
            Matrix EyeWorld = Matrix.Invert(View);
            Vector3 Middle = EyeWorld.Translation + EyeWorld.Forward * Span * 0.25f;
            CornerX = Math.Floor((WorldAnchor.X + Middle.X - Span * 0.5d) / Texel) * Texel;
            CornerZ = Math.Floor((WorldAnchor.Z + Middle.Z - Span * 0.5d) / Texel) * Texel;
            Ripples.Clear();
            Froth.Clear();
            foreach (WaterWake ActiveWake in WaterTrails.Live)
            {
                AddWake(ActiveWake, WaterDraw.Time);
            }

            RenderTargetBinding[] ArrayTargets = Device.GetRenderTargets();
            Viewport Pane = Device.Viewport;
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRaster = Device.RasterizerState;
            Device.SetRenderTargets(HeightTarget, FrothTarget);
            Device.Clear(Color.Transparent);
            Device.BlendState = WakeBlend;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            MapEffect.Parameters["Span"].SetValue(Span);
            MapEffect.Parameters["Corner"].SetValue(Vector2.Zero);
            Ripples.Draw(Device, MapEffect);
            Froth.Draw(Device, MapEffect);
            foreach (WaterWake ActiveWake in WaterTrails.Live)
            {
                ActiveWake.Waves.Draw(Device, MapEffect, GetPlace(ActiveWake.Head), WaterDraw.Time);
            }

            Device.SetRenderTargets(ArrayTargets);
            Device.Viewport = Pane;
            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRaster;
        }

        // Gives a water shader the maps. Origin is the absolute point its own positions start from.
        public static void Apply(Effect Shader, Vector2 Origin)
        {
            if (!HasWakes)
            {
                Clear(Shader);
                return;
            }

            Shader.Parameters["WakeHeights"].SetValue(HeightTarget);
            Shader.Parameters["WakeFroths"].SetValue(FrothTarget);
            Shader.Parameters["WakeCorner"].SetValue(new Vector2(Convert.ToSingle(CornerX - Origin.X), Convert.ToSingle(CornerZ - Origin.Y)));
            Shader.Parameters["WakeSpan"].SetValue(Span);
        }

        // Leaves the water a shader draws without wakes.
        public static void Clear(Effect Shader)
        {
            Shader.Parameters["WakeSpan"].SetValue(0f);
        }

        static void AddWake(WaterWake Wake, float Now)
        {
            foreach (WaterPoint ActivePoint in Wake.Points)
            {
                AddRipple(ActivePoint, Now - ActivePoint.Born, 1f - WaterTrails.GetHullShare(ActivePoint.Speed, Wake.HalfWidth));
            }

            AddRipple(Wake.Head, Now - Wake.Head.Born, 1f - WaterTrails.GetHullShare(Wake.Head.Speed, Wake.HalfWidth));
            for (int P = 1; P < Wake.Points.Count; P++)
            {
                AddFroth(Wake.Points[P - 1], Wake.Points[P], Wake.HalfWidth, Now);
            }

            AddFroth(Wake.Points[Wake.Points.Count - 1], Wake.Head, Wake.HalfWidth, Now);
        }

        static Vector2 GetPlace(WaterPoint Point)
        {
            return new Vector2(Convert.ToSingle(Point.At.X - CornerX), Convert.ToSingle(Point.At.Y - CornerZ));
        }

        // The ripple that spreads from where a swimmer was.
        static void AddRipple(WaterPoint Point, float Age, float Strength)
        {
            if (Age < 0.05f || Age > WaterTrails.Life || Strength <= 0f)
            {
                return;
            }

            Vector2 Place = GetPlace(Point);
            float Reach = RippleSpeed * Age + RippleReach;
            Vector4 Shape = new Vector4(RippleHeight * Strength * (1f - Age / WaterTrails.Life), RippleSpeed * Age, 0f, 0f);
            Vector2 Side = new Vector2(Reach, -Reach);
            Ripples.AddQuad(new WakeVertex(Place - new Vector2(Reach), new Vector4(-Reach, -Reach, 0f, 0f), Shape),
                new WakeVertex(Place + Side, new Vector4(Side.X, Side.Y, 0f, 0f), Shape),
                new WakeVertex(Place + new Vector2(Reach), new Vector4(Reach, Reach, 0f, 0f), Shape),
                new WakeVertex(Place - Side, new Vector4(-Side.X, -Side.Y, 0f, 0f), Shape));
        }

        // The froth between two points of a trail.
        static void AddFroth(WaterPoint From, WaterPoint To, float HalfWidth, float Now)
        {
            Vector2 Path = To.At - From.At;
            float PathLength = Path.Length();
            if (PathLength < 0.01f)
            {
                return;
            }

            Vector2 Start = GetPlace(From);
            Vector2 Along = Path / PathLength * HalfWidth * 3f;
            Vector2 Across = new Vector2(-Along.Y, Along.X);
            Vector4 FromShape = new Vector4(Now - From.Born, Now - To.Born, HalfWidth, WaterTrails.GetHullShare(From.Speed, HalfWidth));
            Vector4 ToShape = FromShape;
            ToShape.W = WaterTrails.GetHullShare(To.Speed, HalfWidth);
            Vector2 FromLeft = -Along - Across;
            Vector2 FromRight = -Along + Across;
            Vector2 ToLeft = Path + Along - Across;
            Vector2 ToRight = Path + Along + Across;
            Froth.AddQuad(new WakeVertex(Start + FromLeft, new Vector4(FromLeft.X, FromLeft.Y, Path.X, Path.Y), FromShape),
                new WakeVertex(Start + ToLeft, new Vector4(ToLeft.X, ToLeft.Y, Path.X, Path.Y), ToShape),
                new WakeVertex(Start + ToRight, new Vector4(ToRight.X, ToRight.Y, Path.X, Path.Y), ToShape),
                new WakeVertex(Start + FromRight, new Vector4(FromRight.X, FromRight.Y, Path.X, Path.Y), FromShape));
        }

        static void Ensure(GraphicsDevice Device)
        {
            if (MapEffect != null && MapEffect.GraphicsDevice == Device)
            {
                return;
            }

            if (MapEffect != null)
            {
                MapEffect.Dispose();
                WakeBlend.Dispose();
                HeightTarget.Dispose();
                FrothTarget.Dispose();
            }

            MapEffect = new Effect(Device, File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "WakeMap.mgfx")));
            HeightTarget = new RenderTarget2D(Device, Size, Size, true, SurfaceFormat.HalfVector4, DepthFormat.None, 0, RenderTargetUsage.DiscardContents);
            FrothTarget = new RenderTarget2D(Device, Size, Size, true, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.DiscardContents);
            // Where wakes cross, their heights add up, while the thickest froth hides the other.
            WakeBlend = new BlendState();
            WakeBlend.IndependentBlendEnable = true;
            WakeBlend[0].ColorSourceBlend = Blend.One;
            WakeBlend[0].ColorDestinationBlend = Blend.One;
            WakeBlend[0].AlphaSourceBlend = Blend.One;
            WakeBlend[0].AlphaDestinationBlend = Blend.One;
            WakeBlend[1].ColorBlendFunction = BlendFunction.Max;
            WakeBlend[1].ColorSourceBlend = Blend.One;
            WakeBlend[1].ColorDestinationBlend = Blend.One;
            WakeBlend[1].AlphaBlendFunction = BlendFunction.Max;
            WakeBlend[1].AlphaSourceBlend = Blend.One;
            WakeBlend[1].AlphaDestinationBlend = Blend.One;
        }
    }
}
