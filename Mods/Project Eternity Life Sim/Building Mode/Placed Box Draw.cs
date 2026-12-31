using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Units;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public struct PieceSight
    {
        public Matrix View;
        public Matrix Projection;
        public Vector3 Eye;
        public Vector3 Forward;
        public Vector2 Look;
        public Vector3 Focus;
        public bool HasFocus;
        public int ShownFloor;
        public bool HideAbove;
        // Whether the pieces between the eye and what it watches stay drawn.
        public bool ShowsBlockers;
        internal SceneVisibility Visibility;
        // Set while a dungeon is watched from outside its halls.
        public DungeonCutaway Cutaway;
    }

    [FirstUpdateMethods(nameof(Update))]
    public static partial class PlacedBoxDraw
    {
        static BasicEffect Effect;
        static VertexBuffer Vertices;
        static IndexBuffer Indices;
        static GraphicsDevice Device;
        static float Soak;
        // The share of the sky the rock hides from the piece being drawn, in a cave dug into the ground.
        static float PieceHiddenSky;
        // The ground is dug around the house being drawn, so rock may hide the sky from its pieces.
        static bool IsGroundDug = true;
        // The paint of the piece being drawn. Its model and box are multiplied by it; the loops set it back to white after.
        static Vector3 PaintTint = Vector3.One;
        static BoundingFrustum PlacedFrustum;
        static Matrix PlacedView;
        static Matrix PlacedProjection;
        // Where the drawn pieces count their detail levels while the editor shows render costs, or null.
        static PieceLodCounts LodCounts;
        // Leaves the colour untouched while an occlusion query counts the pixels of a box.
        static readonly BlendState NoColorBlend = new BlendState { ColorWriteChannels = ColorWriteChannels.None };

        public static void All(GraphicsDevice GraphicsDevice, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Matrix View, Matrix Projection, int ShownFloor, bool HideAbove)
        {
            All(GraphicsDevice, Furniture, Buildings, View, Projection, ShownFloor, HideAbove, Vector3.Zero);
        }

        public static void All(GraphicsDevice GraphicsDevice, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Matrix View, Matrix Projection, int ShownFloor, bool HideAbove,
            Vector3 Shift)
        {
            All(GraphicsDevice, Furniture, Buildings, View, Projection, ShownFloor, HideAbove, Shift, null);
        }

        public static void All(GraphicsDevice GraphicsDevice, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Matrix View, Matrix Projection, int ShownFloor, bool HideAbove,
            Vector3 Shift, HeightField Ground)
        {
            All(GraphicsDevice, Furniture, Buildings, View, Projection, ShownFloor, HideAbove, Shift, Ground, Vector3.Zero, false);
        }

        public static void All(GraphicsDevice GraphicsDevice, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Matrix View, Matrix Projection, int ShownFloor, bool HideAbove,
            Vector3 Shift, HeightField Ground, Vector3 Focus, bool HasFocus)
        {
            if (GraphicsDevice == null)
            {
                return;
            }

            if ((Furniture == null || Furniture.Count == 0) && (Buildings == null || Buildings.Count == 0))
            {
                return;
            }

            PieceSight Sight = SightOf(View, Projection, ShownFloor, HideAbove, Focus, HasFocus);
            AimPaths(Buildings);
            Pieces(GraphicsDevice, Furniture, Buildings, Shift, Ground, Sight);
        }

        public static PieceSight SightOf(Matrix View, Matrix Projection, int ShownFloor, bool HideAbove, Vector3 Focus, bool HasFocus)
        {
            PieceSight Sight = new PieceSight();
            Matrix Inverse = Matrix.Invert(View);
            Sight.View = View;
            Sight.Projection = Projection;
            Sight.Eye = Inverse.Translation;
            Sight.Forward = Inverse.Forward;
            Sight.Look = new Vector2(Sight.Forward.X, Sight.Forward.Z);
            if (Sight.Look.LengthSquared() > 0.0001f)
            {
                Sight.Look.Normalize();
            }

            Sight.ShownFloor = ShownFloor;
            Sight.HideAbove = HideAbove;
            Sight.Focus = Focus;
            Sight.HasFocus = HasFocus;
            return Sight;
        }

        /// <summary>
        /// Draws one list of pieces local to Shift. Path pieces are aimed by AimPaths, which needs every path of their chunk.
        /// </summary>
        public static void Pieces(GraphicsDevice GraphicsDevice, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Vector3 Shift, HeightField Ground, in PieceSight Sight)
        {
            Pieces(GraphicsDevice, Furniture, Buildings, Shift, Ground, null, Sight);
        }

        public static void Pieces(GraphicsDevice GraphicsDevice, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Vector3 Shift, HeightField Ground, Structure Owner, in PieceSight Sight)
        {
            if (GraphicsDevice == null)
            {
                return;
            }

            Ensure(GraphicsDevice);
            Brighten();
            SelectLodCounts(GraphicsDevice);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            TavernEffects Effects = LifeSimRenderResources.Get(GraphicsDevice).TavernEffects;
            HouseLightAtlas HouseLight = LifeSimRenderResources.Get(GraphicsDevice).HouseLight;
            PlacedModelBatch Batch = LifeSimRenderResources.Get(GraphicsDevice).GetPlacedBatch();
            IsGroundDug = Owner == null || RockCover.IsDugUnder(Owner.Bounds);
            if (Furniture != null)
            {
                foreach (FurnitureItem PlacedFurniture in Furniture)
                {
                    FurnitureItem ActiveFurniture = PlacedFurniture;
                    if (Sight.Visibility != null && Sight.Visibility.Replacement != null && Sight.Visibility.Replacement.DicPreview.TryGetValue(PlacedFurniture, out FurnitureItem Preview))
                    {
                        ActiveFurniture = Preview;
                    }
                    bool HasBrushes = ActiveFurniture.Brushes != null && ActiveFurniture.Brushes.Count > 0;
                    if (!HasBrushes)
                    {
                        Sit(ActiveFurniture, Ground, Owner);
                    }
                    if (Sight.Visibility != null && !Sight.Visibility.Shows(PlacedFurniture))
                    {
                        continue;
                    }
                    if (Sight.Cutaway != null && Sight.Cutaway.Hides(PlacedFurniture, Shift))
                    {
                        continue;
                    }
                    HouseLight.SelectLightmapPiece(Owner, ActiveFurniture, Shift);
                    Batch.SelectPiece(Owner, ActiveFurniture, Shift);
                    PaintTint = ActiveFurniture.Paint;
                    if (HasBrushes)
                    {
                        PropBrushMesh.Draw(GraphicsDevice, ActiveFurniture, Sight.View, Sight.Projection, Shift);
                        continue;
                    }

                    if (!Sight.HideAbove || ActiveFurniture.Floor <= Sight.ShownFloor)
                    {
                        Effects.Add(ActiveFurniture, Shift);
                    }
                    int AuthoredLod = CounterEndLod(ActiveFurniture, Furniture, Shift, Sight);
                    if (AuthoredLod == GltfModel.AutomaticLod)
                    {
                        AuthoredLod = HangingLod(ActiveFurniture, Shift, Sight.View, Sight.Projection, Device.Viewport.Height);
                    }
                    DrawPiece(ActiveFurniture.VisibleBody(), ActiveFurniture.Swatch, Tint(ActiveFurniture), false, false, ActiveFurniture.DrawnPose,
                        Sight.ShownFloor, Sight.HideAbove, Shift, Sight.Eye, Sight.Forward, Sight.Look, Sight.Focus, Sight.HasFocus && Sight.Visibility == null, Sight.View, Sight.Projection, false,
                        SecretaryDeskInteraction.Opening(ActiveFurniture), AuthoredLod);
                }
            }

            HouseLight.ClearLightmapPiece();
            PaintTint = Vector3.One;
            if (Buildings == null)
            {
                IsGroundDug = true;
                return;
            }

            foreach (BuildingItem ActiveBuilding in Buildings)
            {
                if (Sight.Visibility != null && !Sight.Visibility.Shows(ActiveBuilding))
                {
                    continue;
                }
                if (Sight.Cutaway != null && Sight.Cutaway.Hides(ActiveBuilding, Shift))
                {
                    continue;
                }
                if (RoadTile.IsStrip(ActiveBuilding))
                {
                    continue;
                }

                HouseLight.SelectLightmapPiece(Owner, ActiveBuilding, Shift);
                Batch.SelectPiece(Owner, ActiveBuilding, Shift);
                PaintTint = ActiveBuilding.Paint;
                if (RoadTile.IsTile(ActiveBuilding) && DrawRoadTile(ActiveBuilding, Shift, Ground, Owner, Sight))
                {
                    continue;
                }

                bool Shell = ActiveBuilding.Kind == BuildingKind.Wall || ActiveBuilding.Kind == BuildingKind.Door || ActiveBuilding.Kind == BuildingKind.Window;
                bool Opening = ActiveBuilding.Kind == BuildingKind.Door || ActiveBuilding.Kind == BuildingKind.Window;
                if (!Shell && !Sight.ShowsBlockers && Sight.Visibility == null && HidesHouse(ActiveBuilding, Shift, Sight.Eye, Sight.Forward, Sight.Focus, Sight.HasFocus))
                {
                    continue;
                }

                if (WallPlan.Shows(ActiveBuilding, Sight.ShownFloor, Sight.HideAbove))
                {
                    Effects.Add(ActiveBuilding, Shift);
                }

                bool CanBlockView = Sight.HasFocus && Sight.Visibility == null;
                if (CanBlockView && ActiveBuilding.HoldsPeople())
                {
                    if (ActiveBuilding.HitsMove(LocalOf(Sight.Eye, Shift), LocalOf(Sight.Focus, Shift)))
                    {
                        continue;
                    }

                    CanBlockView = false;
                }

                DrawPiece(ActiveBuilding.Body, ActiveBuilding.Swatch, Tint(ActiveBuilding), Shell, Opening, ActiveBuilding.DrawnPose, Sight.ShownFloor, Sight.HideAbove, Shift, Sight.Eye, Sight.Forward, Sight.Look, Sight.Focus, CanBlockView,
                    Sight.View, Sight.Projection, ActiveBuilding.Kind == BuildingKind.OverheadBeam);
            }

            HouseLight.ClearLightmapPiece();
            PaintTint = Vector3.One;
            IsGroundDug = true;
        }

        public static void StandIn(GraphicsDevice GraphicsDevice, BoundingBox Bounds, in PieceSight Sight)
        {
            if (GraphicsDevice == null)
            {
                return;
            }

            Ensure(GraphicsDevice);
            Brighten();
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            float Width = System.Math.Max(4f, Bounds.Max.X - Bounds.Min.X);
            float Length = System.Math.Max(4f, Bounds.Max.Y - Bounds.Min.Y);
            float Height = System.Math.Min(64f, System.Math.Max(12f, System.Math.Max(Width, Length) * 0.35f));
            Vector3 Center = new Vector3((Bounds.Min.X + Bounds.Max.X) * 0.5f, Height * 0.5f, (Bounds.Min.Y + Bounds.Max.Y) * 0.5f);
            Solid(Center, Width, Height, Length, new Vector3(0.38f, 0.4f, 0.36f), 0f, 0.75f, Sight.View, Sight.Projection);
        }

        /// <summary>
        /// Draws a box that is no piece, such as a section of a spell's barrier, lit as the pieces without a model are. Center is in render space.
        /// Below an Opacity of 1 the scene shows through the box and its depth is left as it was. A glowing box is not lit: it adds its swatch to the scene
        /// as light, Opacity strong, as fire. The caller draws the see-through and glowing boxes after the solid ones, the farthest first, and puts the
        /// device's states back.
        /// </summary>
        public static void DrawBox(GraphicsDevice GraphicsDevice, Vector3 Center, float Width, float Height, float Length, float Angle, Vector3 Swatch, float Opacity, bool Glows,
            Matrix View, Matrix Projection)
        {
            Ensure(GraphicsDevice);
            Brighten();
            // Both sides of a see-through box show, the far one through the near one: what lies behind it is seen through two faces.
            Device.RasterizerState = RasterizerState.CullNone;
            if (Glows)
            {
                Device.BlendState = BlendState.Additive;
                Device.DepthStencilState = DepthStencilState.DepthRead;
                Effect.LightingEnabled = false;
                // Each of the two faces gives half of the light.
                Solid(Center, Width, Height, Length, Swatch * (Opacity * .5f), Angle, 1f, View, Projection);
                Effect.LightingEnabled = true;
                return;
            }

            if (Opacity >= 1f)
            {
                Device.BlendState = BlendState.Opaque;
                Device.DepthStencilState = DepthStencilState.Default;
                Solid(Center, Width, Height, Length, Swatch, Angle, 1f, View, Projection);
                return;
            }

            // The effect gives its color already multiplied by its alpha. Each face hides the share that makes the two together hide Opacity.
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            float FaceOpacity = 1f - System.MathF.Sqrt(1f - Opacity);
            Solid(Center, Width, Height, Length, Swatch, Angle, FaceOpacity, View, Projection);
        }

        public static void ResourceNodes(GraphicsDevice GraphicsDevice, MapInfo Chunk, Vector3 Shift, in PieceSight Sight)
        {
            if (GraphicsDevice == null || Chunk == null)
            {
                return;
            }

            Ensure(GraphicsDevice);
            Brighten();
            SelectLodCounts(GraphicsDevice);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            foreach (GatherNode ActiveNode in Chunk.ResourceNodes)
            {
                if (ActiveNode == null)
                {
                    continue;
                }

                BoxVolume Body = new BoxVolume();
                Body.Position = ActiveNode.Place;
                Body.Width = ActiveNode.InteractionWidth;
                Body.Height = 1f;
                Body.Length = ActiveNode.InteractionLength;
                Body.Floor = ActiveNode.InteractionFloor;
                Vector3 Swatch;
                if (ActiveNode.Resource == "Iron")
                {
                    Swatch = new Vector3(0.45f, 0.38f, 0.4f);
                }
                else
                {
                    Swatch = new Vector3(0.55f, 0.4f, 0.25f);
                }
                DrawPiece(Body, Swatch, Vector3.One, false, false, null, Sight.ShownFloor, Sight.HideAbove, Shift, Sight.Eye, Sight.Forward, Sight.Look, Sight.Focus, Sight.HasFocus, Sight.View, Sight.Projection);
            }
        }

        public static void AimPaths(IList<BuildingItem> Buildings)
        {
            if (Buildings == null)
            {
                return;
            }

            for (int B = 0; B < Buildings.Count; B++)
            {
                if (!IsPath(Buildings[B]))
                {
                    continue;
                }

                Vector2 Here = new Vector2(Buildings[B].Position.X, Buildings[B].Position.Y);
                Vector2 Aim = Vector2.Zero;
                float Best = 96f * 96f;
                for (int J = 0; J < Buildings.Count; J++)
                {
                    if (B == J || !IsPath(Buildings[J]))
                    {
                        continue;
                    }

                    Vector2 Delta = new Vector2(Buildings[J].Position.X, Buildings[J].Position.Y) - Here;
                    float Distance = Delta.LengthSquared();
                    if (Distance < 4f || Distance > Best)
                    {
                        continue;
                    }

                    Best = Distance;
                    Aim = Delta;
                }

                if (Aim.LengthSquared() < 4f)
                {
                    continue;
                }

                Buildings[B].Angle = (float)System.Math.Atan2(Aim.X, -Aim.Y);
                Buildings[B].Height = (float)System.Math.Sqrt(Best) * 1.08f;
            }
        }

        static bool IsPath(BuildingItem Box)
        {
            return Box != null && !string.IsNullOrEmpty(Box.Model) && Box.Model.IndexOf("Path_Straight", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static void Sit(FurnitureItem Box, HeightField Ground, Structure Owner)
        {
            if (Box == null || Box.Floor > 0 || Box.Kind == BoxKind.Passable || Box.Interaction == BuiltLadder.Name)
            {
                return;
            }

            if (System.Math.Abs(Box.Position.Z - BuildFloor.Surface(0)) > 1f)
            {
                return;
            }

            HeightField GroundField = Ground;
            Vector3 GroundPosition = Box.Position;
            if (Owner != null)
            {
                double WorldX = Owner.OriginX + Box.Position.X;
                double WorldY = Owner.OriginY + Box.Position.Y;
                MapInfo GroundChunk = ChunkCross.At((float)WorldX, (float)WorldY);
                if (GroundChunk == null)
                {
                    return;
                }

                GroundPosition = ChunkOrigin.Rebase(Box.Position, Owner.OriginX, Owner.OriginY, GroundChunk);
                GroundField = GroundChunk.Heights;
            }

            if (GroundField == null)
            {
                return;
            }

            float Height;
            float SlopeX;
            float SlopeY;
            if (!GroundField.Sample(GroundPosition.X, GroundPosition.Y, out Height, out SlopeX, out SlopeY))
            {
                return;
            }

            if (Height <= Box.Position.Z + 0.5f)
            {
                return;
            }

            Box.Position = new Vector3(Box.Position.X, Box.Position.Y, Height);
        }

        static void DrawPiece(BoxVolume Box, Vector3 Swatch, Vector3 Ink, bool Shell, bool Opening, PiecePose Pose, int ShownFloor, bool HideAbove, Vector3 Shift,
            Vector3 Eye, Vector3 Forward, Vector2 Look, Vector3 Focus, bool HasFocus, Matrix View, Matrix Projection, bool Overhead = false, float FurnitureOpening = -1f, int AuthoredLod = GltfModel.AutomaticLod)
        {
            if (HideAbove && Box.Floor > ShownFloor)
            {
                return;
            }

            float DrawnWidth = Box.Width;
            float DrawnHeight = Box.Height;
            float Base = Box.Position.Z;
            if (HideAbove && Shell && Box.Width > BuildFloor.Thickness * 2f)
            {
                DrawnWidth += BuildFloor.Thickness;
            }

            if (!HideAbove && Shell && BlocksView(Box, Shift, Eye, Focus, HasFocus, Look))
            {
                return;
            }

            if (HideAbove && Shell && CutawayShell(Box, Opening, Shift, Eye, Forward, Look, out BoxVolume Stub))
            {
                DrawnHeight = Stub.Height;
                if (DrawnHeight < 1f)
                {
                    return;
                }

                Vector3 StubCenter = new Vector3(Box.Position.X, Base + DrawnHeight * 0.5f, Box.Position.Y) + Shift;
                Vector3 StubInk;
                if (Swatch.LengthSquared() > 0.01f)
                {
                    StubInk = Swatch;
                }
                else
                {
                    StubInk = new Vector3(0.45f, 0.45f, 0.5f);
                }
                Solid(StubCenter, DrawnWidth, DrawnHeight, Box.Length, StubInk, Box.Angle, 1f, View, Projection);
                return;
            }

            PieceHiddenSky = 0f;
            if (IsGroundDug)
            {
                PieceHiddenSky = RockCover.GetHiddenSkyAt(Box.Position.X + Shift.X + (float)WorldAnchor.X, Box.Position.Y + Shift.Z + (float)WorldAnchor.Z, Base + DrawnHeight * .5f + Shift.Y);
            }

            Soak = 0f;
            if (!Shell && Climate.Now.WetGround > 0.04f)
            {
                float WorldX = Box.Position.X + Shift.X + (float)WorldAnchor.X;
                float WorldZ = Box.Position.Y + Shift.Z + (float)WorldAnchor.Z;
                if (!WeatherDraw.CeilingAbove(WorldX, WorldZ, Box.Floor))
                {
                    Soak = Climate.Now.WetGround * ForestScatter.Shade(WorldX, WorldZ);
                }
            }

            Ink *= PaintTint;
            if (Soak > 0.04f)
            {
                Ink = Vector3.Lerp(Ink, Ink * new Vector3(0.42f, 0.48f, 0.52f), Soak);
            }

            if (Pose != null && PosedMesh(Pose, Box, View, Projection, Shift, Overhead, FurnitureOpening, AuthoredLod))
            {
                return;
            }

            Vector3 Center = new Vector3(Box.Position.X, Base + DrawnHeight * 0.5f, Box.Position.Y) + Shift;
            Solid(Center, DrawnWidth, DrawnHeight, Box.Length, Ink, Box.Angle, 1f, View, Projection);
            if (LodCounts != null)
            {
                LodCounts.AddBox(Center);
            }
        }

        // The next pieces count their detail levels into the render costs' open group while the editor shows them.
        static void SelectLodCounts(GraphicsDevice GraphicsDevice)
        {
            RenderCostFrame Costs = LifeSimRenderResources.Get(GraphicsDevice).Costs;
            if (Costs.Enabled)
            {
                LodCounts = Costs.PieceLods;
            }
            else
            {
                LodCounts = null;
            }
        }

        static bool BlocksView(BoxVolume Box, Vector3 Shift, Vector3 Eye, Vector3 Focus, bool HasFocus, Vector2 Look)
        {
            if (!HasFocus || Look.LengthSquared() < 0.0001f)
            {
                return false;
            }

            float C = (float)System.Math.Cos(Box.Angle);
            float S = (float)System.Math.Sin(Box.Angle);
            Vector2 Normal = new Vector2(-S, C);
            float Face = System.Math.Abs(Normal.X * Look.X + Normal.Y * Look.Y);
            if (Face < 0.35f)
            {
                return false;
            }

            Vector3 From = LocalOf(Eye, Shift);
            Vector3 To = LocalOf(Focus, Shift);
            return InsideHull(Box, From) || Box.Hits(From, To);
        }

        static bool HidesHouse(BuildingItem Box, Vector3 Shift, Vector3 Eye, Vector3 Forward, Vector3 Focus, bool HasFocus)
        {
            BoxVolume Hull;
            if (Box == null || !Box.TryHull(out Hull))
            {
                return false;
            }

            Vector3 Aim = Focus;
            if (!HasFocus)
            {
                if (Forward.Y > -0.05f)
                {
                    return false;
                }

                float Ground = Hull.Position.Z + Shift.Y + 8f;
                float T = (Ground - Eye.Y) / Forward.Y;
                if (T < 0f)
                {
                    return false;
                }

                Aim = Eye + Forward * T;
            }

            Vector3 From = LocalOf(Eye, Shift);
            Vector3 To = LocalOf(Aim, Shift);
            if (InsideHull(Hull, From) || InsideHull(Hull, To))
            {
                return true;
            }

            return Hull.Hits(From, To);
        }

        static Vector3 LocalOf(Vector3 Render, Vector3 Shift)
        {
            return new Vector3(Render.X - Shift.X, Render.Z - Shift.Z, Render.Y - Shift.Y);
        }

        static bool InsideHull(BoxVolume Hull, Vector3 Point)
        {
            if (Point.Z < Hull.Position.Z - 1f || Point.Z > Hull.Position.Z + Hull.Height + 1f)
            {
                return false;
            }

            return Hull.FootprintContains(Point.X, Point.Y);
        }

        internal static bool CutawayShell(BoxVolume Box, bool Opening, Vector3 Shift, Vector3 Eye, Vector3 Forward, Vector2 Look, out BoxVolume Stub)
        {
            Stub = Box;
            if (!InFront(Box, Shift, Eye, Forward, Look))
            {
                return false;
            }
            if (Box.Width > BuildFloor.Thickness * 2f)
            {
                Stub.Width += BuildFloor.Thickness;
            }
            Stub.Height = 0f;
            if (!Opening)
            {
                Stub.Height = System.Math.Min(Box.Height, BuildFloor.Surface(Box.Floor) + 14f - Box.Position.Z);
            }
            return true;
        }

        static bool InFront(BoxVolume Box, Vector3 Shift, Vector3 Eye, Vector3 Forward, Vector2 Look)
        {
            if (Look.LengthSquared() < 0.0001f || Forward.Y > -0.05f)
            {
                return false;
            }

            float C = (float)System.Math.Cos(Box.Angle);
            float S = (float)System.Math.Sin(Box.Angle);
            Vector2 Normal = new Vector2(-S, C);
            float Face = System.Math.Abs(Normal.X * Look.X + Normal.Y * Look.Y);
            if (Face < 0.45f)
            {
                return false;
            }

            float Ground = Box.Position.Z + Shift.Y;
            float T = (Ground - Eye.Y) / Forward.Y;
            if (T < 0f)
            {
                return false;
            }

            Vector2 Wall = new Vector2(Box.Position.X + Shift.X, Box.Position.Y + Shift.Z);
            Vector2 Cam = new Vector2(Eye.X, Eye.Z);
            Vector2 Focus = new Vector2(Eye.X + Forward.X * T, Eye.Z + Forward.Z * T);
            float CamSide = (Cam.X - Wall.X) * Normal.X + (Cam.Y - Wall.Y) * Normal.Y;
            float FocusSide = (Focus.X - Wall.X) * Normal.X + (Focus.Y - Wall.Y) * Normal.Y;
            return CamSide * FocusSide < 0f;
        }

    }
}
