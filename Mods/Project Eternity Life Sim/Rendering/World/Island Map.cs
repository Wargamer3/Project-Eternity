using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The saved island picture, with towns, roads, the player, and the person under the cities cursor.
    /// </summary>
    public static class IslandMap
    {
        const int Fallback = 256;

        static Texture2D Picture;
        static Texture2D RoadOverlay;
        static Vector2[][] ArrayMappedRoutes;
        static string Loaded;
        static float OriginX;
        static float OriginZ;
        static float SpanX;
        static float SpanZ;

        public static bool Bounds(WorldSlot Slot, out float OriginX, out float OriginZ, out float SpanX, out float SpanZ)
        {
            OriginX = 0f;
            OriginZ = 0f;
            SpanX = 0f;
            SpanZ = 0f;
            if (Slot == null || Slot.ChunkSize < 1f)
            {
                return false;
            }

            int Wide = Slot.ChunkMaxX - Slot.ChunkMinX + 1;
            int Deep = Slot.ChunkMaxZ - Slot.ChunkMinZ + 1;
            if (Wide < 1 || Deep < 1)
            {
                return false;
            }

            OriginX = Slot.ChunkMinX * Slot.ChunkSize;
            OriginZ = Slot.ChunkMinZ * Slot.ChunkSize;
            SpanX = Wide * Slot.ChunkSize;
            SpanZ = Deep * Slot.ChunkSize;
            return true;
        }

        public static Rectangle Sheet(Viewport View, int MenuRight)
        {
            int Gap = MenuRight + 16;
            int Room = View.Width - Gap - 16;
            int Size;
            if (Room < View.Height - 48)
            {
                Size = Room;
            }
            else
            {
                Size = View.Height - 48;
            }
            int Left = Gap;
            if (Size < 140)
            {
                if (View.Height - 48 < View.Width - 32)
                {
                    Size = View.Height - 48;
                }
                else
                {
                    Size = View.Width - 32;
                }
                Left = View.Width - Size - 16;
            }

            if (Size < 8)
            {
                Size = 8;
            }

            return new Rectangle(Left, 24, Size, Size);
        }

        public static Vector2 Place(float WorldX, float WorldZ, float OriginX, float OriginZ, float SpanX, float SpanZ, Rectangle Map)
        {
            float Across;
            if (SpanX > 1f)
            {
                Across = (WorldX - OriginX) / SpanX;
            }
            else
            {
                Across = 0f;
            }
            float Down;
            if (SpanZ > 1f)
            {
                Down = (WorldZ - OriginZ) / SpanZ;
            }
            else
            {
                Down = 0f;
            }
            return new Vector2(Map.X + Across * Map.Width, Map.Y + Down * Map.Height);
        }

        public static void Draw(CustomSpriteBatch g, Rectangle Map, PlayerCharacter Who, float MarkX, float MarkZ, bool Marked, string MarkName, string MarkNote)
        {
            if (g == null || Map.Width < 8 || Map.Height < 8)
            {
                return;
            }

            Ensure(g.GraphicsDevice, WorldStream.Slot);
            Texture2D Pixel = GameScreen.sprPixel;
            if (Picture != null)
            {
                g.End();
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise);
                g.Draw(Picture, Map, Color.White);
                g.End();
                g.Begin();
            }
            else if (Pixel != null)
            {
                g.Draw(Pixel, Map, new Color(20, 24, 18));
            }

            if (Pixel == null || SpanX < 1f || SpanZ < 1f)
            {
                return;
            }

            DrawRoadOverlay(g, Map);
            Frame(g, Pixel, Map);
            float RiderX;
            float RiderZ;
            bool Riding = Here(Who, out RiderX, out RiderZ);
            Vector2 Cursor;
            if (Marked)
            {
                Cursor = Place(MarkX, MarkZ, OriginX, OriginZ, SpanX, SpanZ, Map);
            }
            else
            {
                Cursor = Vector2.Zero;
            }
            if (RideGuide.Active && Riding)
            {
                Vector2[] ArrayGuide = RideGuide.Remaining(RiderX, RiderZ);
                for (int G = 1; G < ArrayGuide.Length; G++)
                {
                    Vector2 From = Place(ArrayGuide[G - 1].X, ArrayGuide[G - 1].Y, OriginX, OriginZ, SpanX, SpanZ, Map);
                    Vector2 To = Place(ArrayGuide[G].X, ArrayGuide[G].Y, OriginX, OriginZ, SpanX, SpanZ, Map);
                    if (Clip(ref From, ref To, Map))
                    {
                        g.DrawLine(Pixel, From, To, new Color(255, 214, 90), 3);
                    }
                }

                if (ArrayGuide.Length > 0 && !string.IsNullOrEmpty(RideGuide.Name))
                {
                    Vector2 Goal = Place(ArrayGuide[ArrayGuide.Length - 1].X, ArrayGuide[ArrayGuide.Length - 1].Y, OriginX, OriginZ, SpanX, SpanZ, Map);
                    bool Same = Marked && Math.Abs(Goal.X - Cursor.X) < 16f && Math.Abs(Goal.Y - Cursor.Y) < 16f && RideGuide.Name == MarkName;
                    if (!Same)
                    {
                        NameAt(g, Goal, Map, RideGuide.Name);
                    }
                }
            }

            TownBook Book = TownLife.Book;
            if (Book != null)
            {
                for (int T = 0; T < Book.Towns.Count; T++)
                {
                    Dot(g, Pixel, Place(Book.Towns[T].X, Book.Towns[T].Z, OriginX, OriginZ, SpanX, SpanZ, Map), Map, 2, new Color(240, 210, 120));
                }
            }

            if (Riding)
            {
                Dot(g, Pixel, Place(RiderX, RiderZ, OriginX, OriginZ, SpanX, SpanZ, Map), Map, 3, Color.White);
            }

            if (!Marked)
            {
                return;
            }

            Vector2 At = Cursor;
            if (At.X < Map.Left || At.X > Map.Right || At.Y < Map.Top || At.Y > Map.Bottom)
            {
                return;
            }

            Cross(g, Pixel, At, 8, Color.White);
            Cross(g, Pixel, At, 6, new Color(255, 196, 64));
            string MarkText = MarkName;
            if (MarkNote.Length > 0)
            {
                MarkText += "\n" + MarkNote;
            }
            NameAt(g, At, Map, MarkText);
        }

        static void NameAt(CustomSpriteBatch g, Vector2 At, Rectangle Map, string Called)
        {
            if (string.IsNullOrEmpty(Called) || TextHelper.fntShadowFont == null)
            {
                return;
            }

            Vector2 Text = new Vector2(At.X + 12f, At.Y - 8f);
            float Width = TextHelper.fntShadowFont.MeasureString(Called).X;
            if (Text.X + Width > Map.Right - 4)
            {
                Text.X = At.X - 12f - Width;
            }

            TextHelper.DrawText(g, Called, Text, Color.White);
        }

        static void DrawRoadOverlay(CustomSpriteBatch g, Rectangle Map)
        {
            Vector2[][] ArrayRoutes = RoadRibbon.Routes;
            if (ArrayRoutes.Length == 0)
            {
                return;
            }
            if (ArrayMappedRoutes != ArrayRoutes || RoadOverlay == null || RoadOverlay.IsDisposed || RoadOverlay.GraphicsDevice != g.GraphicsDevice
                || RoadOverlay.Width != Map.Width || RoadOverlay.Height != Map.Height)
            {
                if (RoadOverlay != null)
                {
                    RoadOverlay.Dispose();
                }
                Rectangle Sheet = new Rectangle(0, 0, Map.Width, Map.Height);
                Vector2[][] ArrayLines = new Vector2[ArrayRoutes.Length][];
                for (int R = 0; R < ArrayRoutes.Length; R++)
                {
                    Vector2[] ArrayLine = ArrayRoutes[R];
                    ArrayLines[R] = new Vector2[ArrayLine.Length];
                    for (int P = 0; P < ArrayLine.Length; P++)
                    {
                        ArrayLines[R][P] = Place(ArrayLine[P].X, ArrayLine[P].Y, OriginX, OriginZ, SpanX, SpanZ, Sheet);
                    }
                }
                RoadSurfaceMesh Roads = RoadSurfaceMesh.FromRoutes(ArrayLines, 1f);
                RoadOverlay = new Texture2D(g.GraphicsDevice, Map.Width, Map.Height);
                RoadOverlay.SetData(Roads.Pixels(Map.Width, Map.Height, new Color(92, 72, 42)));
                ArrayMappedRoutes = ArrayRoutes;
            }
            g.Draw(RoadOverlay, Map, Color.White);
        }

        static void Ensure(GraphicsDevice Device, WorldSlot Slot)
        {
            float X;
            float Z;
            float Wide;
            float Deep;
            if (!Bounds(Slot, out X, out Z, out Wide, out Deep))
            {
                return;
            }

            OriginX = X;
            OriginZ = Z;
            SpanX = Wide;
            SpanZ = Deep;
            if (Device == null || string.IsNullOrEmpty(Slot.Folder) || (Loaded == Slot.Folder && Picture != null && !Picture.IsDisposed))
            {
                return;
            }

            if (Picture != null && !Picture.IsDisposed)
            {
                Picture.Dispose();
            }

            Picture = null;
            Loaded = null;
            Picture = FromFile(Device, Slot.GetReadPath(Slot.MinimapPath));
            if (Picture == null)
            {
                Picture = FromHorizon(Device, X, Z, Wide, Deep);
            }

            if (Picture != null || File.Exists(Slot.GetReadPath(Slot.MinimapPath)))
            {
                Loaded = Slot.Folder;
            }
        }

        static Texture2D FromFile(GraphicsDevice Device, string PathName)
        {
            if (string.IsNullOrEmpty(PathName) || !File.Exists(PathName))
            {
                return null;
            }

            try
            {
                using (FileStream Stream = File.OpenRead(PathName))
                {
                    return Texture2D.FromStream(Device, Stream);
                }
            }
            catch (IOException)
            {
                return null;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        static Texture2D FromHorizon(GraphicsDevice Device, float X, float Z, float Wide, float Deep)
        {
            if (!HorizonSheet.Ready)
            {
                return null;
            }

            Color[] ArrayPixels = new Color[Fallback * Fallback];
            for (int R = 0; R < Fallback; R++)
            {
                float WorldZ = Z + (R + 0.5f) / Fallback * Deep;
                for (int C = 0; C < Fallback; C++)
                {
                    float WorldX = X + (C + 0.5f) / Fallback * Wide;
                    ArrayPixels[R * Fallback + C] = HorizonSheet.Tint(WorldX, WorldZ);
                }
            }

            Texture2D Tex = new Texture2D(Device, Fallback, Fallback, false, SurfaceFormat.Color);
            Tex.SetData(ArrayPixels);
            return Tex;
        }

        static bool Here(PlayerCharacter Who, out float X, out float Z)
        {
            X = 0f;
            Z = 0f;
            MapInfo Chunk;
            if (Who == null || Who.SharedMapContex == null)
            {
                Chunk = null;
            }
            else
            {
                Chunk = Who.SharedMapContex.CurrentMapInfo;
            }
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                return false;
            }

            X = (float)(Chunk.MapMapContainer.OffsetX + Who.Position.X);
            Z = (float)(Chunk.MapMapContainer.OffsetY + Who.Position.Y);
            return true;
        }

        static void Frame(CustomSpriteBatch g, Texture2D Pixel, Rectangle Map)
        {
            Color Edge = new Color(232, 220, 190);
            g.Draw(Pixel, new Rectangle(Map.X, Map.Y, Map.Width, 1), Edge);
            g.Draw(Pixel, new Rectangle(Map.X, Map.Bottom - 1, Map.Width, 1), Edge);
            g.Draw(Pixel, new Rectangle(Map.X, Map.Y, 1, Map.Height), Edge);
            g.Draw(Pixel, new Rectangle(Map.Right - 1, Map.Y, 1, Map.Height), Edge);
        }

        static void Dot(CustomSpriteBatch g, Texture2D Pixel, Vector2 At, Rectangle Map, int Radius, Color Tint)
        {
            if (At.X < Map.Left || At.X > Map.Right || At.Y < Map.Top || At.Y > Map.Bottom)
            {
                return;
            }

            g.Draw(Pixel, new Rectangle((int)At.X - Radius, (int)At.Y - Radius, Radius * 2 + 1, Radius * 2 + 1), Tint);
        }

        static void Cross(CustomSpriteBatch g, Texture2D Pixel, Vector2 At, int Arm, Color Tint)
        {
            int X = (int)At.X;
            int Y = (int)At.Y;
            g.Draw(Pixel, new Rectangle(X - Arm, Y - 1, Arm * 2 + 1, 3), Tint);
            g.Draw(Pixel, new Rectangle(X - 1, Y - Arm, 3, Arm * 2 + 1), Tint);
        }

        static bool Clip(ref Vector2 A, ref Vector2 B, Rectangle Box)
        {
            float X0 = A.X;
            float Y0 = A.Y;
            float X1 = B.X;
            float Y1 = B.Y;
            int CodeA = Code(X0, Y0, Box);
            int CodeB = Code(X1, Y1, Box);
            while (true)
            {
                if ((CodeA | CodeB) == 0)
                {
                    A = new Vector2(X0, Y0);
                    B = new Vector2(X1, Y1);
                    return true;
                }

                if ((CodeA & CodeB) != 0)
                {
                    return false;
                }

                int Out;
                if (CodeA != 0)
                {
                    Out = CodeA;
                }
                else
                {
                    Out = CodeB;
                }
                float X;
                float Y;
                if ((Out & 8) != 0)
                {
                    if (Math.Abs(Y1 - Y0) < 0.001f)
                    {
                        return false;
                    }

                    Y = Box.Bottom;
                    X = X0 + (X1 - X0) * (Y - Y0) / (Y1 - Y0);
                }
                else if ((Out & 4) != 0)
                {
                    if (Math.Abs(Y1 - Y0) < 0.001f)
                    {
                        return false;
                    }

                    Y = Box.Top;
                    X = X0 + (X1 - X0) * (Y - Y0) / (Y1 - Y0);
                }
                else if ((Out & 2) != 0)
                {
                    if (Math.Abs(X1 - X0) < 0.001f)
                    {
                        return false;
                    }

                    X = Box.Right;
                    Y = Y0 + (Y1 - Y0) * (X - X0) / (X1 - X0);
                }
                else
                {
                    if (Math.Abs(X1 - X0) < 0.001f)
                    {
                        return false;
                    }

                    X = Box.Left;
                    Y = Y0 + (Y1 - Y0) * (X - X0) / (X1 - X0);
                }

                if (Out == CodeA)
                {
                    X0 = X;
                    Y0 = Y;
                    CodeA = Code(X0, Y0, Box);
                }
                else
                {
                    X1 = X;
                    Y1 = Y;
                    CodeB = Code(X1, Y1, Box);
                }
            }
        }

        static int Code(float X, float Y, Rectangle Box)
        {
            int Bits = 0;
            if (X < Box.Left)
            {
                Bits |= 1;
            }
            else if (X > Box.Right)
            {
                Bits |= 2;
            }

            if (Y < Box.Top)
            {
                Bits |= 4;
            }
            else if (Y > Box.Bottom)
            {
                Bits |= 8;
            }

            return Bits;
        }
    }
}
