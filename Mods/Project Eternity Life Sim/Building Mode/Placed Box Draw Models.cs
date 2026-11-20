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
        public static void Update(GraphicsDevice GraphicsDevice, GameTime GameTime)
        {
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(GraphicsDevice);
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
            Matrix World = Matrix.CreateTranslation(ModelShift) * Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateScale(Fit) * Matrix.CreateRotationY(-Box.Angle) * Matrix.CreateTranslation(
                Feet);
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

            Model.Draw(View, Projection, World);

            return true;
        }

        static bool Mesh(string ModelPath, float ModelMeters, Vector3 ModelShift, BoxVolume Box, Matrix View, Matrix Projection, Vector3 Shift)
        {
            if (string.IsNullOrEmpty(ModelPath) || ModelMeters <= 0f || Device == null || ModelPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            if (Resources.UnreadablePlacedModels.Contains(ModelPath))
            {
                return false;
            }

            GltfModel Model;
            if (!Resources.DicPlacedModel.TryGetValue(ModelPath, out Model))
            {
                if (!File.Exists(ModelPath))
                {
                    Resources.UnreadablePlacedModels.Add(ModelPath);
                    return false;
                }

                try
                {
                    Model = new LifeSimModel(Device, LifeSimRenderResources.Get(Device).Content, ModelPath, false);
                    Model.CharacterDraw = true;
                    Model.Light = LifeSimModelLighting.Environment;
                    if (ModelPath.IndexOf("House Parts", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        Model.LightBothFaces();
                    }
                }
                catch (System.Exception)
                {
                    Resources.UnreadablePlacedModels.Add(ModelPath);
                    return false;
                }

                Resources.DicPlacedModel.Add(ModelPath, Model);
            }

            float Scale = Box.Height / ModelMeters;
            Vector3 Feet = new Vector3(Box.Position.X, Box.Position.Z, Box.Position.Y) + Shift;
            return Drawn(Model, new Vector3(Scale), ModelShift, Feet, Box.Angle, View, Projection);
        }

        static bool Kit(string ModelPath, Vector3 Scale, Vector3 ModelShift, Vector3 Feet, float Angle, Matrix View, Matrix Projection)
        {
            return Kit(ModelPath, Scale, ModelShift, Feet, Angle, 0f, View, Projection);
        }

        static bool Kit(string ModelPath, Vector3 Scale, Vector3 ModelShift, Vector3 Feet, float Angle, float Pitch, Matrix View, Matrix Projection)
        {
            if (string.IsNullOrEmpty(ModelPath) || Scale.X <= 0f || Device == null)
            {
                return false;
            }

            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            if (Resources.UnreadablePlacedModels.Contains(ModelPath))
            {
                return false;
            }

            GltfModel Model;
            if (!Resources.DicPlacedModel.TryGetValue(ModelPath, out Model))
            {
                if (!File.Exists(ModelPath))
                {
                    Resources.UnreadablePlacedModels.Add(ModelPath);
                    return false;
                }

                try
                {
                    Model = new LifeSimModel(Device, LifeSimRenderResources.Get(Device).Content, ModelPath, new GltfModelImportOptions { UseRigidLighting = true, SkinnedEffectAsset = LifeSimModelLighting.ShaderAsset });
                    Model.CharacterDraw = true;
                    Model.BothSides = true;
                    Model.Light = LifeSimModelLighting.Environment;
                    bool Bracket = ModelPath.IndexOf("Candle", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    bool Shell = Bracket || ModelPath.IndexOf("Wall", System.StringComparison.OrdinalIgnoreCase) >= 0 || ModelPath.IndexOf("Doorway", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || ModelPath.IndexOf("Ceiling", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    if (Shell)
                    {
                        Model.LightBothFaces();
                    }

                    if (Bracket)
                    {
                        Model.Glow(0.55f);
                    }
                }
                catch (System.Exception)
                {
                    Resources.UnreadablePlacedModels.Add(ModelPath);
                    return false;
                }

                Resources.DicPlacedModel.Add(ModelPath, Model);
            }

            if (ShadowPass)
            {
                // The flame's own mesh, and the lid above the room, would fill the map and turn the candle off.
                if (PassKind == CellPass.Shadow && (ModelPath.IndexOf("Candle", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || ModelPath.IndexOf("Ceiling", System.StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    return true;
                }

                Model.DrawDepth(ShadowEffect, ShadowView, ShadowProjection, Pose(Scale, ModelShift, Feet, Angle, Pitch));
                return true;
            }

            return Drawn(Model, Scale, ModelShift, Feet, Angle, Pitch, View, Projection);
        }

        static Matrix Pose(Vector3 Scale, Vector3 ModelShift, Vector3 Feet, float Angle, float Pitch)
        {
            return Matrix.CreateTranslation(ModelShift) * Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Pitch) * Matrix.CreateRotationY(-Angle) * Matrix.CreateTranslation(Feet);
        }

        static bool Drawn(GltfModel Model, Vector3 Scale, Vector3 ModelShift, Vector3 Feet, float Angle, Matrix View, Matrix Projection)
        {
            return Drawn(Model, Scale, ModelShift, Feet, Angle, 0f, View, Projection);
        }

        static bool Drawn(GltfModel Model, Vector3 Scale, Vector3 ModelShift, Vector3 Feet, float Angle, float Pitch, Matrix View, Matrix Projection)
        {
            Matrix World = Pose(Scale, ModelShift, Feet, Angle, Pitch);
            ModelLight Light = SkyDraw.CharacterLight(World);


            if (Soak > 0.04f)
            {
                Vector3 Dim = Vector3.Lerp(Vector3.One, new Vector3(0.42f, 0.48f, 0.52f), Soak);
                Light.Ambient *= Dim;
                Light.Color *= Dim;
            }

            Model.Light = Light;
            Model.Draw(View, Projection, World);
            return true;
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
