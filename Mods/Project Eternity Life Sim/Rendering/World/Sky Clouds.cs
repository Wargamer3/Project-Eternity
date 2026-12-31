using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The clouds of the sky, with Sky Clouds.fx. They are too heavy to draw at each frame: a picture of the whole sky is drawn a tile at a time, and the sky turns
    // from the last one to the new one while the next is on its way. It moves both with the wind in between.
    public sealed class SkyClouds
    {
        const int PictureSize = 2048;
        const int TilesPerSide = 16;
        const int TileCount = TilesPerSide * TilesPerSide;
        // As in Cloud Grain.fx.
        const int GrainSize = 128;
        // How long a picture takes.
        const float PictureSeconds = 4f;
        // A slow frame leaves the tiles past this many to the ones after it.
        const int MostTiles = 6;
        // Where the clouds are taken to be when a picture is turned to follow them, over their underside.
        const float HeightOverBase = 4500f;
        const float LeastRoof = 1000f;
        // How fast the puffs rise through the clouds, in world units a second.
        const float RiseSpeed = 45f;
        // The sun lights the clouds until it is this far under the horizon.
        const float LastSunHeight = -0.04f;

        readonly Effect Shade;
        readonly RenderTarget3D Grain;
        readonly VertexPosition[] ArrayCorner;
        // The sky shows the first two, and the third is on its way.
        SkyPicture OldPicture;
        SkyPicture NewPicture;
        SkyPicture NextPicture;
        bool HasPicture;
        bool HasOldPicture;
        int DrawnTiles;
        float TilesDue;
        float LastClock;

        public SkyClouds(GraphicsDevice Device, Texture2D CloudCells)
        {
            string FolderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders");
            ArrayCorner = new VertexPosition[4];
            OldPicture = new SkyPicture(Device, PictureSize);
            NewPicture = new SkyPicture(Device, PictureSize);
            NextPicture = new SkyPicture(Device, PictureSize);
            Grain = new RenderTarget3D(Device, GrainSize, GrainSize, GrainSize, true, SurfaceFormat.Color, DepthFormat.None);
            Shade = new Effect(Device, File.ReadAllBytes(Path.Combine(FolderPath, "SkyClouds.mgfx")));
            DrawGrain(Device, Path.Combine(FolderPath, "CloudGrain.mgfx"));
            Shade.Parameters["CloudCells"].SetValue(CloudCells);
            Shade.Parameters["CloudGrain"].SetValue(Grain);
        }

        // Eye is an absolute place.
        public void Prepare(GraphicsDevice Device, Vector3 Eye)
        {
            float Clock = SkyDraw.CloudClock;
            float Elapsed = Math.Max(0f, Clock - LastClock);
            LastClock = Clock;
            if (!HasPicture || NewPicture.HasSkyJumped(Eye))
            {
                Begin(Eye);
                DrawWhole(Device);
                return;
            }

            if (DrawnTiles == 0)
            {
                Begin(Eye);
            }

            TilesDue = Math.Min(TilesDue + Elapsed * TileCount / PictureSeconds, MostTiles);
            int NextTiles = (int)TilesDue;
            if (NextTiles == 0)
            {
                return;
            }

            TilesDue -= NextTiles;
            NextTiles = Math.Min(NextTiles, TileCount - DrawnTiles);
            DrawTiles(Device, DrawnTiles, NextTiles);
            DrawnTiles += NextTiles;
            if (DrawnTiles == TileCount)
            {
                TurnToNext();
                HasOldPicture = true;
            }
        }

        // Gives the sky's shader the two pictures it turns between.
        public void Apply(Effect Sky, Vector3 Eye)
        {
            float NewShare = 1f;
            if (HasOldPicture)
            {
                NewShare = DrawnTiles / (float)TileCount;
            }

            Sky.Parameters["OldClouds"].SetValue(OldPicture.Map);
            Sky.Parameters["NewClouds"].SetValue(NewPicture.Map);
            Sky.Parameters["NewShare"].SetValue(NewShare);
            Sky.Parameters["CloudRoof"].SetValue(Math.Max(LeastRoof, SkyDraw.CloudBase + HeightOverBase - Eye.Y));
            Sky.Parameters["OldShift"].SetValue(OldPicture.GetShift(Eye, SkyDraw.CloudDrift));
            Sky.Parameters["NewShift"].SetValue(NewPicture.GetShift(Eye, SkyDraw.CloudDrift));
        }

        void Begin(Vector3 Eye)
        {
            NextPicture.Eye = Eye;
            NextPicture.Drift = SkyDraw.CloudDrift;
            NextPicture.SunDirection = SkyDraw.SunDirection;
            NextPicture.Cover = SkyDraw.Cover;
            NextPicture.CloudBase = SkyDraw.CloudBase;
            NextPicture.Rise = SkyDraw.CloudClock * RiseSpeed;
            if (SkyDraw.SunDirection.Y > LastSunHeight)
            {
                NextPicture.LightDirection = SkyDraw.SunDirection;
            }
            else
            {
                NextPicture.LightDirection = SkyDraw.NightKeyDirection;
            }
        }

        // At the start, and when the sky has changed at once, the sky shows the new picture alone.
        void DrawWhole(GraphicsDevice Device)
        {
            DrawTiles(Device, 0, TileCount);
            TurnToNext();
            HasPicture = true;
            HasOldPicture = false;
            TilesDue = 0f;
        }

        void TurnToNext()
        {
            SkyPicture Freed = OldPicture;
            OldPicture = NewPicture;
            NewPicture = NextPicture;
            NextPicture = Freed;
            DrawnTiles = 0;
        }

        void DrawTiles(GraphicsDevice Device, int FirstTile, int Count)
        {
            Shade.Parameters["CloudEye"].SetValue(NextPicture.Eye);
            Shade.Parameters["CloudDrift"].SetValue(NextPicture.Drift);
            Shade.Parameters["Cloud"].SetValue(NextPicture.Cover);
            Shade.Parameters["CloudBase"].SetValue(NextPicture.CloudBase);
            Shade.Parameters["CloudRise"].SetValue(NextPicture.Rise);
            Shade.Parameters["LightDir"].SetValue(NextPicture.LightDirection);
            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            Viewport Pane = Device.Viewport;
            Device.SetRenderTarget(NextPicture.Map);
            SetPlainStates(Device);
            for (int T = FirstTile; T < FirstTile + Count; T++)
            {
                DrawSquare(Device, Shade, new Vector2(T % TilesPerSide, T / TilesPerSide) * 2f / TilesPerSide - Vector2.One, 2f / TilesPerSide);
            }

            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = Pane;
        }

        void DrawGrain(GraphicsDevice Device, string ShaderPath)
        {
            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            Viewport Pane = Device.Viewport;
            using (Effect GrainShade = new Effect(Device, File.ReadAllBytes(ShaderPath)))
            {
                for (int S = 0; S < GrainSize; S++)
                {
                    Device.SetRenderTarget(Grain, S);
                    SetPlainStates(Device);
                    GrainShade.Parameters["Slice"].SetValue((S + 0.5f) / GrainSize);
                    DrawSquare(Device, GrainShade, -Vector2.One, 2f);
                }
            }

            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = Pane;
        }

        static void SetPlainStates(GraphicsDevice Device)
        {
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
        }

        // Low is its lowest corner on the target, whose sides go from -1 to 1.
        void DrawSquare(GraphicsDevice Device, Effect Shader, Vector2 Low, float Side)
        {
            for (int C = 0; C < ArrayCorner.Length; C++)
            {
                ArrayCorner[C] = new VertexPosition(new Vector3(Low.X + Side * (C & 1), Low.Y + Side * (C >> 1), 0f));
            }

            foreach (EffectPass Pass in Shader.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleStrip, ArrayCorner, 0, 2);
            }
        }
    }
}
