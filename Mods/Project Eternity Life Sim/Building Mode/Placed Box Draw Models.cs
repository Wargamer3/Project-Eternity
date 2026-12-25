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
        // How much of a new building model's textures goes to the GPU per frame: 8 MB, 512 rows of a 4096 wide texture, a few milliseconds.
        const int ImageUploadBytesPerFrame = 8 * 1024 * 1024;

        public static void Update(GraphicsDevice GraphicsDevice, GameTime GameTime)
        {
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(GraphicsDevice);
            Resources.TavernEffects.Seconds += GameTime.ElapsedGameTime.TotalSeconds;
            foreach (GltfModel Model in Resources.DicPlacedModel.Values)
            {
                Model.Update(GameTime);
            }
            foreach (FbxModel Model in Resources.DicPlacedFbxModel.Values)
            {
                Model.Update(GameTime);
            }
        }

        static bool Prop(string ModelPath, float ModelMeters, Vector3 ModelShift, BoxVolume Box, Matrix View, Matrix Projection, Vector3 Shift)
        {
            if (string.IsNullOrEmpty(ModelPath) || ModelMeters <= 0f || Device == null || !ModelPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            if (Resources.UnreadablePlacedModels.Contains(ModelPath))
            {
                return false;
            }

            FbxModel Model;
            if (!Resources.DicPlacedFbxModel.TryGetValue(ModelPath, out Model))
            {
                if (!File.Exists(ModelPath))
                {
                    Resources.UnreadablePlacedModels.Add(ModelPath);
                    return false;
                }

                try
                {
                    Model = new FbxModel(Device, LifeSimRenderResources.Get(Device).Content, ModelPath);
                }
                catch (System.Exception)
                {
                    Resources.UnreadablePlacedModels.Add(ModelPath);
                    return false;
                }

                Resources.DicPlacedFbxModel.Add(ModelPath, Model);
            }

            Model.Light = LifeSimModelLighting.FbxWorld;
            bool Wet = Soak > 0.04f;
            if (Wet)
            {
                Vector3 Dim = Vector3.Lerp(Vector3.One, new Vector3(0.42f, 0.48f, 0.52f), Soak);
                ModelLight WetLight = Model.Light;
                WetLight.Ambient *= Dim;
                WetLight.Color *= Dim;
                WetLight.FillColor *= Dim;
                Model.Light = WetLight;
            }

            Model.Light = LifeSimModelLighting.UnderRock(Model.Light, PieceHiddenSky);

            Matrix Pose = PropPose(ModelPath, ModelMeters, ModelShift, Box, Shift);
            Model.Draw(View, Projection, Pose);
            if (LodCounts != null)
            {
                LodCounts.AddModel(0, Pose.Translation);
            }

            return true;
        }

        static Matrix PropPose(string ModelPath, float ModelMeters, Vector3 ModelShift, BoxVolume Box, Vector3 Shift)
        {
            Vector3 Fit = new Vector3(Box.Height / ModelMeters);
            if (ModelPath.IndexOf("Path_Straight", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                float Span;
                if (Box.Height > 12f)
                {
                    Span = Box.Height;
                }
                else
                {
                    Span = 48f;
                }
                Fit = new Vector3(36f / 0.50f, 28f, Span / 0.98f);
            }
            else if (ModelPath.IndexOf("Medieval Village Pack", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                bool PropPiece = ModelPath.IndexOf("Props", System.StringComparison.OrdinalIgnoreCase) >= 0;
                float FitAdjustment;

                if (PropPiece)
                {
                    FitAdjustment = 2.5f;
                }
                else
                {
                    FitAdjustment = 5f;
                }

                Fit *= FitAdjustment;
            }

            Vector3 Feet = new Vector3(Box.Position.X, Box.Position.Z, Box.Position.Y) + Shift;
            if (Box.HasTilt())
            {
                Matrix LocalPose = Matrix.CreateTranslation(ModelShift) * Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateScale(Fit);
                return LocalPose * Box.GetModelTilt() * Matrix.CreateRotationY(-Box.Angle) * Matrix.CreateTranslation(Feet);
            }

            return Matrix.CreateTranslation(ModelShift) * Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateScale(Fit) * Matrix.CreateRotationY(-Box.Angle) * Matrix.CreateTranslation(Feet);
        }

        static int HangingLod(FurnitureItem Piece, Vector3 Shift, Matrix View, Matrix Projection, int ViewportHeight)
        {
            if (Piece == null || Piece.Kind != BoxKind.Passable || Piece.ModelMeters <= 0f)
            {
                return GltfModel.AutomaticLod;
            }

            CatalogItem Card = BuildCatalog.Find(Piece.Interaction);
            if (Card == null || Card.Hanging == null || Card.Hanging.Kind == HangingKinds.Sign)
            {
                return GltfModel.AutomaticLod;
            }

            // Sample the size of one link, or the lantern hanger omitted by its lower meshes.
            float FeatureMeters = System.MathF.Min(Piece.ModelMeters, .173316f);
            float VisiblePixels = 12f;
            if (Card.Hanging.Kind == HangingKinds.Lantern)
            {
                FeatureMeters = .18f;
                VisiblePixels = 2f;
            }
            float Pixels = FeatureMeters * (Piece.Height / Piece.ModelMeters) * System.MathF.Abs(Projection.M22) * (.5f * ViewportHeight);
            if (System.MathF.Abs(Projection.M34) > .5f)
            {
                Vector3 Middle = new Vector3(Piece.Position.X, Piece.Position.Z + Piece.Height * .5f, Piece.Position.Y) + Shift;
                Pixels /= System.MathF.Max(.01f, -Vector3.Transform(Middle, View).Z);
            }
            if (Pixels >= VisiblePixels)
            {
                return 0;
            }
            return GltfModel.AutomaticLod;
        }

        static int CounterEndLod(FurnitureItem End, IList<FurnitureItem> Furniture, Vector3 Shift, in PieceSight Sight)
        {
            int JoinSide = BuildCatalog.CounterEndJoinSide(End.Model);
            if (JoinSide == 0 || (Sight.HideAbove && End.Floor > Sight.ShownFloor))
            {
                return GltfModel.AutomaticLod;
            }

            FurnitureItem Middle = BuildPlan.CounterNeighbor(End, Furniture, JoinSide);
            if (Middle == null || Middle.ModelMeters <= 0f || string.IsNullOrEmpty(Middle.Model))
            {
                return GltfModel.AutomaticLod;
            }

            GltfModel Reference = GetPlacedModel(LifeSimRenderResources.Get(Device), Middle.Model, false);
            if (Reference == null)
            {
                return GltfModel.AutomaticLod;
            }

            Matrix World = ModelPose(Middle.Model, Middle.ModelMeters, Middle.ModelShift, Middle.VisibleBody(), Shift, false);
            return Reference.AuthoredLodForView(Sight.View, Sight.Projection, World);
        }

        static bool Mesh(string ModelPath, float ModelMeters, Vector3 ModelShift, BoxVolume Box, Matrix View, Matrix Projection, Vector3 Shift, bool Overhead = false, float FurnitureOpening = -1f,
            int AuthoredLod = GltfModel.AutomaticLod)
        {
            if (string.IsNullOrEmpty(ModelPath) || ModelMeters <= 0f || Device == null || ModelPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            SurfaceItem Surface = WallCatalog.FittedModel(ModelPath);
            return Mesh(ModelPath, ModelPose(ModelPath, ModelMeters, ModelShift, Box, Shift, Overhead), View, Projection, Surface != null && Surface.HasGlazing, FurnitureOpening, AuthoredLod);
        }

        internal static Matrix ModelPose(string ModelPath, float ModelMeters, Vector3 ModelShift, BoxVolume Box, Vector3 Shift, bool Overhead)
        {
            SurfaceItem Surface = WallCatalog.FittedModel(ModelPath);
            Vector3 Scale = new Vector3(Box.Height / ModelMeters);
            if (Surface != null)
            {
                Scale = Surface.ModelScale(Box, Overhead);
            }
            Vector3 Feet = new Vector3(Box.Position.X, Box.Position.Z, Box.Position.Y) + Shift;
            if (Surface != null && Surface.ModelOriginAtFloorTop)
            {
                // Place the authored walking plane at the top of the floor.
                Scale.Y = Scale.X;
                Feet.Y += Box.Height - Surface.FloorModelTop * Scale.Y;
            }

            float Pitch = 0f;
            if (Overhead && Surface != null)
            {
                Feet.Y += Box.Height * 0.5f;
                ModelShift.Y -= Surface.ModelSize.Y * 0.5f;
                Pitch = MathHelper.PiOver2;
            }
            if (Box.HasTilt())
            {
                return Pose(Scale, ModelShift, Vector3.Zero, 0f, Pitch) * Box.GetModelTilt() * Pose(Vector3.One, Vector3.Zero, Feet, Box.Angle, 0f);
            }

            return Pose(Scale, ModelShift, Feet, Box.Angle, Pitch);
        }

        static bool Mesh(string ModelPath, Matrix World, Matrix View, Matrix Projection, bool Layered, float FurnitureOpening = -1f, int AuthoredLod = GltfModel.AutomaticLod)
        {
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            bool Translucent = Layered || BuildCatalog.IsFogModel(ModelPath);
            GltfModel Model = GetPlacedModel(Resources, ModelPath, Translucent);
            if (Model == null)
            {
                return false;
            }

            if (FurnitureOpening >= 0f && Model.AnimationDuration(SecretaryDeskInteraction.MotionName) > 0d)
            {
                if (Model.ActiveAnimationName != SecretaryDeskInteraction.MotionName)
                {
                    Model.PlayAnimation(SecretaryDeskInteraction.MotionName);
                    Model.IsLooping = false;
                }
                Model.SetAnimationSeconds(Model.AnimationDuration(SecretaryDeskInteraction.MotionName) * FurnitureOpening);
            }
            return Drawn(Model, World, View, Projection, Translucent || BuildCatalog.HasGlazedFurniture(ModelPath), AuthoredLod);
        }

        internal static bool ExteriorModelsReady(GraphicsDevice GraphicsDevice, Structure House)
        {
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(GraphicsDevice);
            foreach (BuildingItem BuildingPiece in House.Buildings)
            {
                if (!PlacedModelReady(Resources, BuildingPiece.Model))
                {
                    return false;
                }
            }
            return true;
        }

        internal static string GetPendingFurnishing(LifeSimRenderResources Resources, Structure House)
        {
            foreach (FurnitureItem Furnishing in House.Furniture)
            {
                if (!PlacedModelAvailable(Resources, Furnishing.Model))
                {
                    return Furnishing.Model;
                }
            }
            return null;
        }

        static bool PlacedModelAvailable(LifeSimRenderResources Resources, string ModelPath)
        {
            return string.IsNullOrEmpty(ModelPath) || !ModelPath.EndsWith(".glb", System.StringComparison.OrdinalIgnoreCase)
                || Resources.DicPlacedModel.ContainsKey(ModelPath) || Resources.UnreadablePlacedModels.Contains(ModelPath);
        }

        internal static bool PlacedModelReady(LifeSimRenderResources Resources, string ModelPath)
        {
            if (PlacedModelAvailable(Resources, ModelPath))
            {
                return true;
            }
            if (Resources.LoadedBuildingModelThisFrame)
            {
                return false;
            }
            if (Resources.PendingBuilding == null)
            {
                HashSet<string> SetResidentImages = Resources.PlacedModelOptions.SharedImages.GetResidentKeys();
                Resources.PendingBuildingPath = ModelPath;
                Resources.PendingBuilding = System.Threading.Tasks.Task.Run(() => new GltfPreparedModel(ModelPath, Resources.PlacedModelOptions, SetResidentImages));
                return false;
            }
            if (!Resources.PendingBuilding.IsCompleted)
            {
                return false;
            }
            string CompletedPath = Resources.PendingBuildingPath;
            if (Resources.PendingBuilding.IsCompletedSuccessfully)
            {
                Resources.LoadedBuildingModelThisFrame = true;
                // The textures go up over the next frames, and the model is created in a frame that uploads none.
                GltfImageCache SharedImages = Resources.PlacedModelOptions.SharedImages;
                if (!SharedImages.HoldsImages(Resources.PendingBuilding.Result))
                {
                    SharedImages.UploadImages(Resources.PendingBuilding.Result, ImageUploadBytesPerFrame);
                    return false;
                }

                SurfaceItem Surface = WallCatalog.FittedModel(CompletedPath);
                bool Translucent = BuildCatalog.IsFogModel(CompletedPath) || (Surface != null && Surface.HasGlazing);
                GetPlacedModel(Resources, CompletedPath, Translucent, Resources.PendingBuilding.Result);
            }
            else
            {
                Resources.UnreadablePlacedModels.Add(CompletedPath);
                System.Diagnostics.Trace.TraceError("Building model " + CompletedPath + ": " + Resources.PendingBuilding.Exception);
            }
            Resources.PendingBuilding = null;
            Resources.PendingBuildingPath = null;
            return Resources.DicPlacedModel.ContainsKey(ModelPath) || Resources.UnreadablePlacedModels.Contains(ModelPath);
        }

        static GltfModel GetPlacedModel(LifeSimRenderResources Resources, string ModelPath, bool Translucent, GltfPreparedModel PreparedModel = null)
        {
            if (Resources.UnreadablePlacedModels.Contains(ModelPath))
            {
                return null;
            }

            bool Fog = BuildCatalog.IsFogModel(ModelPath);
            GltfModel Model;
            if (!Resources.DicPlacedModel.TryGetValue(ModelPath, out Model))
            {
                if (!File.Exists(ModelPath))
                {
                    Resources.UnreadablePlacedModels.Add(ModelPath);
                    return null;
                }

                GltfModelImportOptions Options = Resources.PlacedModelOptions;
                if (PreparedModel != null)
                {
                    Options = new GltfModelImportOptions
                    {
                        UseRigidLighting = true,
                        UseAuthoredLods = Options.UseAuthoredLods,
                        SkinnedEffectAsset = Options.SkinnedEffectAsset,
                        SharedImages = Options.SharedImages,
                        ColorProcessing = Options.ColorProcessing,
                        PreparedModel = PreparedModel,
                        LoadNormalMaps = Options.LoadNormalMaps,
                    };
                }
                LifeSimModel Placed = new LifeSimModel(Resources.Device, Resources.Content, ModelPath, Options);
                Placed.PlayCandleFlames();
                if (BuildCatalog.HasGlazedFurniture(ModelPath))
                {
                    Placed.UseMaterialSidedness();
                }
                Model = Placed;
                Model.CharacterDraw = true;
                Model.BothSides = Translucent;
                if (Fog)
                {
                    Model.Glow(1f);
                }
                Model.Light = LifeSimModelLighting.Environment;

                Resources.DicPlacedModel.Add(ModelPath, Model);
            }

            return Model;
        }

        static bool DrawRoadTile(BuildingItem Tile, Vector3 Shift, HeightField Ground, Structure Owner, in PieceSight Sight)
        {
              if (!RoadTile.GetGroundPose(Tile, Shift, Ground, Owner, out Matrix World))
            {
                return true;
            }
          Soak = Climate.Now.WetGround;
            PieceHiddenSky = 0f;
            return Mesh(Tile.Model, World, Sight.View, Sight.Projection, false);
        }

        internal static Matrix Pose(Vector3 Scale, Vector3 ModelShift, Vector3 Feet, float Angle, float Pitch)
        {
            return Matrix.CreateTranslation(ModelShift) * Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Pitch) * Matrix.CreateRotationY(-Angle) * Matrix.CreateTranslation(Feet);
        }

        static bool Drawn(GltfModel Model, Matrix World, Matrix View, Matrix Projection, bool Translucent, int AuthoredLod = GltfModel.AutomaticLod)
        {
            if (PlacedFrustum == null || View != PlacedView || Projection != PlacedProjection)
            {
                PlacedView = View;
                PlacedProjection = Projection;
                if (PlacedFrustum == null)
                {
                    PlacedFrustum = new BoundingFrustum(View * Projection);
                }
                else
                {
                    PlacedFrustum.Matrix = View * Projection;
                }
            }
            if (!Model.IsPlacedModelVisible(PlacedFrustum, World))
            {
                return true;
            }
            ModelLight Light = LifeSimModelLighting.World;
            if (DungeonGlow.Indoor)
            {
                Light = SkyDraw.CharacterLight(World);
            }

            if (Soak > 0.04f)
            {
                Vector3 Dim = Vector3.Lerp(Vector3.One, new Vector3(0.42f, 0.48f, 0.52f), Soak);
                Light.Ambient *= Dim;
                Light.Color *= Dim;
                Light.FillColor *= Dim;
            }

            Light = LifeSimModelLighting.UnderRock(Light, PieceHiddenSky);
            Model.Light = Light;
            Model.Tint = PaintTint;
            if (Translucent && LifeSimRenderResources.Get(Device).TavernEffects.QueueGlazing(Model, World, View, Projection, Light))
            {
                Model.DrawPass(View, Projection, World, false);
            }
            else
            {
                Model.Draw(View, Projection, World, AuthoredLod);
            }
            Model.Tint = Vector3.One;
            if (LodCounts != null)
            {
                CountDrawnLod(Model, World, View, Projection, AuthoredLod);
            }
            return true;
        }

        // Counts the detail level the model drew at: the given one, or the finest its groups chose for the view. A model without
        // authored detail levels draws at full detail.
        static void CountDrawnLod(GltfModel Model, Matrix World, Matrix View, Matrix Projection, int AuthoredLod)
        {
            int Level = AuthoredLod;
            if (Level == GltfModel.AutomaticLod)
            {
                Level = Model.AuthoredLodForView(View, Projection, World);
            }
            if (Level == GltfModel.AutomaticLod)
            {
                Level = 0;
            }
            LodCounts.AddModel(Level, World.Translation);
        }

        static void Solid(Vector3 Center, float Width, float Height, float Length, Vector3 Tint, float Angle, float Alpha, Matrix View, Matrix Projection)
        {
            Effect.View = View;
            Effect.Projection = Projection;
            Effect.Alpha = Alpha;
            Effect.World = Matrix.CreateScale(System.Math.Max(Width, 0.5f), System.Math.Max(Height, 0.5f), System.Math.Max(Length,
                0.5f)) * Matrix.CreateRotationY(-Angle) * Matrix.CreateTranslation(Center);
            Effect.DiffuseColor = Tint;
            Device.SetVertexBuffer(Vertices);
            Device.Indices = Indices;
            foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, 12);
            }
        }

        // Draws a box in render space that changes neither colour nor depth, for an occlusion query to count the pixels of it that pass
        // the depth test. The caller puts the device's states back.
        public static void DrawQueryBox(GraphicsDevice GraphicsDevice, BoundingBox Bounds, Matrix View, Matrix Projection)
        {
            Ensure(GraphicsDevice);
            Device.BlendState = NoColorBlend;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            Vector3 Size = Bounds.Max - Bounds.Min;
            Solid((Bounds.Min + Bounds.Max) * 0.5f, Size.X, Size.Y, Size.Z, Vector3.One, 0f, 1f, View, Projection);
        }

        static Vector3 Tint(BuildingItem Box)
        {
            if (Box.Swatch.LengthSquared() > 0.01f)
            {
                return Box.Swatch;
            }

            if (Box.Kind == BuildingKind.Door)
            {
                return new Vector3(0.55f, 0.36f, 0.18f);
            }

            if (Box.Kind == BuildingKind.Window)
            {
                return new Vector3(0.45f, 0.75f, 0.9f);
            }

            if (Box.Kind == BuildingKind.Floor)
            {
                return new Vector3(0.55f, 0.48f, 0.32f);
            }

            if (Box.Kind == BuildingKind.Stairs)
            {
                return new Vector3(0.62f, 0.62f, 0.66f);
            }

            return new Vector3(0.45f, 0.45f, 0.5f);
        }

        static Vector3 Tint(FurnitureItem Box)
        {
            if (Box.Swatch.LengthSquared() > 0.01f)
            {
                return Box.Swatch;
            }

            if (Box.Kind == BoxKind.Long && Box.Upright)
            {
                return new Vector3(0.45f, 0.45f, 0.5f);
            }

            if (Box.IsRope)
            {
                return new Vector3(0.55f, 0.32f, 0.16f);
            }

            if (Box.Kind == BoxKind.Step)
            {
                return new Vector3(0.72f, 0.72f, 0.76f);
            }

            if (Box.Interaction == "Bed")
            {
                return new Vector3(0.45f, 0.32f, 0.7f);
            }

            if (Box.Interaction == "Fridge")
            {
                return new Vector3(0.3f, 0.62f, 0.8f);
            }

            return new Vector3(0.9f, 0.55f, 0.22f);
        }

        static void Ensure(GraphicsDevice GraphicsDevice)
        {
            Device = GraphicsDevice;
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(GraphicsDevice);
            if (Resources.PlacedBoxVertices != null)
            {
                Vertices = Resources.PlacedBoxVertices;
                Indices = Resources.PlacedBoxIndices;
                Effect = Resources.PlacedBoxEffect;
                return;
            }
            const float Half = 0.5f;
            Vector3[] ArrayCorners = new Vector3[]
            {
                new Vector3(-Half, -Half, -Half),
                new Vector3(Half, -Half, -Half),
                new Vector3(Half, Half, -Half),
                new Vector3(-Half, Half, -Half),
                new Vector3(-Half, -Half, Half),
                new Vector3(Half, -Half, Half),
                new Vector3(Half, Half, Half),
                new Vector3(-Half, Half, Half)
            };
            Vector3[] ArrayNormals = new Vector3[]
            {
                Vector3.Backward,
                Vector3.Forward,
                Vector3.Left,
                Vector3.Right,
                Vector3.Down,
                Vector3.Up
            };
            int[] ArrayFaces = new int[]
            {
                0, 1, 2, 0, 2, 3,
                5, 4, 7, 5, 7, 6,
                4, 0, 3, 4, 3, 7,
                1, 5, 6, 1, 6, 2,
                4, 5, 1, 4, 1, 0,
                3, 2, 6, 3, 6, 7
            };

            VertexPositionNormalTexture[] ArrayData = new VertexPositionNormalTexture[36];
            int[] ArrayIndex = new int[36];
            for (int D = 0; D < 36; D++)
            {
                ArrayData[D] = new VertexPositionNormalTexture(ArrayCorners[ArrayFaces[D]], ArrayNormals[D / 6], Vector2.Zero);
                ArrayIndex[D] = D;
            }

            Vertices = new VertexBuffer(GraphicsDevice, typeof(VertexPositionNormalTexture), ArrayData.Length, BufferUsage.WriteOnly);
            Vertices.SetData(ArrayData);
            Indices = new IndexBuffer(GraphicsDevice, IndexElementSize.ThirtyTwoBits, ArrayIndex.Length, BufferUsage.WriteOnly);
            Indices.SetData(ArrayIndex);

            Effect = new BasicEffect(GraphicsDevice);
            Effect.LightingEnabled = true;
            Effect.TextureEnabled = false;
            Effect.VertexColorEnabled = false;
            Effect.EnableDefaultLighting();
            Resources.PlacedBoxVertices = Vertices;
            Resources.PlacedBoxIndices = Indices;
            Resources.PlacedBoxEffect = Effect;
        }

        // The pieces of a structure that stop light, for the many maps of a bake. Place goes from the structure to the one being baked.
        // Windows, glazing, and fog are left out so light passes them. Lamps are left out so a shade does not hide its own bulb.
        public static void CopyLightBlockers(GraphicsDevice GraphicsDevice, Structure House, Matrix Place, List<LightBlockerPiece> ListBlocker)
        {
            Ensure(GraphicsDevice);
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(GraphicsDevice);
            foreach (BuildingItem ActiveBuilding in House.Buildings)
            {
                if (ActiveBuilding.Kind != BuildingKind.Window)
                {
                    bool Upright = ActiveBuilding.Kind == BuildingKind.Wall || ActiveBuilding.Kind == BuildingKind.Door || ActiveBuilding.Kind == BuildingKind.FlimsyWall
                        || ActiveBuilding.Kind == BuildingKind.Railing;
                    ListBlocker.Add(CreateLightBlocker(Resources, ActiveBuilding, ActiveBuilding.Body, Tint(ActiveBuilding), ActiveBuilding.Kind == BuildingKind.OverheadBeam, Upright, Place));
                }
            }

            foreach (FurnitureItem ActiveFurniture in House.Furniture)
            {
                if (StopsLight(ActiveFurniture))
                {
                    ListBlocker.Add(CreateLightBlocker(Resources, ActiveFurniture, ActiveFurniture.VisibleBody(), Tint(ActiveFurniture), false, false, Place));
                }
            }
        }

        static LightBlockerPiece CreateLightBlocker(LifeSimRenderResources Resources, PlacedPiece Piece, BoxVolume Body, Vector3 BoxTint, bool Overhead, bool Upright, Matrix Place)
        {
            GltfModel Model = null;
            Matrix Pose = Matrix.Identity;
            if (!string.IsNullOrEmpty(Piece.Model) && Piece.ModelMeters > 0f && !Piece.Model.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase) && !LetsLightThrough(Piece.Model))
            {
                Model = GetPlacedModel(Resources, Piece.Model, false);
                Pose = ModelPose(Piece.Model, Piece.ModelMeters, Piece.ModelShift, Body, Vector3.Zero, Overhead);
            }

            return new LightBlockerPiece(Piece, Body, BoxTint, Overhead, Upright, Model, Pose, Place);
        }

        static bool StopsLight(FurnitureItem Furnishing)
        {
            Vector4 Bulb;
            return !LampGlow.HasLampLight(Furnishing, Vector3.Zero, out Bulb) && (Furnishing.Brushes == null || Furnishing.Brushes.Count == 0);
        }

        static bool LetsLightThrough(string ModelPath)
        {
            SurfaceItem Surface = WallCatalog.FittedModel(ModelPath);
            return (Surface != null && Surface.HasGlazing) || BuildCatalog.IsFogModel(ModelPath);
        }

        // Draws the pieces that stop light, such as a chunk's loose ones, into a depth map, in the frame View starts from. With LoadedModelsOnly, a piece
        // whose glTF model is not loaded yet is drawn as its box instead of loading the model on the spot.
        public static void PiecesDepth(GraphicsDevice GraphicsDevice, Effect Depth, IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture, Matrix View, Matrix Projection,
            bool LoadedModelsOnly)
        {
            Ensure(GraphicsDevice);
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(GraphicsDevice);
            foreach (BuildingItem ActiveBuilding in Buildings)
            {
                if (ActiveBuilding.Kind != BuildingKind.Window)
                {
                    PieceDepth(Resources, Depth, ActiveBuilding.Body, ActiveBuilding.Model, ActiveBuilding.ModelMeters, ActiveBuilding.ModelShift, ActiveBuilding.Kind == BuildingKind.OverheadBeam, LoadedModelsOnly, Tint(ActiveBuilding), View, Projection);
                }
            }

            foreach (FurnitureItem ActiveFurniture in Furniture)
            {
                if (StopsLight(ActiveFurniture))
                {
                    PieceDepth(Resources, Depth, ActiveFurniture.VisibleBody(), ActiveFurniture.Model, ActiveFurniture.ModelMeters, ActiveFurniture.ModelShift, false, LoadedModelsOnly,
                        Tint(ActiveFurniture), View, Projection);
                }
            }
        }

        // The pieces of a structure that get lightmaps in a Max bake, with their poses in the structure's frame: the glTF models the color
        // pass draws with the model shader. Windows, glazing, fog, and road tiles keep the light volume. Lamps are fixtures, which let the
        // rays toward the lamps through, so a shade does not hide its own bulb from the paths; ListFixture tells them apart.
        public static void CopyLightmapPieces(IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture, List<PlacedPiece> ListPiece, List<Matrix> ListWorld, List<bool> ListFixture)
        {
            foreach (BuildingItem ActiveBuilding in Buildings)
            {
                if (ActiveBuilding.Kind != BuildingKind.Window && !RoadTile.IsTile(ActiveBuilding) && IsLightmapModel(ActiveBuilding.Model, ActiveBuilding.ModelMeters))
                {
                    ListPiece.Add(ActiveBuilding);
                    ListWorld.Add(ModelPose(ActiveBuilding.Model, ActiveBuilding.ModelMeters, ActiveBuilding.ModelShift, ActiveBuilding.Body, Vector3.Zero, ActiveBuilding.Kind == BuildingKind.OverheadBeam));
                    ListFixture.Add(false);
                }
            }

            foreach (FurnitureItem ActiveFurniture in Furniture)
            {
                if ((ActiveFurniture.Brushes == null || ActiveFurniture.Brushes.Count == 0) && IsLightmapModel(ActiveFurniture.Model, ActiveFurniture.ModelMeters))
                {
                    Vector4 Bulb;
                    ListPiece.Add(ActiveFurniture);
                    ListWorld.Add(ModelPose(ActiveFurniture.Model, ActiveFurniture.ModelMeters, ActiveFurniture.ModelShift, ActiveFurniture.VisibleBody(), Vector3.Zero, false));
                    ListFixture.Add(LampGlow.HasLampLight(ActiveFurniture, Vector3.Zero, out Bulb));
                }
            }
        }

        // The pieces of a structure drawn as plain boxes, without a model: in a Max bake they stop the paths as they stop the light volumes'
        // rays, with their tint as albedo. Each gives twelve triangles, three corners each, and one albedo per triangle.
        public static void CopyLightmapBlockers(IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture, List<Vector3> ListCorner, List<Vector3> ListAlbedo)
        {
            foreach (BuildingItem ActiveBuilding in Buildings)
            {
                if (ActiveBuilding.Kind != BuildingKind.Window && !HasModelFile(ActiveBuilding.Model, ActiveBuilding.ModelMeters))
                {
                    CopyBoxTriangles(BoxPose(ActiveBuilding.Body), LinearAlbedo(Tint(ActiveBuilding)), ListCorner, ListAlbedo);
                }
            }

            foreach (FurnitureItem ActiveFurniture in Furniture)
            {
                Vector4 Bulb;
                if (!LampGlow.HasLampLight(ActiveFurniture, Vector3.Zero, out Bulb) && (ActiveFurniture.Brushes == null || ActiveFurniture.Brushes.Count == 0)
                    && !HasModelFile(ActiveFurniture.Model, ActiveFurniture.ModelMeters))
                {
                    CopyBoxTriangles(BoxPose(ActiveFurniture.VisibleBody()), LinearAlbedo(Tint(ActiveFurniture)), ListCorner, ListAlbedo);
                }
            }
        }

        static bool HasModelFile(string ModelPath, float ModelMeters)
        {
            return !string.IsNullOrEmpty(ModelPath) && ModelMeters > 0f && File.Exists(ModelPath);
        }

        static void CopyBoxTriangles(Matrix World, Vector3 Albedo, List<Vector3> ListCorner, List<Vector3> ListAlbedo)
        {
            Vector3[] ArrayBoxCorner = new Vector3[8];
            for (int C = 0; C < 8; C++)
            {
                Vector3 UnitCorner = new Vector3((C & 1) - 0.5f, ((C >> 1) & 1) - 0.5f, ((C >> 2) & 1) - 0.5f);
                ArrayBoxCorner[C] = Vector3.Transform(UnitCorner, World);
            }

            // Two triangles per face, by corner bits: x is 1, y is 2, z is 4.
            int[] ArrayFaceCorner = new int[]
            {
                0, 2, 3, 0, 3, 1,
                4, 5, 7, 4, 7, 6,
                0, 4, 6, 0, 6, 2,
                1, 3, 7, 1, 7, 5,
                0, 1, 5, 0, 5, 4,
                2, 6, 7, 2, 7, 3,
            };
            foreach (int FaceCorner in ArrayFaceCorner)
            {
                ListCorner.Add(ArrayBoxCorner[FaceCorner]);
            }

            for (int T = 0; T < 12; T++)
            {
                ListAlbedo.Add(Albedo);
            }
        }

        // A piece's box as the color pass draws it, in the structure's frame.
        static Matrix BoxPose(BoxVolume Box)
        {
            Vector3 Center = new Vector3(Box.Position.X, Box.Position.Z + Box.Height * 0.5f, Box.Position.Y);
            Matrix Scale = Matrix.CreateScale(System.Math.Max(Box.Width, 0.5f), System.Math.Max(Box.Height, 0.5f), System.Math.Max(Box.Length, 0.5f));
            if (Box.HasTilt())
            {
                Vector3 Feet = new Vector3(Box.Position.X, Box.Position.Z, Box.Position.Y);
                Matrix Lift = Matrix.CreateTranslation(0f, Box.Height * 0.5f, 0f);
                return Scale * Lift * Box.GetModelTilt() * Matrix.CreateRotationY(-Box.Angle) * Matrix.CreateTranslation(Feet);
            }

            return Scale * Matrix.CreateRotationY(-Box.Angle) * Matrix.CreateTranslation(Center);
        }

        static bool IsLightmapModel(string ModelPath, float ModelMeters)
        {
            if (string.IsNullOrEmpty(ModelPath) || ModelMeters <= 0f || ModelPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase) || !File.Exists(ModelPath))
            {
                return false;
            }

            SurfaceItem Surface = WallCatalog.FittedModel(ModelPath);
            return (Surface == null || !Surface.HasGlazing) && !BuildCatalog.IsFogModel(ModelPath) && !BuildCatalog.HasGlazedFurniture(ModelPath);
        }

        // An effect with an Albedo parameter, as for the traced bakes' voxel slices, gets the color of a piece without a glTF model; glTF parts send their own texture.
        public static void PieceDepth(LifeSimRenderResources Resources, Effect Depth, BoxVolume Box, string ModelPath, float ModelMeters, Vector3 ModelShift, bool Overhead, bool LoadedModelsOnly,
            Vector3 BoxTint, Matrix View, Matrix Projection)
        {
            EffectParameter AlbedoParameter = Depth.Parameters["Albedo"];
            if (!string.IsNullOrEmpty(ModelPath) && ModelMeters > 0f)
            {
                if (ModelPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                {
                    FbxModel Prop;
                    if (Resources.DicPlacedFbxModel.TryGetValue(ModelPath, out Prop))
                    {
                        if (AlbedoParameter != null)
                        {
                            AlbedoParameter.SetValue(LinearAlbedo(BoxTint));
                        }

                        Prop.DrawDepth(Depth, View, Projection, PropPose(ModelPath, ModelMeters, ModelShift, Box, Vector3.Zero));
                        return;
                    }
                }
                else
                {
                    if (LetsLightThrough(ModelPath))
                    {
                        return;
                    }

                    GltfModel Model = null;
                    if (!LoadedModelsOnly || Resources.DicPlacedModel.ContainsKey(ModelPath))
                    {
                        Model = GetPlacedModel(Resources, ModelPath, false);
                    }

                    if (Model != null)
                    {
                        Model.DrawDepth(Depth, View, Projection, ModelPose(ModelPath, ModelMeters, ModelShift, Box, Vector3.Zero, Overhead));
                        return;
                    }
                }
            }

            // A piece without a model is its box, as in the color pass.
            if (AlbedoParameter != null)
            {
                AlbedoParameter.SetValue(LinearAlbedo(BoxTint));
            }

            Matrix World = BoxPose(Box);
            Depth.CurrentTechnique = Depth.Techniques["Depth"];
            Depth.Parameters["WorldViewProj"].SetValue(World * View * Projection);
            Device.SetVertexBuffer(Vertices);
            Device.Indices = Indices;
            foreach (EffectPass Pass in Depth.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, 12);
            }
        }

        static Vector3 LinearAlbedo(Vector3 Tint)
        {
            return new Vector3(System.MathF.Pow(Tint.X, 2.2f), System.MathF.Pow(Tint.Y, 2.2f), System.MathF.Pow(Tint.Z, 2.2f));
        }

        static void Brighten()
        {
            Effect.AmbientLightColor = SkyDraw.SkyAmbient;
            Effect.DirectionalLight0.Direction = -SkyDraw.KeyDirection;
            Effect.DirectionalLight0.DiffuseColor = SkyDraw.KeyColor;
            Effect.DirectionalLight1.Direction = -SkyDraw.FillDirection;
            Effect.DirectionalLight1.DiffuseColor = SkyDraw.FillColor;
            Effect.DirectionalLight2.DiffuseColor = SkyDraw.FillColor * 0.35f;
        }
    }
}
