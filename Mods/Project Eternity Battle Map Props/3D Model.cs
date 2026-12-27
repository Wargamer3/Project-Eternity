using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
#if !WINDOWS_UAP
using System.Drawing.Design;
using System.Windows.Forms.Design;
#endif
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
#if !WINDOWS_UAP
using ProjectEternity.Core.Editor;
#endif
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BattleMapScreen
{
    public class Model3DSpawner : InteractiveProp
    {
#if !WINDOWS_UAP
        public class ModelSelector : UITypeEditor
        {
            public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
            {
                return UITypeEditorEditStyle.Modal;
            }

            public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
            {
                IWindowsFormsEditorService svc = (IWindowsFormsEditorService)
                    provider.GetService(typeof(IWindowsFormsEditorService));
                if (svc != null)
                {
                    List<string> Items = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathMapModels);
                    if (Items != null)
                    {
                        value = Items[0].Substring(0, Items[0].Length - 4).Substring(20);
                    }
                }
                return value;
            }
        }

#endif

        private readonly BattleMap Map;

        private Model ModelToDraw;
        private Animated3DModel GltfModelToDraw;
        private AlphaTestEffect GltfEffect;

        private string _ModelPath;
        private Vector3 _Offset;
        private Vector3 _Scale;
        private Vector3 _Rotation;

        private readonly Dictionary<string, int> DicNodeIndexByPartName;
        private readonly Dictionary<string, Matrix> DicRestTransformByPartName;

        public Model3DSpawner(BattleMap Map)
            : base("3D model", PropCategories.Visual, new bool[,] { { true } }, false)
        {
            this.Map = Map;
            DicNodeIndexByPartName = new Dictionary<string, int>();
            DicRestTransformByPartName = new Dictionary<string, Matrix>();

            _ModelPath = string.Empty;

            Scale = Vector3.One;
        }

        public override void LoadPreset(ContentManager Content)
        {
        }

        public override void Unload()
        {
            if (GltfModelToDraw != null)
            {
                GltfModelToDraw.Dispose();
            }

            if (GltfEffect != null)
            {
                GltfEffect.Dispose();
            }
        }

        public override void DoLoad(BinaryReader BR)
        {
            _ModelPath = BR.ReadString();

            _Offset = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
            _Scale = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
            _Rotation = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());

            LoadModel();
            Map.ListCarrierProp.Add(this);
        }

        /// <summary>A path ending in .glb is a file inside the Content folder. Any other path is a compiled model in Assets/Models.</summary>
        private void LoadModel()
        {
            if (GltfModelToDraw != null)
            {
                GltfModelToDraw.Dispose();
            }

            ModelToDraw = null;
            GltfModelToDraw = null;
            DicNodeIndexByPartName.Clear();
            DicRestTransformByPartName.Clear();

            if (string.IsNullOrEmpty(_ModelPath))
            {
                return;
            }

            if (_ModelPath.EndsWith(".glb", StringComparison.OrdinalIgnoreCase))
            {
                ModelFile File = new ModelFile(ContentPaths.GetReadPath("Content/" + _ModelPath), new object());
                GltfModelToDraw = new Animated3DModel(GameScreen.GraphicsDevice, Map.Content, File, Map.GetModelLighting());
                GltfModelToDraw.IsLooping = true;
                if (GltfModelToDraw.AnimationNames.Count > 0)
                {
                    GltfModelToDraw.PlayAnimation(0);
                }

                return;
            }

            ModelToDraw = Map.Content.Load<Model>("Assets/Models/" + _ModelPath);

            foreach (ModelMesh mesh in ModelToDraw.Meshes)
            {
                foreach (ModelMeshPart part in mesh.MeshParts)
                {
                    Effect NewEffect = Map.Content.Load<Effect>("Shaders/Default Shader 3D").Clone();
                    NewEffect.Parameters["ModelTexture"].SetValue(((BasicEffect)part.Effect).Texture);
                    part.Effect = NewEffect;
                }
            }
        }

        public override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ModelPath);

            BW.Write(_Offset.X);
            BW.Write(_Offset.Y);
            BW.Write(_Offset.Z);

            BW.Write(_Scale.X);
            BW.Write(_Scale.Y);
            BW.Write(_Scale.Z);

            BW.Write(_Rotation.X);
            BW.Write(_Rotation.Y);
            BW.Write(_Rotation.Z);
        }

        public override void Update(GameTime gameTime)
        {
            if (GltfModelToDraw != null)
            {
                GltfModelToDraw.Update(gameTime);
                Map.AddModelLights(GltfModelToDraw, GetWorld());
            }
        }

        public override void OnUnitSelected(ActionPanel PanelOwner, Squad SelectedUnit)
        {
        }

        public override void OnUnitBeforeStop(ActionPanel PanelOwner, Squad StoppedUnit, Vector3 PositionToStopOn)
        {
        }

        public override void OnMovedOverBeforeStop(Squad SelectedUnit, Vector3 PositionMovedOn, Vector3 PositionStoppedOn)
        {
        }

        public override void OnMovedOverBeforeStop(Unit SelectedUnit, Vector3 PositionMovedOn, UnitMapComponent PositionStoppedOn)
        {
        }

        public override void OnUnitStop(Squad StoppedUnit)
        {
        }

        public override void OnUnitStop(Unit StoppedUnit, UnitMapComponent UnitPosition)
        {
        }

        public override void OnBattleEnd(Squad Attacker, Squad Defender)
        {
        }

        public override void OnTurnEnd(int PlayerIndex)
        {
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float PosX = Position.X * Map.TileSize.X - Map.Camera2DPosition.X;
            float PosY = Position.Y * Map.TileSize.Y - Map.Camera2DPosition.Y;
            g.Draw(GameScreen.sprPixel, new Rectangle((int)PosX, (int)PosY, 32, 32), Color.Red);
        }

        public override void Draw3D(GraphicsDevice GraphicsDevice, Matrix View, CustomSpriteBatch g)
        {
            Draw3DWithoutGlow(GraphicsDevice, View, g);
            Draw3DGlow(GraphicsDevice, View);
        }

        public override void Draw3DGlow(GraphicsDevice GraphicsDevice, Matrix View)
        {
            DrawGltfModel(GraphicsDevice, View, Animated3DModel.DrawStages.Glow);
        }

        private void DrawGltfModel(GraphicsDevice GraphicsDevice, Matrix View, Animated3DModel.DrawStages Stage)
        {
            if (GltfModelToDraw != null && Map.Show3DObjects)
            {
                if (GltfEffect == null || GltfEffect.IsDisposed || GltfEffect.GraphicsDevice != GraphicsDevice)
                {
                    GltfEffect = new AlphaTestEffect(GraphicsDevice);
                }

                GltfModelToDraw.DrawStage(GraphicsDevice, GltfEffect, View, Projection, GetWorld(), 1f, Stage);
            }
        }

        public override void Draw3DWithoutGlow(GraphicsDevice GraphicsDevice, Matrix View, CustomSpriteBatch g)
        {
            DrawGltfModel(GraphicsDevice, View, Animated3DModel.DrawStages.WithoutGlow);

            if (ModelToDraw != null && Map.Show3DObjects)
            {
                foreach (ModelMesh mesh in ModelToDraw.Meshes)
                {
                    foreach (ModelMeshPart part in mesh.MeshParts)
                    {
                        part.Effect.Parameters["ShowAlpha"].SetValue(0f);
                    }

                }
                
                DrawModel2(ModelToDraw, View, Projection, GetWorld());
                
                foreach (ModelMesh mesh in ModelToDraw.Meshes)
                {
                    foreach (ModelMeshPart part in mesh.MeshParts)
                    {
                        part.Effect.Parameters["ShowAlpha"].SetValue(1f);
                    }
                }

                GraphicsDevice.DepthStencilState = DepthStencilState.DepthRead;
                GraphicsDevice.BlendState = BlendState.AlphaBlend;

                DrawModel2(ModelToDraw, View, Projection, GetWorld());

                GraphicsDevice.DepthStencilState = DepthStencilState.Default;

                GraphicsDevice.BlendState = BlendState.AlphaBlend;
            }
        }

        public override bool HasModelPart(string PartName)
        {
            if (GltfModelToDraw == null)
            {
                return false;
            }

            if (!DicNodeIndexByPartName.ContainsKey(PartName))
            {
                List<int> ListPartNode = GltfModelToDraw.GetAttachedNodes(new List<string>() { PartName });
                if (ListPartNode.Count == 0)
                {
                    return false;
                }

                DicNodeIndexByPartName.Add(PartName, ListPartNode[0]);
                DicRestTransformByPartName.Add(PartName, GltfModelToDraw.GetNodeRestTransform(ListPartNode[0]));
            }

            return true;
        }

        public override Matrix GetModelPartMovement(string PartName)
        {
            Matrix ModelWorld = GetWorld();

            return Matrix.Invert(DicRestTransformByPartName[PartName] * ModelWorld) * GltfModelToDraw.GetNodeModelTransform(DicNodeIndexByPartName[PartName]) * ModelWorld;
        }

        /// <summary>
        /// Rotation is in degrees around the render axes. Offset is in squares, and its Z is in layers.
        /// The map's world matrix places the model of a platform map with it, and is the identity on other maps.
        /// </summary>
        private Matrix GetWorld()
        {
            return Matrix.CreateRotationX(MathHelper.ToRadians(Rotation.X))
                * Matrix.CreateRotationY(MathHelper.ToRadians(Rotation.Y))
                * Matrix.CreateRotationZ(MathHelper.ToRadians(Rotation.Z))
                * Matrix.CreateScale(Scale.X, Scale.Y, Scale.Z)
                * Matrix.CreateTranslation((Position.X + Offset.X) * Map.TileSize.X, (Position.Z + Offset.Z) * Map.LayerHeight, (Position.Y + Offset.Y) * Map.TileSize.Y)
                * Map.World;
        }

        private void DrawModel(Model model, Matrix view, Matrix projection, Matrix world)
        {
            Matrix[] transforms = new Matrix[model.Bones.Count];
            model.CopyAbsoluteBoneTransformsTo(transforms);
            
            foreach (ModelMesh mesh in model.Meshes)
            {
                foreach (BasicEffect effect in mesh.Effects)
                {
                    effect.World = world;
                    effect.View = view;
                    effect.Projection = projection;
                }

                mesh.Draw();
            }
        }

        private void DrawModel2(Model model, Matrix view, Matrix projection, Matrix world)
        {
            Matrix[] transforms = new Matrix[model.Bones.Count];
            model.CopyAbsoluteBoneTransformsTo(transforms);

            foreach (ModelMesh mesh in model.Meshes)
            {
                foreach (ModelMeshPart part in mesh.MeshParts)
                {
                    Matrix worldInverseTransposeMatrix = Matrix.Transpose(Matrix.Invert(world));
                    part.Effect.Parameters["WorldInverseTransposeMatrix"].SetValue(worldInverseTransposeMatrix);
                    part.Effect.Parameters["WorldMatrix"].SetValue(world);
                    part.Effect.Parameters["ViewMatrix"].SetValue(view);
                    part.Effect.Parameters["ProjectionMatrix"].SetValue(projection);
                    part.Effect.Parameters["AmbienceColor"].SetValue(new Vector4(0.0f, 0.0f, 0.0f, 1));
                    part.Effect.Parameters["DiffuseColor"].SetValue(new Vector4(4f, 4f, 4f, 1));
                    part.Effect.Parameters["DiffuseLightDirection"].SetValue(new Vector3(0.3f, 0.9f, 0.9f));
                }

                mesh.Draw();
            }
        }

        protected override InteractiveProp Copy()
        {
            Model3DSpawner NewProp = new Model3DSpawner(Map);

            return NewProp;
        }

        #region Properties

#if !WINDOWS_UAP
        [Editor(typeof(ModelSelector), typeof(UITypeEditor))]
#endif
        [CategoryAttribute("Model")]
        [DescriptionAttribute("The model path. A .glb path is read from the Content folder, any other path from the compiled models in Assets/Models.")]
        [DefaultValueAttribute(0)]
        public string ModelPath
        {
            get
            {
                return _ModelPath;
            }
            set
            {
                _ModelPath = value;
                LoadModel();
            }
        }

        [CategoryAttribute("Model"),
        DescriptionAttribute("The offset."),
        DefaultValueAttribute(0)]
        public Vector3 Offset
        {
            get
            {
                return _Offset;
            }
            set
            {
                _Offset = value;
            }
        }

        [CategoryAttribute("Model"),
        DescriptionAttribute("The scale."),
        DefaultValueAttribute(0)]
        public Vector3 Scale
        {
            get
            {
                return _Scale;
            }
            set
            {
                _Scale = value;
            }
        }

        [CategoryAttribute("Model"),
        DescriptionAttribute("The rotation."),
        DefaultValueAttribute(0)]
        public Vector3 Rotation
        {
            get
            {
                return _Rotation;
            }
            set
            {
                _Rotation = value;
            }
        }

        #endregion
    }
}
