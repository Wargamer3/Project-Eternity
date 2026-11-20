using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class TerrainMaterials
    {
        static readonly HashSet<string> Missing;
        static readonly ConditionalWeakTable<GraphicsDevice, ContentManager> TextureContent;
        const string TextureRoot = "Life Sim/Assets/Textures";
        static byte[][] Heights;
        static float[] Means;
        static int Width, Height;
        static bool Tried;
        public const float TileSize = 26f;

        static TerrainMaterials()
        {
            Missing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            TextureContent = new();
        }

        public static string TexturePath(string Relative)
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", TextureRoot, Relative);
        }

        internal static Texture2D LoadTexture(GraphicsDevice Device, string Name)
        {
            string Asset = TextureRoot + "/" + Name;
            try
            {
                ContentManager Content = TextureContent.GetValue(Device, Graphics => new ContentManager(new TextureServices(Graphics), Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content")));
                return Content.Load<Texture2D>(Asset);
            }
            catch (ContentLoadException Error)
            {
                ReportMissing(Asset, Error.Message);
                return null;
            }
        }

        // The world renderer also runs in editor previews and without a Game instance.
        sealed class TextureServices : IServiceProvider, IGraphicsDeviceService
        {
            public GraphicsDevice GraphicsDevice { get; }
            public TextureServices(GraphicsDevice Device) => GraphicsDevice = Device;
            public object GetService(Type ServiceType)
            {
                if (ServiceType == typeof(IGraphicsDeviceService))
                {
                    return this;
                }
                else
                {
                    return null;
                }
            }
            public event EventHandler<EventArgs> DeviceCreated { add { } remove { } }
            public event EventHandler<EventArgs> DeviceDisposing { add { } remove { } }
            public event EventHandler<EventArgs> DeviceResetting { add { } remove { } }
            public event EventHandler<EventArgs> DeviceReset { add { } remove { } }
        }
        public static void ReportMissing(string PathName, string Reason = null)
        {
            if (!Missing.Add(PathName))
            {
                return;
            }
        
            string MessageAdjustment;

            if (Reason == null)
            {
                MessageAdjustment = "";
            }
            else
            {
                MessageAdjustment = " (" + Reason + ")";
            }

            string Message = "Life Sim texture unavailable: " + PathName + (MessageAdjustment);
            Trace.TraceWarning(Message);
            if (string.IsNullOrEmpty(ProjectEternity.GameScreens.PictureOptions.RenderDiagnostic))
            {
                ProjectEternity.GameScreens.PictureOptions.RenderDiagnostic = Message;
            }
        }
        public static Vector4 SoilMix(float WorldHeight, float NormalY, float Wet)
        {
            WorldSlot Slot2 = WorldStream.Slot;

            float? ElevationScale2 = null;

            if (Slot2 != null)
            {
                ElevationScale2 = Slot2.ElevationScale;
            }

            float? ElevationScale3 = ElevationScale2;

            float ElevationScaleOrDefault;

            if (ElevationScale3 != null)
            {
                ElevationScaleOrDefault = ElevationScale3.Value;
            }
            else
            {
                ElevationScaleOrDefault = 1f;
            }

            float Scale = Math.Max(1f, ElevationScaleOrDefault);
            float H = Ocean.Level + (WorldHeight - Ocean.Level) / Scale;
            float Slope = (float)Math.Sqrt(Math.Max(0, 1 - NormalY * NormalY)) / Math.Max(NormalY, 0.001f);
            float Sand = (1 - Smooth(Ocean.Level + 4.5f, Ocean.Level + 8f, H)) * (1 - Smooth(0.1f, 0.38f, Slope));
            float Beach = 1 - Smooth(Ocean.Level + 0.3f, Ocean.Level + 4.5f, H);
            float Damp = MathHelper.Clamp(Wet, 0, 1);
            return new Vector4(1 - Sand, Sand * (1 - Beach), Sand * Beach * (1 - Damp), Sand * Beach * Damp);
        }
        static float Smooth(float A, float B, float V)
        {
            float T = MathHelper.Clamp((V - A) / (B - A), 0, 1); return T * T * (3 - 2 * T);
        }
        public static float Relief(Vector2 World, HeightVertex Vertex)
        {
            EnsureHeights();
            if (Heights == null)
            {
                return 0;
            }
        
            Vector4 Soil = SoilMix(Vertex.Position.Y, Vertex.Normal.Y, Vertex.Wet);
            float Value = Sample(0, World) * Vertex.Blend.X + Sample(2, World) * Vertex.Blend.Z;
            Value += Vertex.Blend.Y * (Sample(1, World) * Soil.X + Sample(3, World) * Soil.Y + Sample(4, World) * Soil.Z + Sample(5, World) * Soil.W);
            return MathHelper.Clamp(Value * 2, -1, 1);
        }
        static float Sample(int Material, Vector2 World)
        {
            float U = World.X / TileSize, V = World.Y / TileSize;
            float X = (U - (float)Math.Floor(U)) * Width - 0.5f;
            float Y = (V - (float)Math.Floor(V)) * Height - 0.5f;
            int IX = (int)Math.Floor(X), IY = (int)Math.Floor(Y);
            int X0 = (IX % Width + Width) % Width, Y0 = (IY % Height + Height) % Height;
            int X1 = (X0 + 1) % Width, Y1 = (Y0 + 1) % Height;
            byte[] ArrayData = Heights[Material];
            return MathHelper.Lerp(MathHelper.Lerp(ArrayData[Y0 * Width + X0], ArrayData[Y0 * Width + X1], X - IX), MathHelper.Lerp(ArrayData[Y1 * Width + X0], ArrayData[Y1 * Width + X1], X - IX),
                Y - IY) / 255f - Means[Material];
        }
        static void EnsureHeights()
        {
            if (Tried)
            {
                return;
            }
        
            Tried = true;
            string PathName = TexturePath(Path.Combine("Prepared", "Heights.bin"));
            try
            {
                using BinaryReader BR = new BinaryReader(File.OpenRead(PathName));
                if (new string (BR.ReadChars(4)) != "LSH1")
                {
                    throw new InvalidDataException("Height map header");
                }
        
                Width = BR.ReadInt32();
                Height = BR.ReadInt32();
                int Count = BR.ReadInt32();
                if (Width < 2 || Width > 1024 || Height < 2 || Height > 1024 || Count != 6)
                {
                    throw new InvalidDataException("Height map dimensions");
                }
        
                byte[][] ArrayMaps = new byte[Count][];
                Means = new float[Count];
                for (int I = 0; I < Count; I++)
                {
                    ArrayMaps[I] = BR.ReadBytes(Width * Height);
                    if (ArrayMaps[I].Length != Width * Height)
                    {
                        throw new EndOfStreamException();
                    }
        
                    double Sum = 0;
                    foreach (byte Value in ArrayMaps[I])
                    {
                        Sum += Value;
                    }
        
                    Means[I] = (float)(Sum / (Width * Height * 255d));
                }
        
                Heights = ArrayMaps;
            }
            catch (Exception Error)
            {
                ReportMissing(PathName, Error.Message);
            }
        }
    }
}
