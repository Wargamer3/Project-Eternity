using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The cloths a character's model wears (CCharacter::cloth), stepped after its motion and drawn after its body with the same lights. Until
    /// their first step they hang at rest on the pose drawn, as the still meshes they stand for.
    /// </summary>
    public class CharacterCloths
    {
        /// <summary>
        /// The ticks a cloth just put on takes at once, so it is not seen falling into place (the opening runs 10 to 20 after ClothStep(-1)).
        /// </summary>
        private const int SettlingSteps = 20;
        private const float AlphaReference = 127f;

        private readonly CharacterModel Owner;
        private readonly List<CharacterCloth> ListCloth;
        private readonly List<VertexPositionColorTexture[]> ListVertex;
        private readonly Dictionary<Node, Mesh> DicRemovedMesh;
        private bool IsStarted;

        /// <summary>
        /// The character's place at the last step: a draw elsewhere moves the cloths with it.
        /// </summary>
        private Matrix SteppedWorld;

        public CharacterCloths(CharacterModel Owner, List<CharacterCloth> ListCloth)
        {
            this.Owner = Owner;
            this.ListCloth = ListCloth;
            ListVertex = new List<VertexPositionColorTexture[]>();
            foreach (CharacterCloth ActiveCloth in ListCloth)
            {
                ListVertex.Add(new VertexPositionColorTexture[ActiveCloth.ArrayGridPoint.Length]);
            }

            DicRemovedMesh = new Dictionary<Node, Mesh>();
            IsStarted = false;
            SteppedWorld = Matrix.Identity;
        }

        /// <summary>
        /// CommandFRAME: the frame's own mesh is not drawn. It leaves the file's nodes while the engine's model is made from them.
        /// </summary>
        public void RemoveMeshes(ModelRoot Root)
        {
            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                foreach (CharacterCloth ActiveCloth in ListCloth)
                {
                    if (ActiveNode.Name == ActiveCloth.NodeName && ActiveNode.Mesh != null)
                    {
                        DicRemovedMesh.Add(ActiveNode, ActiveNode.Mesh);
                        ActiveNode.Mesh = null;
                    }
                }
            }
        }

        public void RestoreMeshes()
        {
            foreach (KeyValuePair<Node, Mesh> RemovedMesh in DicRemovedMesh)
            {
                RemovedMesh.Key.Mesh = RemovedMesh.Value;
            }

            DicRemovedMesh.Clear();
        }

        /// <summary>
        /// The next step starts over from rest.
        /// </summary>
        public void Forget()
        {
            IsStarted = false;
        }

        /// <summary>
        /// Goes on from the cloths of another model of the same character.
        /// </summary>
        public void Take(CharacterCloths Other)
        {
            if (!Other.IsStarted)
            {
                return;
            }

            foreach (CharacterCloth ActiveCloth in ListCloth)
            {
                foreach (CharacterCloth OtherCloth in Other.ListCloth)
                {
                    if (OtherCloth.NodeName == ActiveCloth.NodeName)
                    {
                        ActiveCloth.Take(OtherCloth);
                        IsStarted = true;
                    }
                }
            }

            SteppedWorld = Other.SteppedWorld;
        }

        /// <summary>
        /// ClothStep(-1): every cloth at rest on the model's pose.
        /// </summary>
        public void Clear(Matrix World)
        {
            foreach (CharacterCloth ActiveCloth in ListCloth)
            {
                ActiveCloth.Clear(Owner.GetNodeMatrix(ActiveCloth.NodeName) * World);
            }

            SteppedWorld = World;
            IsStarted = true;
        }

        /// <summary>
        /// ClothStep(0): one tick on the model's pose at the character's place, the floor at FloorHeight. Without wind, Wind is null.
        /// </summary>
        public void Step(Matrix World, DungeonWind Wind, bool HasFloor, float FloorHeight)
        {
            int StepCount = 1;
            if (!IsStarted)
            {
                Clear(World);
                StepCount = SettlingSteps;
            }

            Vector3 WindForce = Vector3.Zero;
            if (Wind != null)
            {
                WindForce = Wind.Force;
            }

            foreach (CharacterCloth ActiveCloth in ListCloth)
            {
                Matrix NodeWorld = Owner.GetNodeMatrix(ActiveCloth.NodeName) * World;
                foreach (CharacterClothBox ActiveBox in ActiveCloth.ListBox)
                {
                    ActiveBox.Place(Owner.GetNodeMatrix(ActiveBox.NodeName) * World);
                }

                for (int S = 0; S < StepCount; ++S)
                {
                    ActiveCloth.Step(NodeWorld, WindForce, HasFloor, FloorHeight);
                }
            }

            SteppedWorld = World;
        }

        /// <summary>
        /// Draws the cloths the model does not hide. Lighting holds the ambient light and each light's colour, on the model's scale, and
        /// ArrayLightDirection where each comes from in the world; null draws the picture's own colours. IsAdded adds the light to what is drawn.
        /// </summary>
        public void Draw(GraphicsDevice g, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Matrix World, float Opacity, SceneLighting Lighting,
            Vector3[] ArrayLightDirection, bool IsAdded)
        {
            if (!IsStarted)
            {
                Clear(World);
                IsStarted = false;
            }

            Matrix Move = Matrix.Identity;
            if (World != SteppedWorld)
            {
                Move = Matrix.Invert(SteppedWorld) * World;
            }

            Matrix PreviousWorld = ModelEffect.World;
            Matrix PreviousView = ModelEffect.View;
            Matrix PreviousProjection = ModelEffect.Projection;
            Texture2D PreviousTexture = ModelEffect.Texture;
            Vector3 PreviousColor = ModelEffect.DiffuseColor;
            float PreviousAlpha = ModelEffect.Alpha;
            bool PreviousVertexColor = ModelEffect.VertexColorEnabled;
            CompareFunction PreviousFunction = ModelEffect.AlphaFunction;
            int PreviousReference = ModelEffect.ReferenceAlpha;
            BlendState PreviousBlend = g.BlendState;
            DepthStencilState PreviousDepth = g.DepthStencilState;
            RasterizerState PreviousRaster = g.RasterizerState;
            SamplerState PreviousSampler = g.SamplerStates[0];

            ModelEffect.World = Matrix.Identity;
            ModelEffect.View = View;
            ModelEffect.Projection = Projection;
            ModelEffect.DiffuseColor = Vector3.One;
            ModelEffect.Alpha = Opacity;
            ModelEffect.VertexColorEnabled = true;
            g.RasterizerState = RasterizerState.CullNone;
            g.SamplerStates[0] = SamplerState.LinearWrap;
            g.DepthStencilState = DepthStencilState.Default;
            g.BlendState = BlendState.Opaque;
            if (Opacity < 1f)
            {
                g.BlendState = BlendState.AlphaBlend;
            }

            if (IsAdded)
            {
                g.DepthStencilState = DepthStencilState.DepthRead;
                g.BlendState = BlendState.Additive;
            }

            for (int C = 0; C < ListCloth.Count; ++C)
            {
                CharacterCloth DrawnCloth = ListCloth[C];
                if (Owner.IsNodeHidden(DrawnCloth.NodeName, DrawnCloth.MaterialIndex))
                {
                    continue;
                }

                VertexPositionColorTexture[] ArrayVertex = ListVertex[C];
                Vector3 ShownColor = Owner.GetShownColor(DrawnCloth.MaterialIndex);
                for (int V = 0; V < ArrayVertex.Length; ++V)
                {
                    int GridPoint = DrawnCloth.ArrayGridPoint[V];
                    Vector3 Normal = Vector3.TransformNormal(DrawnCloth.GetNormal(GridPoint), Move);
                    ArrayVertex[V].Position = Vector3.Transform(DrawnCloth.GetPoint(GridPoint), Move);
                    ArrayVertex[V].Color = new Color(GetLight(Lighting, ArrayLightDirection, Normal) * ShownColor);
                    ArrayVertex[V].TextureCoordinate = DrawnCloth.ArrayTexturePosition[V];
                }

                ModelEffect.Texture = Owner.GetShownTexture(DrawnCloth.MaterialIndex, DrawnCloth.ClothTexture);
                ModelEffect.AlphaFunction = CompareFunction.Always;
                if (DrawnCloth.IsAlphaTested)
                {
                    ModelEffect.AlphaFunction = CompareFunction.GreaterEqual;
                    ModelEffect.ReferenceAlpha = (int)(AlphaReference * Opacity);
                }

                foreach (EffectPass ActivePass in ModelEffect.CurrentTechnique.Passes)
                {
                    ActivePass.Apply();
                    g.DrawUserIndexedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, ArrayVertex, 0, ArrayVertex.Length,
                        DrawnCloth.ArrayTriangleVertex, 0, DrawnCloth.ArrayTriangleVertex.Length / 3);
                }
            }

            ModelEffect.World = PreviousWorld;
            ModelEffect.View = PreviousView;
            ModelEffect.Projection = PreviousProjection;
            ModelEffect.Texture = PreviousTexture;
            ModelEffect.DiffuseColor = PreviousColor;
            ModelEffect.Alpha = PreviousAlpha;
            ModelEffect.VertexColorEnabled = PreviousVertexColor;
            ModelEffect.AlphaFunction = PreviousFunction;
            ModelEffect.ReferenceAlpha = PreviousReference;
            g.BlendState = PreviousBlend;
            g.DepthStencilState = PreviousDepth;
            g.RasterizerState = PreviousRaster;
            g.SamplerStates[0] = PreviousSampler;
        }

        public void Dispose()
        {
            foreach (CharacterCloth ActiveCloth in ListCloth)
            {
                ActiveCloth.ClothTexture.Dispose();
            }
        }

        private static Vector3 GetLight(SceneLighting Lighting, Vector3[] ArrayLightDirection, Vector3 Normal)
        {
            if (Lighting == null)
            {
                return Vector3.One;
            }

            Vector3 Light = Lighting.Ambient;
            for (int L = 0; L < ArrayLightDirection.Length; ++L)
            {
                Light += Lighting.LightColors[L] * Math.Max(0f, Vector3.Dot(Normal, ArrayLightDirection[L]));
            }

            return Light;
        }
    }
}
