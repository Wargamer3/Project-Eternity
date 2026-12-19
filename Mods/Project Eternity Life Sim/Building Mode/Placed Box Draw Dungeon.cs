using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Units;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static partial class PlacedBoxDraw
    {
        // What a dungeon kit model is. Shell pieces are lit on both faces; candles also glow.
        enum DungeonPieces { Floor, Stair, Wall, Ceiling, Doorway, Candle, Chest, Urn, }

        const string DungeonModelRoot = "Content/Life Sim/Assets/Models/Dungeon HD/";
        const float GothicStairWidth = 0.486f;
        const float GothicStairRun = 0.631f;
        const float GothicCornerX = 0.45f;
        const float GothicCornerZ = 0.453f;

        static readonly List<DungeonCell> VisibleCells;
        static readonly List<DungeonCell> LightCells;
        static readonly List<DungeonSconce> ListCellSconce;

        static readonly string[] GothicFloorFile;

        static readonly Vector3[] GothicFloorScale;

        static readonly Vector3[] GothicFloorShift;
        public static int VisibleDungeonCells => VisibleCells.Count;

        static PlacedBoxDraw()
        {
            VisibleCells = new List<DungeonCell>();
            LightCells = new List<DungeonCell>();
            ListCellSconce = new List<DungeonSconce>();
            GothicFloorFile = new string[]
            {
                "Dungeon Floor 1.glb",
                "Dungon Floor 2.glb",
                "Dungeon Floor 3.glb",
            };
            GothicFloorScale = new Vector3[]
            {
                new Vector3(DungeonView.Cell, DungeonView.Cell, DungeonView.Cell / 0.999f),
                new Vector3(DungeonView.Cell / 0.986f, DungeonView.Cell, DungeonView.Cell),
                new Vector3(DungeonView.Cell, DungeonView.Cell, DungeonView.Cell / 0.984f),
            };
            GothicFloorShift = new Vector3[]
            {
                new Vector3(0f, -0.141f, 0f),
                new Vector3(0f, -0.162f, 0f),
                new Vector3(0f, -0.199f, 0f),
            };
        }


        public static void GatherDungeonCells(DungeonFloor Floor, Matrix View, Matrix Projection, Vector3 Focus)
        {
            VisibleCells.Clear();
            LightCells.Clear();
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            foreach (DungeonCell Cell in Floor.Cells)
            {
                if (Cell == null || !Cell.Walkable())
                {
                    continue;
                }

                if (Sight.Intersects(CellBounds(Cell)))
                {
                    VisibleCells.Add(Cell);
                }

                Vector3 At = DungeonView.Spot(Cell.X, Cell.Y, Cell.Height);
                if (Vector2.DistanceSquared(new Vector2(At.X, At.Z), new Vector2(Focus.X, Focus.Z)) <= DungeonSconces.Reach * DungeonSconces.Reach * 9)
                {
                    LightCells.Add(Cell);
                }
            }
        }

        static BoundingBox CellBounds(DungeonCell Cell)
        {
            Vector3 Feet = DungeonView.Spot(Cell.X, Cell.Y, Cell.Height);
            float Half = DungeonView.Cell * 0.5f + 16;
            return new BoundingBox(Feet + new Vector3(-Half, -16, -Half), Feet + new Vector3(Half, DungeonView.WallHeight + 40, Half));
        }

        static Vector3 GothicStair(float Height)
        {
            return new Vector3(DungeonView.Cell / GothicStairWidth, Height, DungeonView.Cell / GothicStairRun);
        }

        static Vector3 GothicHalfStair(float Height)
        {
            return new Vector3(DungeonView.Cell, Height / 0.313f, DungeonView.Cell / 0.77f);
        }

        public static void Dungeon(GraphicsDevice GraphicsDevice, DungeonFloor Floor, Matrix View, Matrix Projection, Vector3 Eye, Vector3 Focus, DungeonRun Run, int FloorIndex)
        {
            Ensure(GraphicsDevice);
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(GraphicsDevice);
            Resources.DungeonLight.Show(GraphicsDevice, Floor);
            DungeonGlow.Indoor = true;
            Soak = 0;
            PieceHiddenSky = 0f;
            GatherDungeonCells(Floor, View, Projection, Focus);
            DungeonGlow.Dark = PictureOptions.Lamps;
            if (DungeonGlow.Dark)
            {
                Visit(Floor, new DungeonDrawPass(DungeonDrawPass.Kinds.Lights, null, View, Projection), Eye, Focus, Run, FloorIndex);
            }

            Vector3 Flame;
            float Reach;
            if (DungeonGlow.Dark && DungeonGlow.Nearest(Focus, out Flame, out Reach))
            {
                Resources.Shadows.CastSpot(GraphicsDevice, View, Flame, Focus, Reach, (Effect Depth, Matrix LightView, Matrix LightProjection) =>
                {
                    Visit(Floor, new DungeonDrawPass(DungeonDrawPass.Kinds.Shadow, Depth, LightView, LightProjection), Eye, Focus, Run, FloorIndex);
                });
            }
            else
            {
                Resources.Shadows.Cast = false;
            }

            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            Visit(Floor, new DungeonDrawPass(DungeonDrawPass.Kinds.Color, null, View, Projection), Eye, Focus, Run, FloorIndex);
        }

        public static void DungeonDepth(GraphicsDevice GraphicsDevice, DungeonFloor Floor, Matrix View, Matrix Projection, Vector3 Eye, Vector3 Focus, DungeonRun Run, int FloorIndex)
        {
            LifeSimRenderResources.Get(GraphicsDevice).Shadows.DrawSceneDepth(GraphicsDevice, Depth =>
            {
                Visit(Floor, new DungeonDrawPass(DungeonDrawPass.Kinds.Depth, Depth, View, Projection), Eye, Focus, Run, FloorIndex);
            });
        }

        static void Visit(DungeonFloor Floor, DungeonDrawPass Pass, Vector3 Eye, Vector3 Focus, DungeonRun Run, int FloorIndex)
        {
            if (Pass.Kind == DungeonDrawPass.Kinds.Lights)
            {
                foreach (DungeonCell LitCell in LightCells)
                {
                    Furnish(Floor, LitCell, Pass, Eye, Focus);
                }

                return;
            }

            // Walls and floors already cast every candle's shadow in the floor's light bake, so the candle map only takes chests and bodies.
            if (Pass.Kind != DungeonDrawPass.Kinds.Shadow)
            {
                foreach (DungeonCell ShownCell in VisibleCells)
                {
                    DrawCell(Floor, ShownCell, Pass, Eye, Focus);
                    Furnish(Floor, ShownCell, Pass, Eye, Focus);
                }
            }

            DrawChests(Floor, Pass);
            if (Run != null)
            {
                DrawBodies(Floor, Pass, Run, FloorIndex);
            }
        }

        // Draws the cells around a flame into a depth map for the light bake. Candles are left out so a sconce does not hide its own flame;
        // urns and chests are too small to matter.
        public static void DungeonCellsDepth(GraphicsDevice GraphicsDevice, DungeonFloor Floor, Effect Depth, Matrix ViewProjection, Vector3 Flame, float Reach)
        {
            Ensure(GraphicsDevice);
            DungeonDrawPass Pass = new DungeonDrawPass(DungeonDrawPass.Kinds.Shadow, Depth, ViewProjection, Matrix.Identity);
            float Around = Reach + DungeonView.Cell;
            foreach (DungeonCell NearbyCell in Floor.Cells)
            {
                if (NearbyCell == null || !NearbyCell.Walkable())
                {
                    continue;
                }

                Vector3 Feet = DungeonView.Spot(NearbyCell.X, NearbyCell.Y, NearbyCell.Height);
                if (Vector2.DistanceSquared(new Vector2(Feet.X, Feet.Z), new Vector2(Flame.X, Flame.Z)) <= Around * Around && Pass.Sight.Intersects(CellBounds(NearbyCell)))
                {
                    DrawCell(Floor, NearbyCell, Pass, Flame, Flame);
                }
            }
        }

        // Draws every cell the view sees, for the quality bake's voxel slices.
        public static void DungeonFloorDepth(GraphicsDevice GraphicsDevice, DungeonFloor Floor, Effect Depth, Matrix ViewProjection, bool FloorsOnly)
        {
            Ensure(GraphicsDevice);
            DungeonDrawPass Pass = new DungeonDrawPass(DungeonDrawPass.Kinds.Shadow, Depth, ViewProjection, Matrix.Identity, FloorsOnly);
            foreach (DungeonCell FloorCell in Floor.Cells)
            {
                if (FloorCell != null && FloorCell.Walkable() && Pass.Sight.Intersects(CellBounds(FloorCell)))
                {
                    DrawCell(Floor, FloorCell, Pass, Vector3.Zero, Vector3.Zero);
                }
            }
        }

        // The model and pose of every piece of the floor that gets a lightmap in a Max bake: the walls, floors, stairs, ceilings, candles,
        // and urns of the walkable cells, in the order the floor's cells come, then the chests. ListFixture marks the candles, which let the
        // rays toward the flames through.
        public static void CopyDungeonLightmapPieces(DungeonFloor Floor, List<string> ListModelPath, List<Matrix> ListWorld, List<bool> ListFixture)
        {
            DungeonDrawPass Pass = new DungeonDrawPass(ListModelPath, ListWorld, ListFixture);
            foreach (DungeonCell FloorCell in Floor.Cells)
            {
                if (FloorCell != null && FloorCell.Walkable())
                {
                    DrawCell(Floor, FloorCell, Pass, Vector3.Zero, Vector3.Zero);
                    Furnish(Floor, FloorCell, Pass, Vector3.Zero, Vector3.Zero);
                }
            }

            DrawChests(Floor, Pass);
        }

        static void DrawCell(DungeonFloor Floor, DungeonCell Cell, DungeonDrawPass Pass, Vector3 Eye, Vector3 Focus)
        {
            Vector3 Feet = DungeonView.Spot(Cell.X, Cell.Y, Cell.Height);
            bool Portal = Cell.Role == DungeonRole.StairUp || Cell.Role == DungeonRole.StairDown;
            int RiseX = 0;
            int RiseY = 0;
            float Rise = 0f;
            float Angle = 0f;
            bool Step = Cell.Role == DungeonRole.Step && DungeonRun.StairAim(Floor, Cell, true, out RiseX, out RiseY, out Rise, out Angle);
            if (Step)
            {
                Kit(DungeonPieces.Stair, "Dungeon Half Stair.glb", GothicHalfStair(Rise), Vector3.Zero, Feet, Angle, 0f, Pass);
            }
            else
            {
                int Pick = DungeonFloorVariant(Floor, Cell);
                Kit(DungeonPieces.Floor, GothicFloorFile[Pick], GothicFloorScale[Pick], GothicFloorShift[Pick], Feet, Cell.Rotation * MathHelper.PiOver2, 0f, Pass);
                if (Portal && DungeonRun.StairAim(Floor, Cell, false, out RiseX, out RiseY, out Rise, out Angle))
                {
                    Kit(DungeonPieces.Stair, "Dungeon Stairs 1.glb", GothicStair(DungeonView.Rise), Vector3.Zero, Feet, Angle, 0f, Pass);
                }
            }

            if (!Step && !Portal)
            {
                Vector3 Lid = Feet + new Vector3(0f, DungeonView.WallHeight, 0f);
                Kit(DungeonPieces.Ceiling, "Dungeon Ceiling.glb", new Vector3(DungeonView.Cell, DungeonView.Cell, 12f), new Vector3(0f, -0.5f, 0f), Lid, 0f, MathHelper.PiOver2, Pass);
            }

            bool North = Floor.IsSolid(Cell.X, Cell.Y - 1);
            bool South = Floor.IsSolid(Cell.X, Cell.Y + 1);
            bool East = Floor.IsSolid(Cell.X + 1, Cell.Y);
            bool West = Floor.IsSolid(Cell.X - 1, Cell.Y);
            int Sides = (System.Convert.ToInt32(North)) + (System.Convert.ToInt32(South)) + (System.Convert.ToInt32(East)) + (System.Convert.ToInt32(West));
            bool Elbow = false;
            if (Sides == 2 && North && West)
            {
                Elbow = Corner(Feet, -1f, -1f, MathHelper.PiOver2, Eye, Focus, Pass);
            }
            else if (Sides == 2 && North && East)
            {
                Elbow = Corner(Feet, 1f, -1f, -MathHelper.Pi, Eye, Focus, Pass);
            }
            else if (Sides == 2 && South && East)
            {
                Elbow = Corner(Feet, 1f, 1f, -MathHelper.PiOver2, Eye, Focus, Pass);
            }
            else if (Sides == 2 && South && West)
            {
                Elbow = Corner(Feet, -1f, 1f, 0f, Eye, Focus, Pass);
            }

            if (!Elbow)
            {
                Lip(Floor, Cell, 0, -1, 0f, Eye, Focus, Pass);
                Lip(Floor, Cell, 0, 1, MathHelper.Pi, Eye, Focus, Pass);
                Lip(Floor, Cell, 1, 0, -MathHelper.PiOver2, Eye, Focus, Pass);
                Lip(Floor, Cell, -1, 0, MathHelper.PiOver2, Eye, Focus, Pass);
            }

            if (Cell.Role == DungeonRole.Door)
            {
                float DoorAngle = 0f;
                if (!East && !West)
                {
                    DoorAngle = MathHelper.PiOver2;
                }

                Kit(DungeonPieces.Doorway, "Dungeon Doorway 1.glb", new Vector3(DungeonView.Cell / 0.941f), Vector3.Zero, Feet, DoorAngle, 0f, Pass);
                Vector3 Above = Feet + new Vector3(0f, DungeonView.WallCourse, 0f);
                if (((Cell.X + Cell.Y) & 1) == 0)
                {
                    Kit(DungeonPieces.Wall, "Dungeon Wall 2.glb", new Vector3(DungeonView.Cell / 0.875f, DungeonView.WallCourse, DungeonView.WallCourse), Vector3.Zero, Above, DoorAngle, 0f, Pass);
                }
                else
                {
                    Kit(DungeonPieces.Wall, "Dungeon Wall 1.glb", new Vector3(DungeonView.WallCourse), Vector3.Zero, Above, DoorAngle, 0f, Pass);
                }
            }
        }

        static void DrawChests(DungeonFloor Floor, DungeonDrawPass Pass)
        {
            foreach (DungeonObject FloorObject in Floor.Objects)
            {
                DungeonCell Cell = Floor.At(FloorObject.X, FloorObject.Y);
                if (Cell == null)
                {
                    continue;
                }

                Vector3 At = DungeonView.Spot(FloorObject.X, FloorObject.Y, Cell.Height);
                if (!Pass.Takes(new BoundingSphere(At + new Vector3(0, 8, 0), 20)))
                {
                    continue;
                }

                // The available chest is a single closed mesh. Empty chests are dimmed;
                // gameplay/open state is stored independently from its presentation.
                float PreviousSoak = Soak;
                if (FloorObject.Opened)
                {
                    Soak = 0.65f;
                }

                Kit(DungeonPieces.Chest, "Dungeon Chest Closed 1.glb", new Vector3(12), Vector3.Zero, At, 0f, 0f, Pass);
                Soak = PreviousSoak;
            }
        }

        static void DrawBodies(DungeonFloor Floor, DungeonDrawPass Pass, DungeonRun Run, int FloorIndex)
        {
            for (int S = 0; S < Floor.Spawns.Count; S++)
            {
                DungeonSpawn Spawn = Floor.Spawns[S];
                if (Spawn.HP <= 0 || Spawn.Body == null)
                {
                    continue;
                }

                string Model = Spawn.Model;
                if (Spawn.Kind == DungeonPersonKind.Monster && string.IsNullOrEmpty(Model))
                {
                    if (S % 2 == 0)
                    {
                        Model = "Jester.glb";
                    }
                    else
                    {
                        Model = "Goth Coco.glb";
                    }
                }

                Vector3 Position = Spawn.Body.Position;
                Vector3 Feet = new Vector3(Position.X, Position.Z, Position.Y);
                if (Pass.Sight.Intersects(new BoundingBox(Feet + new Vector3(-32, -8, -32), Feet + new Vector3(32, 128, 32))))
                {
                    ShowBody(Spawn.Body, Feet, ThirdPersonRig.YawOf(Spawn.Body.RotationMatrix), Pass, Model);
                }
            }

            foreach (string PartyMemberId in Run.FloorOf.Keys)
            {
                int Here;
                if (!Run.FloorOf.TryGetValue(PartyMemberId, out Here) || Here != FloorIndex)
                {
                    continue;
                }

                PartyMember Who = Run.Party.Find(PartyMemberId);
                Run.Settle(PartyMemberId);
                float X;
                float Y;
                if (Who == null || Who.Body == null || !Run.PosX.TryGetValue(PartyMemberId, out X) || !Run.PosY.TryGetValue(PartyMemberId, out Y))
                {
                    continue;
                }

                float Ground;
                if (!Run.Altitude.TryGetValue(PartyMemberId, out Ground))
                {
                    Ground = DungeonRun.GroundAt(Floor, X, Y);
                }

                float Yaw;
                if (!Run.Facing.TryGetValue(PartyMemberId, out Yaw))
                {
                    Yaw = 0f;
                }

                Vector3 PartyFeet = new Vector3(X, Ground, Y);
                if (Pass.Sight.Intersects(new BoundingBox(PartyFeet + new Vector3(-32, -8, -32), PartyFeet + new Vector3(32, 128, 32))))
                {
                    ShowBody(Who.Body, PartyFeet, Yaw, Pass, null);
                }
            }
        }

        public static int DungeonFloorVariant(DungeonFloor Floor, DungeonCell Cell)
        {
            if (Cell.ModuleId >= 0 && Cell.ModuleId < 48)
            {
                return Cell.ModuleId / 16;
            }

            int Authored = System.Array.IndexOf(GothicFloorFile, Cell.Model);
            if (Authored >= 0)
            {
                return Authored;
            }

            return Floor.VisualHash(Cell.X, Cell.Y) % 3;
        }

        static void Furnish(DungeonFloor Floor, DungeonCell Cell, DungeonDrawPass Pass, Vector3 Eye, Vector3 Focus)
        {
            if (Cell.Role == DungeonRole.Door || Cell.Role == DungeonRole.Step || Cell.Role == DungeonRole.StairUp || Cell.Role == DungeonRole.StairDown)
            {
                return;
            }

            ListCellSconce.Clear();
            DungeonSconces.AddCellSconces(Floor, Cell, ListCellSconce);
            foreach (DungeonSconce ActiveSconce in ListCellSconce)
            {
                if (Pass.Kind == DungeonDrawPass.Kinds.Lights)
                {
                    DungeonGlow.Offer(ActiveSconce.Flame, Focus, DungeonSconces.Reach);
                }
                else if (!Pass.CutsAway() || !Hides(ActiveSconce.Mount, Eye, Focus))
                {
                    Kit(DungeonPieces.Candle, "Dungeon Wall Candle 1.glb", new Vector3(14f), Vector3.Zero, ActiveSconce.Mount, ActiveSconce.Angle, 0f, Pass);
                }
            }

            bool North = Floor.IsSolid(Cell.X, Cell.Y - 1);
            bool South = Floor.IsSolid(Cell.X, Cell.Y + 1);
            bool East = Floor.IsSolid(Cell.X + 1, Cell.Y);
            bool West = Floor.IsSolid(Cell.X - 1, Cell.Y);
            bool Corridor = (North && South && !East && !West) || (East && West && !North && !South);
            if (Pass.Kind == DungeonDrawPass.Kinds.Lights || Corridor)
            {
                return;
            }

            int Hash = Floor.VisualHash(Cell.X, Cell.Y);
            int Roll = Hash % 34;
            if (Roll != 0 && Roll != 7)
            {
                return;
            }

            Vector3 Prop = DungeonView.Spot(Cell.X, Cell.Y, Cell.Height) + new Vector3(((Hash >> 4) % 5 - 2) * 3.5f, 0f, ((Hash >> 8) % 5 - 2) * 3.5f);
            if (Pass.CutsAway() && Hides(Prop, Eye, Focus))
            {
                return;
            }

            float Yaw = 0f;
            if ((Hash & 4) != 0)
            {
                Yaw = MathHelper.PiOver2;
            }

            if (Roll == 0 && Floor.GenerationVersion < DungeonGenerator.Version)
            {
                Kit(DungeonPieces.Chest, "Dungeon Chest Closed 1.glb", new Vector3(15f), Vector3.Zero, Prop, Yaw, 0f, Pass);
            }
            else
            {
                Kit(DungeonPieces.Urn, "Dungeon Urn 1 Intact.glb", new Vector3(12f), Vector3.Zero, Prop, Yaw, 0f, Pass);
            }
        }

        static void Lip(DungeonFloor Floor, DungeonCell Cell, int DX, int DY, float Angle, Vector3 Eye, Vector3 Focus, DungeonDrawPass Pass)
        {
            if (!Floor.IsSolid(Cell.X + DX, Cell.Y + DY))
            {
                return;
            }

            Vector3 Feet = DungeonView.Spot(Cell.X, Cell.Y, Cell.Height) + new Vector3(DX * DungeonView.Cell * 0.5f, 0f, DY * DungeonView.Cell * 0.5f);
            if (Pass.CutsAway() && Hides(Feet, Eye, Focus))
            {
                return;
            }

            if (((Cell.X + Cell.Y) & 1) == 0)
            {
                Stack("Dungeon Wall 2.glb", new Vector3(DungeonView.Cell / 0.875f, DungeonView.WallCourse, DungeonView.WallCourse), Vector3.Zero, Feet, Angle, Pass);
            }
            else
            {
                Stack("Dungeon Wall 1.glb", new Vector3(DungeonView.WallCourse), Vector3.Zero, Feet, Angle, Pass);
            }
        }

        static void Stack(string File, Vector3 Scale, Vector3 Shift, Vector3 Feet, float Angle, DungeonDrawPass Pass)
        {
            for (int S = 0; S < DungeonView.WallStoreys; S++)
            {
                Kit(DungeonPieces.Wall, File, Scale, Shift, Feet + new Vector3(0f, S * DungeonView.WallCourse, 0f), Angle, 0f, Pass);
            }
        }

        // Returns true when the corner owns the cell's walls, even when the cutaway leaves it out.
        static bool Corner(Vector3 Feet, float X, float Z, float Angle, Vector3 Eye, Vector3 Focus, DungeonDrawPass Pass)
        {
            Vector3 Joint = Feet + new Vector3(X * DungeonView.Cell * 0.5f, 0f, Z * DungeonView.Cell * 0.5f);
            if (Pass.CutsAway() && Hides(Joint, Eye, Focus))
            {
                return true;
            }

            Stack("Dungon Corner Wall.glb", new Vector3(DungeonView.WallCourse), new Vector3(GothicCornerX, 0f, -GothicCornerZ), Joint, Angle, Pass);
            return true;
        }

        static bool Hides(Vector3 Feet, Vector3 Eye, Vector3 Focus)
        {
            Vector2 ToEye = new Vector2(Eye.X - Focus.X, Eye.Z - Focus.Z);
            Vector2 ToWall = new Vector2(Feet.X - Focus.X, Feet.Z - Focus.Z);
            if (ToEye.LengthSquared() < 1f || Vector2.Dot(ToEye, ToWall) <= 0f)
            {
                return false;
            }

            return ToWall.LengthSquared() < 40f * 40f;
        }

        static void Kit(DungeonPieces Piece, string FileName, Vector3 Scale, Vector3 ModelShift, Vector3 Feet, float Angle, float Pitch, DungeonDrawPass Pass)
        {
            string ModelPath = DungeonModelRoot + FileName;
            if (Pass.Kind == DungeonDrawPass.Kinds.Lightmap)
            {
                Pass.ListLightmapModelPath.Add(ModelPath);
                Pass.ListLightmapWorld.Add(Pose(Scale, ModelShift, Feet, Angle, Pitch));
                Pass.ListLightmapFixture.Add(Piece == DungeonPieces.Candle);
                return;
            }

            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            GltfModel Model;
            if (!Resources.DicPlacedModel.TryGetValue(ModelPath, out Model))
            {
                Model = LoadDungeonPiece(Resources, Piece, ModelPath);
                Resources.DicPlacedModel.Add(ModelPath, Model);
            }

            Matrix World = Pose(Scale, ModelShift, Feet, Angle, Pitch);
            if (Pass.DrawsDepth())
            {
                bool Upright = Piece == DungeonPieces.Wall || Piece == DungeonPieces.Doorway || Piece == DungeonPieces.Candle;
                if ((Pass.FloorsOnly && Upright) || !Model.IsPlacedModelVisible(Pass.Sight, World))
                {
                    return;
                }

                Model.DrawDepth(Pass.DepthEffect, Pass.View, Pass.Projection, World);
                return;
            }

            Resources.DungeonLight.SelectLightmapPiece(ModelPath, World);
            Drawn(Model, World, Pass.View, Pass.Projection, false);
            Resources.DungeonLight.ClearLightmapPiece();
        }

        static GltfModel LoadDungeonPiece(LifeSimRenderResources Resources, DungeonPieces Piece, string ModelPath)
        {
            LifeSimModel Model = new LifeSimModel(Device, Resources.Content, ModelPath, Resources.PlacedModelOptions);
            Model.CharacterDraw = true;
            Model.BothSides = true;
            Model.Light = LifeSimModelLighting.Environment;
            if (Piece == DungeonPieces.Wall || Piece == DungeonPieces.Ceiling || Piece == DungeonPieces.Doorway || Piece == DungeonPieces.Candle)
            {
                Model.LightBothFaces();
            }

            if (Piece == DungeonPieces.Candle)
            {
                Model.Glow(0.55f);
            }

            return Model;
        }

        static void ShowBody(PlayerCharacter Who, Vector3 Feet, float Yaw, DungeonDrawPass Pass, string ModelFile)
        {
            if (Who.Animation.BodyModel == null && Who.Unit3DSprite == null && Who.Unit3DModel == null)
            {
                // The body is read in the background and shown once worn.
                if (!Who.Animation.LoadingBody)
                {
                    if (!string.IsNullOrEmpty(ModelFile))
                    {
                        Who.Model3DPath = ModelFile;
                    }

                    Who.Animation.LoadSelectedBodyModel(Device);
                }

                Who.Animation.AdvanceBodyLoad();
                if (Who.Animation.BodyModel == null)
                {
                    return;
                }
            }

            // The body is drawn at its dungeon spot, then put back where the overworld keeps it.
            Vector3 PreviousPosition = Who.Position;
            Matrix PreviousRotation = Who.RotationMatrix;
            Who.Position = new Vector3(Feet.X, Feet.Z, Feet.Y);
            Who.RotationMatrix = Matrix.CreateFromAxisAngle(Vector3.UnitY, Yaw);
            if (!Pass.DrawsDepth())
            {
                Who.Rendering.Draw3DOnMap(Device, Pass.View, Pass.Projection, Vector3.Zero, true);
            }
            else if (Who.Animation.BodyModel != null && !Who.Life.Away.Busy)
            {
                Who.Animation.BodyModel.DrawDepth(Pass.DepthEffect, Pass.View, Pass.Projection, Who.Rendering.GetBodyWorld(Vector3.Zero));
            }

            Who.Position = PreviousPosition;
            Who.RotationMatrix = PreviousRotation;
        }
    }

    public static class DungeonGlow
    {
        public const int Max = 8;

        public static bool Indoor;
        public static bool Dark;
        public static int Count;
        public static int ShadowCandle = -1;
        public static readonly Vector4[] CandlePos;

        static readonly float[] Near;

        static DungeonGlow()
        {
            CandlePos = new Vector4[Max];
            Near = new float[Max];
        }


        public static void Clear()
        {
            Indoor = false;
            Dark = false;
            Count = 0;
            ShadowCandle = -1;
        }

        // Runs after LampGlow.Apply: the dungeon has no street lamps and no fog.
        public static void Apply(Effect Shade, bool LiveCandles)
        {
            Shade.Parameters["FogEnabled"].SetValue(System.Convert.ToSingle(!Indoor));
            if (Indoor)
            {
                Shade.Parameters["LampCount"].SetValue(0);
            }

            // The flame the shadow map was drawn from darkens behind bodies, whether its light is baked or live. A zero reach turns it off.
            Vector4 ShadowFlame = Vector4.Zero;
            if (Dark && ShadowCandle >= 0)
            {
                ShadowFlame = CandlePos[ShadowCandle];
            }

            Shade.Parameters["ShadowCandlePos"].SetValue(ShadowFlame);
            // Baked lamp light already holds every candle, so the candles go one by one only while the floor has none. The shader keeps the count as a float.
            float CandleCount = 0f;
            if (Dark && LiveCandles)
            {
                CandleCount = Count;
            }

            Shade.Parameters["CandleCount"].SetValue(CandleCount);
            if (CandleCount > 0f)
            {
                Shade.Parameters["CandlePos"].SetValue(CandlePos);
            }
        }

        public static bool Nearest(Vector3 Focus, out Vector3 Flame, out float Reach)
        {
            Flame = Vector3.Zero;
            Reach = 0f;
            ShadowCandle = -1;
            if (Count < 1)
            {
                return false;
            }

            int Best = 0;
            float Score = float.MaxValue;
            for (int C = 0; C < Count; C++)
            {
                Vector3 At = new Vector3(CandlePos[C].X, CandlePos[C].Y, CandlePos[C].Z);
                float Distance = Vector3.DistanceSquared(At, Focus);
                if (Distance < Score)
                {
                    Score = Distance;
                    Best = C;
                }
            }

            ShadowCandle = Best;
            Flame = new Vector3(CandlePos[Best].X, CandlePos[Best].Y, CandlePos[Best].Z);
            Reach = CandlePos[Best].W;
            return Reach > 1f;
        }

        public static void Offer(Vector3 Flame, Vector3 Focus, float Reach)
        {
            float Score = (Flame.X - Focus.X) * (Flame.X - Focus.X) + (Flame.Z - Focus.Z) * (Flame.Z - Focus.Z);
            Vector4 Packed = new Vector4(Flame, Reach);
            if (Count < Max)
            {
                CandlePos[Count] = Packed;
                Near[Count] = Score;
                Count++;
                return;
            }

            int Worst = 0;
            for (int N = 1; N < Count; N++)
            {
                if (Near[N] > Near[Worst])
                {
                    Worst = N;
                }
            }

            if (Score < Near[Worst])
            {
                Near[Worst] = Score;
                CandlePos[Worst] = Packed;
            }
        }
    }
}
