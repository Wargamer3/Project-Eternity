using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A model of a scene's preview, made from its file as the game makes those of its maps and characters: lit from the side its faces are turned to,
    /// its lamps in their own colours, its glows added to the picture. The scene draws it; what the game draws over it, the light over full and the
    /// cloths, is drawn here.
    /// </summary>
    public class ScenePreviewModel
    {
        /// <summary>
        /// A longer way than this between two pictures, or one back, is a jump in the scene: the cloths start over.
        /// </summary>
        private const double LongestStep = 60d;

        public readonly Animated3DModel Model;

        /// <summary>
        /// The character that wears the model's cloths, null for a model without any.
        /// </summary>
        private readonly CharacterModel ClothedCharacter;
        private readonly TownModelLight TownLight;

        /// <summary>
        /// The look the scene gives the materials, null until the model's first picture.
        /// </summary>
        private Dictionary<int, ModelMaterialSample> DicSceneSample;

        /// <summary>
        /// The same with the depth of the materials that blend.
        /// </summary>
        private readonly Dictionary<int, ModelMaterialSample> DicDepthSample;

        /// <summary>
        /// The frames that face the camera, by node index, and whether each turns about the vertical only; and the turns of the last picture.
        /// </summary>
        private readonly Dictionary<int, bool> DicUprightByBillboard;
        private readonly Dictionary<int, System.Numerics.Matrix4x4> DicFacingTurn;

        /// <summary>
        /// The names of its nodes and their places at rest, in the model's order.
        /// </summary>
        private readonly List<string> ListNodeName;
        private readonly List<Matrix> ListNodeRest;

        /// <summary>
        /// The shadow it casts and the file it comes from, with the model's node that carries each of its nodes.
        /// </summary>
        private string ShadowPath;
        private ShadowMesh Shadow;
        private int[] ArrayShadowNode;
        private readonly List<Vector3> ListShadowCorner;
        private readonly List<Vector3> ListVolumeCorner;
        private readonly GraphicsDevice Device;
        private readonly string ModelPath;
        private readonly DateTime WriteTime;
        private double SteppedFrame;

        public ScenePreviewModel(GraphicsDevice Device, ContentManager Content, string ModelPath)
        {
            this.Device = Device;
            this.ModelPath = ModelPath;
            WriteTime = File.GetLastWriteTimeUtc(ModelPath);
            SteppedFrame = 0d;
            DicUprightByBillboard = new Dictionary<int, bool>();
            DicFacingTurn = new Dictionary<int, System.Numerics.Matrix4x4>();
            ListNodeName = new List<string>();
            ListNodeRest = new List<Matrix>();
            ShadowPath = string.Empty;
            Shadow = null;
            ArrayShadowNode = null;
            ListShadowCorner = new List<Vector3>();
            ListVolumeCorner = new List<Vector3>();
            DicSceneSample = null;
            DicDepthSample = new Dictionary<int, ModelMaterialSample>();
            ModelRoot Root = MapFrameCodes.Load(ModelPath);
            if (ScenePreviewMapHour.IsMapPart(ModelPath, Root))
            {
                ScenePreviewMapHour.HideObjects(ModelPath, Root);
                TownModelAlpha.Prepare(Device, Root);
            }

            TownModelLight.Prepare(Root);
            if (CharacterCloth.HasCloths(Root))
            {
                ClothedCharacter = new CharacterModel(Device, Content, ModelPath);
                Model = ClothedCharacter.PreviewModel;
            }
            else
            {
                ClothedCharacter = null;
                Model = new Animated3DModel(Device, Content, Root, BrightSkyModelMetadata.Instance, null);
            }

            TownModelLight.Add(Model, Root);
            TownLight = TownModelLight.Get(Model);
            // The model orders its nodes as the scene walks them.
            List<Node> ListSceneNode = CharacterModel.GetSceneNodes(Root);
            for (int N = 0; N < ListSceneNode.Count; ++N)
            {
                ListNodeName.Add(ListSceneNode[N].Name);
                ListNodeRest.Add(ShadowMesh.ToXna(ListSceneNode[N].WorldMatrix));
                if (ModelBillboards.IsBillboard(ListSceneNode[N]))
                {
                    DicUprightByBillboard.Add(N, ModelBillboards.IsUpright(ListSceneNode[N]));
                }
            }

            ShowOwnDepth();
        }

        /// <summary>
        /// Whether it is the model of that file as it is now.
        /// </summary>
        public bool IsFor(GraphicsDevice Device, string ModelPath)
        {
            return this.Device == Device && this.ModelPath == ModelPath && File.GetLastWriteTimeUtc(ModelPath) == WriteTime;
        }

        /// <summary>
        /// Whether it was made from that file, given from the content folder.
        /// </summary>
        public bool IsFrom(string PreviewModelPath)
        {
            return ModelPath.EndsWith("/" + PreviewModelPath.Replace('\\', '/'), StringComparison.Ordinal);
        }

        /// <summary>
        /// Takes off what a scene put on the model.
        /// </summary>
        public void Reset()
        {
            Model.StopAnimation();
            Model.SetMaterialTextures(null);
            Model.SetAnimationLayers(null);
            Model.SetNodeTurns(null);
            Model.Lighting = SceneLighting.Unlit;
            DicSceneSample = null;
            ShowOwnDepth();
            if (ClothedCharacter != null)
            {
                ClothedCharacter.ForgetCloths();
            }
        }

        /// <summary>
        /// Has the materials that blend hide what is drawn behind them later, as the game's do, for the model about to be drawn.
        /// </summary>
        public void ShowDepth()
        {
            if (DicSceneSample == null || !TownLight.HasDepthMaterial)
            {
                return;
            }

            DicDepthSample.Clear();
            foreach (KeyValuePair<int, ModelMaterialSample> SceneSample in DicSceneSample)
            {
                DicDepthSample.Add(SceneSample.Key, SceneSample.Value);
            }

            TownLight.AddDepth(DicDepthSample);
            Model.SetMaterialSamples(DicDepthSample);
        }

        /// <summary>
        /// GetBBoardMatrix: turns the frames with a billboard code toward the camera, for the model posed and about to be drawn at World.
        /// </summary>
        public void FaceCamera(Matrix World, Matrix View)
        {
            if (DicUprightByBillboard.Count == 0)
            {
                return;
            }

            DicFacingTurn.Clear();
            Model.SetNodeTurns(null);
            Vector3 Eye = Matrix.Invert(View).Translation;
            foreach (KeyValuePair<int, bool> ActiveBillboard in DicUprightByBillboard)
            {
                Matrix NodeWorld = Model.GetNodeModelTransform(ActiveBillboard.Key) * World;
                System.Numerics.Matrix4x4 InverseWorld;
                if (System.Numerics.Matrix4x4.Invert(NodeWorld.ToNumerics(), out InverseWorld))
                {
                    DicFacingTurn.Add(ActiveBillboard.Key, ModelBillboards.GetFacingWorld(NodeWorld, Eye, ActiveBillboard.Value).ToNumerics() * InverseWorld);
                }
            }

            Model.SetNodeTurns(DicFacingTurn);
        }

        /// <summary>
        /// Adds the shadow of the file at NewShadowPath, carried by the posed model at World, dropped along Direction.
        /// </summary>
        public void AddShadow(DungeonShadows Shadows, string NewShadowPath, Matrix World, Vector3 Direction)
        {
            if (ShadowPath != NewShadowPath)
            {
                ShadowPath = NewShadowPath;
                Shadow = new ShadowMesh(ShadowPath);
                ArrayShadowNode = Shadow.FindBodyNodes(ListNodeName, ListNodeRest);
            }

            Matrix[] ArrayBodyMatrix = new Matrix[ArrayShadowNode.Length];
            for (int N = 0; N < ArrayShadowNode.Length; ++N)
            {
                if (ArrayShadowNode[N] != ShadowMesh.NoNode)
                {
                    ArrayBodyMatrix[N] = Model.GetNodeModelTransform(ArrayShadowNode[N]);
                }
            }

            ListShadowCorner.Clear();
            ListVolumeCorner.Clear();
            Shadow.AddTrianglesOnBody(ArrayShadowNode, ArrayBodyMatrix, World, ListShadowCorner);
            float PlaneY = World.Translation.Y - DungeonEventCharacter.ShadowDrop;
            for (int C = 0; C + 2 < ListShadowCorner.Count; C += 3)
            {
                DungeonShadows.AddPrism(ListShadowCorner[C], ListShadowCorner[C + 1], ListShadowCorner[C + 2], Direction, PlaneY, ListVolumeCorner);
            }

            Shadows.AddVolume(ListVolumeCorner);
        }

        /// <summary>
        /// The cloths follow the model, placed at World on that frame, for the frames since the last picture.
        /// </summary>
        public void StepCloths(Matrix World, DungeonWind Wind, double Frame)
        {
            if (ClothedCharacter == null)
            {
                return;
            }

            double PassedFrames = Frame - SteppedFrame;
            if (PassedFrames < 0d || PassedFrames > LongestStep)
            {
                ClothedCharacter.ForgetCloths();
                SteppedFrame = Frame;
                PassedFrames = 1d;
            }
            else
            {
                PassedFrames = Math.Floor(PassedFrames);
                SteppedFrame += PassedFrames;
            }

            for (int F = 0; F < PassedFrames; ++F)
            {
                if (Wind != null)
                {
                    Wind.Step();
                }

                ClothedCharacter.StepCloths(World, Wind, true, World.Translation.Y);
            }
        }

        /// <summary>
        /// Draws the cloths, then the light over full on the whole model. DicShownSample is the look the scene gives the materials.
        /// </summary>
        public void DrawOver(SceneModelLight ModelLight, Dictionary<int, ModelMaterialSample> DicShownSample, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection,
            Matrix World, float Opacity)
        {
            DicSceneSample = DicShownSample;
            if (ClothedCharacter != null)
            {
                ClothedCharacter.DrawClothsAlone(Device, ModelEffect, View, Projection, World, Opacity, ModelLight.DrawnLighting, ModelLight.WorldLighting, DicSceneSample, false);
            }

            if (!ModelLight.HasExcess || !TownLight.HasLitMaterial)
            {
                return;
            }

            // The fog takes its share of the added light and gives none of its colour a second time.
            Vector3 FogColor = ModelEffect.FogColor;
            ModelEffect.FogColor = Vector3.Zero;
            Model.SetMaterialSamples(GetExcessSamples(DicSceneSample));
            Model.Lighting = ModelLight.ExcessLighting;
            Model.Draw(Device, new GameTime(), ModelEffect, View, Projection, World, Opacity);
            Model.SetMaterialSamples(DicSceneSample);
            Model.Lighting = ModelLight.DrawnLighting;
            if (ClothedCharacter != null)
            {
                ClothedCharacter.DrawClothsAlone(Device, ModelEffect, View, Projection, World, Opacity, ModelLight.ExcessLighting, ModelLight.WorldLighting, DicSceneSample, true);
            }

            ModelEffect.FogColor = FogColor;
        }

        public void Dispose()
        {
            if (ClothedCharacter != null)
            {
                ClothedCharacter.Dispose();
                return;
            }

            Model.Dispose();
        }

        /// <summary>
        /// The depth of the materials that blend, before a scene gives them a look.
        /// </summary>
        private void ShowOwnDepth()
        {
            DicDepthSample.Clear();
            TownLight.AddDepth(DicDepthSample);
            Model.SetMaterialSamples(DicDepthSample);
        }

        /// <summary>
        /// The materials the lights reach, added to the picture as opaque and as far slid as the scene shows them.
        /// </summary>
        private Dictionary<int, ModelMaterialSample> GetExcessSamples(Dictionary<int, ModelMaterialSample> DicSceneSample)
        {
            TownLight.ShowExcess();
            Dictionary<int, ModelMaterialSample> DicExcessSample = TownLight.GetSamples();
            foreach (KeyValuePair<int, ModelMaterialSample> SceneSample in DicSceneSample)
            {
                ModelMaterialSample ExcessSample;
                if (DicExcessSample.TryGetValue(SceneSample.Key, out ExcessSample) && ExcessSample.Additive)
                {
                    DicExcessSample[SceneSample.Key] = new ModelMaterialSample(null, SceneSample.Value.TextureOffset, SceneSample.Value.Opacity, true);
                }
            }

            return DicExcessSample;
        }
    }
}
