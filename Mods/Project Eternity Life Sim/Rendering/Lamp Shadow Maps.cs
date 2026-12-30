using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How far each lamp of the houses around the camera sees in every direction, so a surface knows whether the lamp reaches it. The walls and the
    // furniture of a house rarely move, so the maps of its lamps are drawn once, a few per frame, when the house comes near.
    // A lamp's six views are drawn as the faces of a cube, then unfolded into one square: the upper half of the directions fills its middle, the lower
    // half its four corners. LifeSimModel.fx reads the square back.
    // The lamps of the houses go to the shader as a table with two rows: where each lamp stands with its reach, then its light with the place of its map.
    public sealed class LampShadowMaps : IDisposable
    {
        // The five below are the same in LifeSimModel.fx and Lamp Shadow.fx.
        private const int TileSize = 512;
        private const int TileColumns = 16;
        private const int BlockSize = 4;
        private const int SummaryColumns = 64;
        private const int FaceSize = 512;
        private const int TileRows = 12;
        private const int MaxLamps = TileColumns * TileRows;
        // How many lamps one house has in the shader's numbers: a volume holds the first of its lamps times this, plus their count.
        private const int LampsPerHouse = 32;
        private const float LampNear = 1f;
        private const float LampFar = 16f * PracticeMath.UnitsPerMeter;
        // A frame draws no further map once it spent this long on them.
        private const double MapMilliseconds = 3d;

        private readonly GraphicsDevice Device;
        private readonly Effect Unfold;
        private readonly RenderTarget2D Faces;
        private readonly RenderTarget2D Maps;
        // The square of the lamp being drawn, before it takes its place among the maps.
        private readonly RenderTarget2D Square;
        private readonly Texture2D Table;
        private readonly Vector4[] ArrayTable;
        private readonly Vector4[] ArrayShownTable;
        private readonly Matrix[] ArrayFaceView;
        private readonly VertexPosition[] ArrayCorner;
        private readonly bool[] ArrayTileTaken;
        private readonly Dictionary<Structure, HouseLamps> DicLampsByHouse;
        private readonly List<Structure> ListReleased;
        // The houses with lamps whose walls are not all loaded: a map without them would let the light through.
        private readonly HashSet<Structure> SetWaitingHouse;
        private readonly Stopwatch MapTime;
        private int TableCount;

        public LampShadowMaps(GraphicsDevice Device)
        {
            this.Device = Device;
            Unfold = new Effect(Device, File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "LampShadow.mgfx")));
            Faces = new RenderTarget2D(Device, FaceSize * 3, FaceSize * 2, false, SurfaceFormat.Single, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
            // Under the maps come the nearest of each of their blocks, then the farthest.
            int SummaryHeight = MaxLamps / SummaryColumns * (TileSize / BlockSize) * 2;
            Maps = new RenderTarget2D(Device, TileSize * TileColumns, TileSize * TileRows + SummaryHeight, false, SurfaceFormat.HalfSingle, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            Square = new RenderTarget2D(Device, TileSize, TileSize, false, SurfaceFormat.HalfSingle, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            Table = new Texture2D(Device, MaxLamps, 2, false, SurfaceFormat.Vector4);
            ArrayTable = new Vector4[MaxLamps * 2];
            ArrayShownTable = new Vector4[MaxLamps * 2];
            ArrayCorner = new VertexPosition[] { new VertexPosition(new Vector3(-1f, 1f, 0f)), new VertexPosition(new Vector3(3f, 1f, 0f)), new VertexPosition(new Vector3(-1f, -3f, 0f)) };
            ArrayTileTaken = new bool[MaxLamps];
            DicLampsByHouse = new Dictionary<Structure, HouseLamps>();
            ListReleased = new List<Structure>();
            SetWaitingHouse = new HashSet<Structure>();
            MapTime = new Stopwatch();
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver2, 1f, LampNear, LampFar);
            Vector3[] ArrayAxis = new Vector3[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ };
            Vector3[] ArrayUp = new Vector3[] { Vector3.UnitY, Vector3.UnitY, Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitY, Vector3.UnitY };
            ArrayFaceView = new Matrix[ArrayAxis.Length];
            for (int F = 0; F < ArrayFaceView.Length; F++)
            {
                ArrayFaceView[F] = Matrix.CreateLookAt(Vector3.Zero, ArrayAxis[F], ArrayUp[F]) * Projection;
            }

            Unfold.Parameters["FaceViews"].SetValue(ArrayFaceView);
            // Turns the depth a face holds back into a distance along the face: LampDepth.Y / (depth + LampDepth.X).
            Unfold.Parameters["LampDepth"].SetValue(new Vector2(Projection.M33, Projection.M43));
        }

        // The rooms of a dungeon are open on each other, so they keep the light of their lamps in their volume.
        public static bool HasOwnLamps(Structure House)
        {
            return WorldStream.DungeonPlaces.GetOtherRooms(House).Count == 0;
        }

        // Takes in the houses that came near with their light, forgets the ones that left, and draws the next maps.
        public void Gather(List<Structure> ListHouse, Dictionary<Structure, StructureLightBake> DicBakeByStructure, CharacterShadow Shadows)
        {
            TableCount = 0;
            ListReleased.Clear();
            foreach (KeyValuePair<Structure, HouseLamps> HeldLamps in DicLampsByHouse)
            {
                StructureLightBake Bake;
                if (!ListHouse.Contains(HeldLamps.Key) || !DicBakeByStructure.TryGetValue(HeldLamps.Key, out Bake) || Bake.ListBakedLamp.Count == 0)
                {
                    ListReleased.Add(HeldLamps.Key);
                    continue;
                }

                RenewLamps(HeldLamps.Key, HeldLamps.Value, Bake);
            }

            foreach (Structure ReleasedHouse in ListReleased)
            {
                HouseLamps ReleasedLamps = DicLampsByHouse[ReleasedHouse];
                ReleaseTiles(ReleasedLamps);
                if (ReleasedLamps.Next != null)
                {
                    ReleaseTiles(ReleasedLamps.Next);
                }

                DicLampsByHouse.Remove(ReleasedHouse);
            }

            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            SetWaitingHouse.Clear();
            foreach (Structure House in ListHouse)
            {
                StructureLightBake Bake;
                if (DicLampsByHouse.ContainsKey(House) || !DicBakeByStructure.TryGetValue(House, out Bake) || Bake.ListBakedLamp.Count == 0 || !HasOwnLamps(House))
                {
                    continue;
                }

                if (!PlacedBoxDraw.HasExteriorModels(Resources, House))
                {
                    SetWaitingHouse.Add(House);
                    continue;
                }

                HouseLamps Lamps = CreateLamps(House, Bake);
                if (Lamps != null)
                {
                    DicLampsByHouse.Add(House, Lamps);
                }
            }

            DrawNextMaps(ListHouse, Shadows);
        }

        // A house that changed, whose door moved or whose furniture came keeps its maps until the new ones are drawn.
        private void RenewLamps(Structure House, HouseLamps Lamps, StructureLightBake Bake)
        {
            if (Lamps.Next != null && Lamps.Next.Bake != Bake)
            {
                ReleaseTiles(Lamps.Next);
                Lamps.Next = null;
            }

            bool HasMovedDoor = Lamps.HasMovedDoor();
            if (Lamps.Next != null || !Lamps.IsReady())
            {
                return;
            }

            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            bool HasNewFurniture = !Lamps.HasFurniture && PlacedBoxDraw.GetPendingFurnishing(Resources, House) == null;
            if ((Lamps.Bake != Bake || HasMovedDoor || HasNewFurniture) && PlacedBoxDraw.HasExteriorModels(Resources, House))
            {
                Lamps.Next = CreateLamps(House, Bake);
            }
        }

        // Null when there are not enough places left. The nearest houses ask first, so the ones without a place are the farthest.
        private HouseLamps CreateLamps(Structure House, StructureLightBake Bake)
        {
            bool HasFurniture = PlacedBoxDraw.GetPendingFurnishing(LifeSimRenderResources.Get(Device), House) == null;
            HouseLamps Lamps = new HouseLamps(House, Bake, new StructureTraceScene(Device), HasFurniture);
            for (int T = 0; T < ArrayTileTaken.Length && Lamps.ListTile.Count < Bake.ListBakedLamp.Count; T++)
            {
                if (!ArrayTileTaken[T])
                {
                    Lamps.ListTile.Add(T);
                }
            }

            if (Lamps.ListTile.Count < Bake.ListBakedLamp.Count)
            {
                return null;
            }

            foreach (int TakenTile in Lamps.ListTile)
            {
                ArrayTileTaken[TakenTile] = true;
            }

            Lamps.Scene.AddStructure(House, Vector3.Zero, HasFurniture);
            return Lamps;
        }

        private void ReleaseTiles(HouseLamps Lamps)
        {
            foreach (int ReleasedTile in Lamps.ListTile)
            {
                ArrayTileTaken[ReleasedTile] = false;
            }
        }

        private void DrawNextMaps(List<Structure> ListHouse, CharacterShadow Shadows)
        {
            Structure NextHouse = null;
            HouseLamps NextLamps = null;
            foreach (Structure House in ListHouse)
            {
                HouseLamps Lamps;
                if (NextLamps != null || !DicLampsByHouse.TryGetValue(House, out Lamps))
                {
                    continue;
                }

                if (Lamps.Next != null)
                {
                    Lamps = Lamps.Next;
                }

                if (!Lamps.IsReady())
                {
                    NextHouse = House;
                    NextLamps = Lamps;
                }
            }

            if (NextLamps == null)
            {
                return;
            }

            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            Viewport PreviousViewport = Device.Viewport;
            Effect Depth = Shadows.GetDepthEffect(Device);
            MapTime.Restart();
            while (!NextLamps.IsReady() && (MapTime.Elapsed.TotalMilliseconds < MapMilliseconds || NextLamps.DrawnCount == 0))
            {
                DrawMap(NextLamps, NextLamps.Bake.ListBakedLamp[NextLamps.DrawnCount], NextLamps.ListTile[NextLamps.DrawnCount], Depth);
                NextLamps.DrawnCount++;
            }

            if (NextLamps.IsReady())
            {
                NextLamps.Scene = null;
                HouseLamps OldLamps = DicLampsByHouse[NextHouse];
                if (OldLamps != NextLamps)
                {
                    ReleaseTiles(OldLamps);
                    DicLampsByHouse[NextHouse] = NextLamps;
                }
            }

            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = PreviousViewport;
        }

        // A lamp lights no further than its map sees.
        private static float GetReach(BakedLamp Lamp)
        {
            return Math.Min(Lamp.Bulb.W, LampFar);
        }

        private void DrawMap(HouseLamps Lamps, BakedLamp Lamp, int Tile, Effect Depth)
        {
            Matrix FromLamp = Matrix.CreateTranslation(-Lamp.Bulb.X, -Lamp.Bulb.Y, -Lamp.Bulb.Z);
            Device.SetRenderTarget(Faces);
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.White, 1f, 0);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            for (int F = 0; F < ArrayFaceView.Length; F++)
            {
                Device.Viewport = new Viewport((F % 3) * FaceSize, (F / 3) * FaceSize, FaceSize, FaceSize);
                Lamps.Scene.DrawGeometry(Device, Depth, FromLamp * ArrayFaceView[F], false);
            }

            Unfold.Parameters["FaceMaps"].SetValue(Faces);
            Unfold.Parameters["LampReach"].SetValue(GetReach(Lamp));
            Fill(Square, "Unfold", 0, 0, TileSize);
            Unfold.Parameters["Square"].SetValue(Square);
            Fill(Maps, "Keep", (Tile % TileColumns) * TileSize, (Tile / TileColumns) * TileSize, TileSize);
            int Blocks = TileSize / BlockSize;
            int SummaryLeft = (Tile % SummaryColumns) * Blocks;
            int SummaryTop = TileSize * TileRows + (Tile / SummaryColumns) * Blocks;
            Fill(Maps, "Nearest", SummaryLeft, SummaryTop, Blocks);
            Fill(Maps, "Farthest", SummaryLeft, SummaryTop + MaxLamps / SummaryColumns * Blocks, Blocks);
        }

        private void Fill(RenderTarget2D Target, string Technique, int Left, int Top, int Size)
        {
            Device.SetRenderTarget(Target);
            Device.Viewport = new Viewport(Left, Top, Size, Size);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            Unfold.Parameters["TileCorner"].SetValue(new Vector2(Left, Top));
            Unfold.CurrentTechnique = Unfold.Techniques[Technique];
            Unfold.CurrentTechnique.Passes[0].Apply();
            Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayCorner, 0, 1);
        }

        // The house has lamps whose maps are not all drawn yet.
        public bool IsDrawing(Structure House)
        {
            HouseLamps Lamps;
            return SetWaitingHouse.Contains(House) || (DicLampsByHouse.TryGetValue(House, out Lamps) && !Lamps.IsReady());
        }

        // The maps of the lamp's house are drawn, and hold the lamp as it is now. Until then, or without a place left for them, it lights in real time.
        public bool LightsLamp(FurnitureItem Lamp)
        {
            HouseLamps Lamps;
            return DicLampsByHouse.TryGetValue(Lamp.Structure, out Lamps) && Lamps.IsReady() && Lamps.Bake.HoldsCurrentLamp(Lamp);
        }

        // Adds the lamps of the house to the table of this frame, with the house at Corner in the picture. Returns where the shader finds them, or 0 for a
        // house without lamps.
        public float PlaceLamps(Structure House, Vector3 Corner)
        {
            HouseLamps Lamps;
            if (!DicLampsByHouse.TryGetValue(House, out Lamps) || !Lamps.IsReady())
            {
                return 0f;
            }

            int First = TableCount;
            for (int L = 0; L < Lamps.ListTile.Count; L++)
            {
                BakedLamp Lamp = Lamps.Bake.ListBakedLamp[L];
                // Moved or changed since: it lights in real time.
                if (!Lamp.IsCurrent())
                {
                    continue;
                }

                ArrayTable[TableCount] = new Vector4(Lamp.Bulb.X + Corner.X, Lamp.Bulb.Y + Corner.Y, Lamp.Bulb.Z + Corner.Z, GetReach(Lamp));
                ArrayTable[TableCount + MaxLamps] = new Vector4(Lamp.LightColor, Lamps.ListTile[L]);
                TableCount++;
            }

            return First * LampsPerHouse + TableCount - First;
        }

        // Once every house of the frame placed its lamps.
        public void SendTable()
        {
            bool HasChanged = false;
            for (int L = 0; L < TableCount && !HasChanged; L++)
            {
                HasChanged = ArrayTable[L] != ArrayShownTable[L] || ArrayTable[L + MaxLamps] != ArrayShownTable[L + MaxLamps];
            }

            if (!HasChanged)
            {
                return;
            }

            Array.Copy(ArrayTable, ArrayShownTable, ArrayTable.Length);
            Table.SetData(ArrayTable);
        }

        public void Apply(Effect Shade)
        {
            Shade.Parameters["HouseLamps"].SetValue(Table);
            Shade.Parameters["LampShadows"].SetValue(Maps);
        }

        public void Dispose()
        {
            Unfold.Dispose();
            Faces.Dispose();
            Maps.Dispose();
            Square.Dispose();
            Table.Dispose();
        }
    }
}
