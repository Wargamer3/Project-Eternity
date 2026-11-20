using System;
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
        enum CellPass { Lights, Shadow, Color, Depth, }

        const float GothicStairWidth = 0.486f;
        const float GothicStairRun = 0.631f;
        const float GothicWallSpan = 0.926f;
        const int GothicStoreys = 2;
        const float GothicCornerX = 0.45f;
        const float GothicCornerZ = 0.453f;
        const float CandleReach = DungeonView.Cell * 4f;

        static bool ShadowPass;
        static Effect ShadowEffect;
        static Matrix ShadowView;
        static Matrix ShadowProjection;

        static CellPass PassKind;
        static readonly List<DungeonCell> VisibleCells;
        static readonly List<DungeonCell> LightCells;
        static readonly List<DungeonCell> ShadowCells;

        static readonly string[] GothicFloorFile;

        static readonly Vector3[] GothicFloorScale;

        static readonly Vector3[] GothicFloorShift;
        public static int VisibleDungeonCells => VisibleCells.Count;

        static PlacedBoxDraw()
        {
            VisibleCells = new List<DungeonCell>();
            LightCells = new List<DungeonCell>();
            ShadowCells = new List<DungeonCell>();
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
            if ((Floor == null || Floor.Cells == null))
            {
                return;
            }
        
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
                if (Vector2.DistanceSquared(new Vector2(At.X, At.Z), new Vector2(Focus.X, Focus.Z)) <= CandleReach * CandleReach * 9)
                {
                    LightCells.Add(Cell);
                }
            }
        }
        static BoundingBox CellBounds(DungeonCell Cell)
        {
            Vector3 Feet = DungeonView.Spot(Cell.X, Cell.Y, Cell.Height);
            float Half = DungeonView.Cell * 0.5f + 16;
            return new BoundingBox(Feet + new Vector3(-Half, -16, -Half), Feet + new Vector3(Half, GothicStoreys * GothicCourse() + 40, Half));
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
            if (GraphicsDevice == null || Floor == null || Floor.Cells == null)
            {
                return;
            }
        
        
            Ensure(GraphicsDevice);
            DungeonGlow.Indoor = true;
            Soak = 0;
            GatherDungeonCells(Floor, View, Projection, Focus);
            string Root = "Content/Life Sim/Assets/Models/Dungeon HD/";
            DungeonGlow.Dark = PictureOptions.Lamps;
            if (DungeonGlow.Dark)
            {
                PassKind = CellPass.Lights;
                Visit(Floor, View, Projection, Eye, Focus, Run, FloorIndex, Root);
            }
        
        
            Vector3 Flame;
            float Reach;
            if (DungeonGlow.Dark && DungeonGlow.Nearest(Focus, out Flame, out Reach))
            {
                PassKind = CellPass.Shadow;
                LifeSimRenderResources.Get(GraphicsDevice).Shadows.CastSpot(GraphicsDevice, View, Flame, Focus, Reach, (Effect Depth, Matrix LightView, Matrix LightProjection) =>
                {
                    ShadowEffect = Depth;
                    ShadowView = LightView;
                    ShadowProjection = LightProjection;
                    ShadowPass = true;
                    ShadowCells.Clear();
                    BoundingFrustum LightSight = new BoundingFrustum(LightView * LightProjection);
                    foreach (DungeonCell Cell in Floor.Cells)
                    {
                        if (Cell != null && Cell.Walkable() && LightSight.Intersects(CellBounds(Cell)))
                        {
                            ShadowCells.Add(Cell);
                        }
                    }
        
                    try
                    {
                        Visit(Floor, View, Projection, Eye, Focus, Run, FloorIndex, Root);
                    }
                    finally
                    {
                        ShadowPass = false;
                    }
                });
            }
            else
            {
                LifeSimRenderResources.Get(GraphicsDevice).Shadows.Cast = false;
            }
        
        
            PassKind = CellPass.Color;
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            Visit(Floor, View, Projection, Eye, Focus, Run, FloorIndex, Root);
        }

        public static void DungeonDepth(GraphicsDevice GraphicsDevice, DungeonFloor Floor, Matrix View, Matrix Projection, Vector3 Eye, Vector3 Focus, DungeonRun Run, int FloorIndex)
        {
            if (GraphicsDevice == null || (Floor == null || Floor.Cells == null))
            {
                return;
            }
        
            LifeSimRenderResources.Get(GraphicsDevice).Shadows.DrawSceneDepth(GraphicsDevice, Depth =>
            {
                ShadowEffect = Depth;
                ShadowView = View;
                ShadowProjection = Projection;
                PassKind = CellPass.Depth;
                ShadowPass = true;
                try
                {
                    Visit(Floor, View, Projection, Eye, Focus, Run, FloorIndex, "Content/Life Sim/Assets/Models/Dungeon HD/");
                }
                finally
                {
                    ShadowPass = false;
                    PassKind = CellPass.Color;
                }
            });
        }

        static void Visit(DungeonFloor Floor, Matrix View, Matrix Projection, Vector3 Eye, Vector3 Focus, DungeonRun Run, int FloorIndex, string Root)
        {
            IList<DungeonCell> ListCells;
            if (PassKind == CellPass.Lights)
            {
                ListCells = LightCells;
            }
            else
 if (PassKind == CellPass.Shadow)
                {
                    ListCells = ShadowCells;
                }
                else
                {
                    ListCells = VisibleCells;
                }
            for (int C = 0; C < ListCells.Count; C++)
            {
                DungeonCell Cell = ListCells[C];
                if (!Cell.Walkable())
                {
                    continue;
                }
        
        
                Vector3 Feet = DungeonView.Spot(Cell.X, Cell.Y, Cell.Height);
                if (PassKind != CellPass.Lights)
                {
                    bool Portal = Cell.Role == DungeonRole.StairUp || Cell.Role == DungeonRole.StairDown;
                    int RiseX = 0;
                    int RiseY = 0;
                    float Rise = 0f;
                    float Angle = 0f;
                    bool Step = Cell.Role == DungeonRole.Step && DungeonRun.StairAim(Floor, Cell, true, out RiseX, out RiseY, out Rise, out Angle);
                    if (!Step)
                    {
                        int Pick = DungeonFloorVariant(Floor, Cell);
                        Kit(Root + GothicFloorFile[Pick], GothicFloorScale[Pick], GothicFloorShift[Pick], Feet, Cell.Rotation * MathHelper.PiOver2, View, Projection);
                    }
        
        
                    if (Step)
                    {
                        Kit(Root + "Dungeon Half Stair.glb", GothicHalfStair(Rise), Vector3.Zero, Feet, Angle, View, Projection);
                    }
                    else if (Portal && DungeonRun.StairAim(Floor, Cell, false, out RiseX, out RiseY, out Rise, out Angle))
                    {
                        Kit(Root + "Dungeon Stairs 1.glb", GothicStair(DungeonView.Rise), Vector3.Zero, Feet, Angle, View, Projection);
                    }
        
        
                    if (!Step && !Portal)
                    {
                        Vector3 Lid = Feet + new Vector3(0f, GothicStoreys * GothicCourse(), 0f);
                        Kit(Root + "Dungeon Ceiling.glb", new Vector3(DungeonView.Cell, DungeonView.Cell, 12f), new Vector3(0f, -0.5f, 0f), Lid, 0f, MathHelper.PiOver2, View, Projection);
                    }
        
        
                    bool North = Blocked(Floor, Cell, 0, -1);
                    bool South = Blocked(Floor, Cell, 0, 1);
                    bool East = Blocked(Floor, Cell, 1, 0);
                    bool West = Blocked(Floor, Cell, -1, 0);
                    int Sides = (Convert.ToInt32(North)) + (Convert.ToInt32(South)) + (Convert.ToInt32(East)) + (Convert.ToInt32(West));
                    bool Elbow = false;
                    if (Sides == 2 && North && West)
                    {
                        Elbow = Corner(Root, Feet, -1f, -1f, MathHelper.PiOver2, Eye, Focus, View, Projection);
                    }
                    else if (Sides == 2 && North && East)
                    {
                        Elbow = Corner(Root, Feet, 1f, -1f, -MathHelper.Pi, Eye, Focus, View, Projection);
                    }
                    else if (Sides == 2 && South && East)
                    {
                        Elbow = Corner(Root, Feet, 1f, 1f, -MathHelper.PiOver2, Eye, Focus, View, Projection);
                    }
                    else if (Sides == 2 && South && West)
                    {
                        Elbow = Corner(Root, Feet, -1f, 1f, 0f, Eye, Focus, View, Projection);
                    }
        
        
                    if (!Elbow)
                    {
                        Lip(Floor, Cell, 0, -1, 0f, Eye, Focus, Root, View, Projection);
                        Lip(Floor, Cell, 0, 1, MathHelper.Pi, Eye, Focus, Root, View, Projection);
                        Lip(Floor, Cell, 1, 0, -MathHelper.PiOver2, Eye, Focus, Root, View, Projection);
                        Lip(Floor, Cell, -1, 0, MathHelper.PiOver2, Eye, Focus, Root, View, Projection);
                    }
        
        
                    if (Cell.Role == DungeonRole.Door)
                    {
                        bool Across = East == false && West == false;
                        float DoorAngle;
                        if (Across)
                        {
                            DoorAngle = MathHelper.PiOver2;
                        }
                        else
                        {
                            DoorAngle = 0f;
                        }
                        Kit(Root + "Dungeon Doorway 1.glb", new Vector3(DungeonView.Cell / 0.941f), Vector3.Zero, Feet, DoorAngle, View, Projection);
                        bool Plain = ((Cell.X + Cell.Y) & 1) == 0;
                        Vector3 Above = Feet + new Vector3(0f, GothicCourse(), 0f);
                        if (Plain)
                        {
                            float Height = GothicCourse();
                            Kit(Root + "Dungeon Wall 2.glb", new Vector3(DungeonView.Cell / 0.875f, Height, Height), Vector3.Zero, Above, DoorAngle, View, Projection);
                        }
                        else
                        {
                            Kit(Root + "Dungeon Wall 1.glb", new Vector3(GothicCourse()), Vector3.Zero, Above, DoorAngle, View, Projection);
                        }
                    }
                }
        
        
                Furnish(Floor, Cell, FloorIndex, Eye, Focus, Root, View, Projection);
            }
        
        
            if (PassKind != CellPass.Lights)
            {
                Matrix Selectedvalue;

                if (ShadowPass)
                {
                    Selectedvalue = ShadowView * ShadowProjection;
                }
                else
                {
                    Selectedvalue = View * Projection;
                }

                BoundingFrustum ObjectSight = new BoundingFrustum(Selectedvalue);
                foreach (DungeonObject Item in Floor.Objects)
                {
                    DungeonCell Cell = Floor.At(Item.X, Item.Y);
                    if (Cell == null)
                    {
                        continue;
                    }
        
                    Vector3 At = DungeonView.Spot(Item.X, Item.Y, Cell.Height);
                    if (!ObjectSight.Intersects(new BoundingSphere(At + new Vector3(0, 8, 0), 20)))
                    {
                        continue;
                    }
        
                    float PreviousSoak = Soak;
                    try
                    {
                        // The available chest is a single closed mesh. Empty chests are dimmed;
                        // gameplay/open state is stored independently from its presentation.
                        if (Item.Opened)
                        {
                            Soak = 0.65f;
                        }
        
                        Kit(Root + "Dungeon Chest Closed 1.glb", new Vector3(12), Vector3.Zero, At, 0, View, Projection);
                    }
                    finally
                    {
                        Soak = PreviousSoak;
                    }
                }
            }
        
        
            if (PassKind == CellPass.Lights || Run == null)
            {
                return;
            }
        
        
            Matrix Selectedvalue2;

            if (ShadowPass)
            {
                Selectedvalue2 = ShadowView * ShadowProjection;
            }
            else
            {
                Selectedvalue2 = View * Projection;
            }

            BoundingFrustum BodySight = new BoundingFrustum(Selectedvalue2);
            for (int S = 0; S < Floor.Spawns.Count; S++)
            {
                DungeonSpawn Spawn = Floor.Spawns[S];
                if (Spawn.HP <= 0)
                {
                    continue;
                }
        
        
                string Model = Spawn.Model;
                if (Spawn.Kind == DungeonPersonKind.Monster && string.IsNullOrEmpty(Model))
                {
                    if (S % 2 == 0)
                    {
                        Model = "Bad Guy 1.glb";
                    }
                    else
                    {
                        Model = "Bad Guy 2.glb";
                    }
                }
        
        
                if (Spawn.Body != null)
                {
                    Vector3 Position = Spawn.Body.Position;
                    float Yaw = ThirdPersonRig.YawOf(Spawn.Body.RotationMatrix);
                    Vector3 Feet = new Vector3(Position.X, Position.Z, Position.Y);
                    if (!BodySight.Intersects(new BoundingBox(Feet + new Vector3(-32, -8, -32), Feet + new Vector3(32, 128, 32))))
                    {
                        continue;
                    }
        
                    ShowBody(Spawn.Body, new Vector3(Position.X, Position.Z, Position.Y), Yaw, View, Projection, Model);
                }
            }
        
        
            foreach (string Id in Run.FloorOf.Keys)
            {
                int Here;
                if (!Run.FloorOf.TryGetValue(Id, out Here) || Here != FloorIndex)
                {
                    continue;
                }
        
        
                PartyMember Who = Run.Party.Find(Id);
                Run.Settle(Id);
                float X;
                float Y;
                float Yaw;
                if (Who == null || Who.Body == null || !Run.PosX.TryGetValue(Id, out X) || !Run.PosY.TryGetValue(Id, out Y))
                {
                    continue;
                }
        
        
                float Ground;
                if (!Run.Altitude.TryGetValue(Id, out Ground))
                {
                    Ground = DungeonRun.GroundAt(Floor, X, Y);
                }
        
        
                if (!Run.Facing.TryGetValue(Id, out Yaw))
                {
                    Yaw = 0f;
                }
        
        
                Vector3 PartyFeet = new Vector3(X, Ground, Y);
                if (BodySight.Intersects(new BoundingBox(PartyFeet + new Vector3(-32, -8, -32), PartyFeet + new Vector3(32, 128, 32))))
                {
                    ShowBody(Who.Body, PartyFeet, Yaw, View, Projection, null);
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
            else
            {
                return Mix(Cell.X, Cell.Y, Floor.Index, Floor.VisualSeed) % 3;
            }
        }

        static void Furnish(DungeonFloor Floor, DungeonCell Cell, int FloorIndex, Vector3 Eye, Vector3 Focus, string Root, Matrix View, Matrix Projection)
        {
            if (Cell.Role == DungeonRole.Door || Cell.Role == DungeonRole.Step || Cell.Role == DungeonRole.StairUp || Cell.Role == DungeonRole.StairDown)
            {
                return;
            }

            bool North = Blocked(Floor, Cell, 0, -1);
            bool South = Blocked(Floor, Cell, 0, 1);
            bool East = Blocked(Floor, Cell, 1, 0);
            bool West = Blocked(Floor, Cell, -1, 0);
            bool Corridor = (North && South && !East && !West) || (East && West && !North && !South);
            int Hash = Mix(Cell.X, Cell.Y, FloorIndex, Floor.VisualSeed);
            int[] ArrayDX = { 0, 0, 1, -1 };
            int[] ArrayDY = { -1, 1, 0, 0 };
            bool[] ArraySide = { North, South, East, West };
            float[] ArrayAngle = { 0f, MathHelper.Pi, MathHelper.PiOver2, -MathHelper.PiOver2 };
            int Every;
            if (Corridor)
            {
                Every = 4;
            }
            else
            {
                Every = 3;
            }
            for (int S = 0; S < 4; S++)
            {
                if (!ArraySide[S])
                {
                    continue;
                }

                int Lane = Hash + S * 17;
                if (Lane % Every != 0)
                {
                    continue;
                }

                Vector3 Edge = DungeonView.Spot(Cell.X, Cell.Y, Cell.Height) + new Vector3(ArrayDX[S] * DungeonView.Cell * 0.5f, 0f, ArrayDY[S] * DungeonView.Cell * 0.5f);
                Vector3 Inward = new Vector3(-ArrayDX[S], 0f, -ArrayDY[S]);
                Vector3 Along = new Vector3(-ArrayDY[S], 0f, ArrayDX[S]);
                int SideX = (int)Along.X;
                int SideZ = (int)Along.Z;
                float Slide;
                if (Blocked(Floor, Cell, SideX, SideZ) && !Blocked(Floor, Cell, -SideX, -SideZ))
                {
                    Slide = -8f;
                }
                else if (Blocked(Floor, Cell, -SideX, -SideZ) && !Blocked(Floor, Cell, SideX, SideZ))
                {
                    Slide = 8f;
                }
                else
                {
                    Slide = (Lane % 3 - 1) * 5f;
                }

                Vector3 Sconce = Edge + Inward * 8f + Along * Slide + new Vector3(0f, 16f, 0f);
                if (PassKind == CellPass.Lights)
                {
                    DungeonGlow.Offer(Sconce + new Vector3(0f, 12.5f, 0f) + Inward * 1.5f, Focus, CandleReach);
                    continue;
                }

                if ((PassKind == CellPass.Color || PassKind == CellPass.Depth) && Hides(Sconce, Eye, Focus))
                {
                    continue;
                }

                Kit(Root + "Dungeon Wall Candle 1.glb", new Vector3(14f), Vector3.Zero, Sconce, ArrayAngle[S], View, Projection);
            }

            if (PassKind == CellPass.Lights || Corridor)
            {
                return;
            }

            int Roll = Hash % 34;
            if (Roll != 0 && Roll != 7)
            {
                return;
            }

            Vector3 Prop = DungeonView.Spot(Cell.X, Cell.Y, Cell.Height) + new Vector3(((Hash >> 4) % 5 - 2) * 3.5f, 0f, ((Hash >> 8) % 5 - 2) * 3.5f);
            if ((PassKind == CellPass.Color || PassKind == CellPass.Depth) && Hides(Prop, Eye, Focus))
            {
                return;
            }

            float Yaw;
            if ((Hash & 4) == 0)
            {
                Yaw = 0f;
            }
            else
            {
                Yaw = MathHelper.PiOver2;
            }
            if (Roll == 0 && Floor.GenerationVersion < DungeonGenerator.Version)
            {
                Kit(Root + "Dungeon Chest Closed 1.glb", new Vector3(15f), Vector3.Zero, Prop, Yaw, View, Projection);
            }
            else
            {
                Kit(Root + "Dungeon Urn 1 Intact.glb", new Vector3(12f), Vector3.Zero, Prop, Yaw, View, Projection);
            }
        }

        static int Mix(int X, int Y, int FloorIndex, int Seed = 0)
        {
            unchecked
            {
                int N = X * 374761393 + Y * 668265263 + FloorIndex * 1442695041 + Seed;
                N = (N ^ (N >> 13)) * 1274126177;
                return N & int.MaxValue;
            }
        }

        static void Lip(DungeonFloor Floor, DungeonCell Cell, int DX, int DY, float Angle, Vector3 Eye, Vector3 Focus, string Root, Matrix View, Matrix Projection)
        {
            DungeonCell Next = Floor.At(Cell.X + DX, Cell.Y + DY);
            if (Next != null && Next.Walkable())
            {
                return;
            }

            Vector3 Feet = DungeonView.Spot(Cell.X, Cell.Y, Cell.Height) + new Vector3(DX * DungeonView.Cell * 0.5f, 0f, DY * DungeonView.Cell * 0.5f);
            if ((PassKind == CellPass.Color || PassKind == CellPass.Depth) && Hides(Feet, Eye, Focus))
            {
                return;
            }

            bool Plain = ((Cell.X + Cell.Y) & 1) == 0;
            if (Plain)
            {
                float Height = GothicCourse();
                Stack(Root, "Dungeon Wall 2.glb", new Vector3(DungeonView.Cell / 0.875f, Height, Height), Vector3.Zero, Feet, Angle, View, Projection);
            }
            else
            {
                Stack(Root, "Dungeon Wall 1.glb", new Vector3(GothicCourse()), Vector3.Zero, Feet, Angle, View, Projection);
            }
        }

        static float GothicCourse()
        {
            return DungeonView.Cell / GothicWallSpan;
        }

        static void Stack(string Root, string File, Vector3 Scale, Vector3 Shift, Vector3 Feet, float Angle, Matrix View, Matrix Projection)
        {
            float Course = GothicCourse();
            for (int S = 0; S < GothicStoreys; S++)
            {
                Kit(Root + File, Scale, Shift, Feet + new Vector3(0f, S * Course, 0f), Angle, View, Projection);
            }
        }

        static bool Blocked(DungeonFloor Floor, DungeonCell Cell, int DX, int DY)
        {
            DungeonCell Next = Floor.At(Cell.X + DX, Cell.Y + DY);
            return Next == null || !Next.Walkable();
        }

        static bool Corner(string Root, Vector3 Feet, float X, float Z, float Angle, Vector3 Eye, Vector3 Focus, Matrix View, Matrix Projection)
        {
            Vector3 Joint = Feet + new Vector3(X * DungeonView.Cell * 0.5f, 0f, Z * DungeonView.Cell * 0.5f);
            if ((PassKind == CellPass.Color || PassKind == CellPass.Depth) && Hides(Joint, Eye, Focus))
            {
                return true;
            }

            Stack(Root, "Dungon Corner Wall.glb", new Vector3(GothicCourse()), new Vector3(GothicCornerX, 0f, -GothicCornerZ), Joint, Angle, View, Projection);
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

        static void ShowBody(PlayerCharacter Who, Vector3 Feet, float Yaw, Matrix View, Matrix Projection, string ModelFile)
        {
            if (Who == null)
            {
                return;
            }
        
        
            if (Who.Animation.BodyModel == null && Who.Unit3DSprite == null && Who.Unit3DModel == null && GameScreen.GraphicsDevice != null)
            {
                try
                {
                    if (string.IsNullOrEmpty(ModelFile))
                    {
                        Who.Animation.WearSelectedBodyModel(GameScreen.GraphicsDevice);
                    }
                    else
                    {
                        string Glb = Path.Combine("Content", "Life Sim", "Characters", "Models", ModelFile);
                        if (File.Exists(Glb))
                        {
                            Who.Animation.WearBody(GameScreen.GraphicsDevice, Glb);
                            Who.Animation.BodyScale = 52f;
                        }
                    }
                }
                catch (System.Exception Error)
                {
                    System.Diagnostics.Trace.TraceWarning("Dungeon character model: " + Error.Message);
                }
            }
        
        
            Vector3 PreviousPosition = Who.Position;
            Matrix PreviousRotation = Who.RotationMatrix;
            try
            {
                Who.Position = new Vector3(Feet.X, Feet.Z, Feet.Y);
                Who.RotationMatrix = Matrix.CreateFromAxisAngle(Vector3.UnitY, Yaw);
                if (ShadowPass)
                {
                    if (Who.Animation.BodyModel != null && !Who.Life.Away.Busy)
                    {
                        Who.Animation.BodyModel.DrawDepth(ShadowEffect, ShadowView, ShadowProjection, Who.Rendering.GetBodyWorld(Vector3.Zero));
                    }
        
        
                    return;
                }
        
        
                Who.Rendering.Draw3DOnMap(Device, View, Projection, Vector3.Zero);
            }
            finally
            {
                Who.Position = PreviousPosition;
                Who.RotationMatrix = PreviousRotation;
            }
        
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
