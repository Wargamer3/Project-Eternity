using System.IO;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BattleMapScreen
{
    /// <summary>
    /// A .glb model that map scripts turn by its name, such as a gear that turns with a platform.
    /// Loading the prop adds its rotating model to the map, where the scripts find it.
    /// </summary>
    public class RotatingModelSpawner : InteractiveProp
    {
        private readonly BattleMap Map;
        private readonly BattleMapRotatingModel RotatingModel;

        private Animated3DModel GltfModelToDraw;
        private AlphaTestEffect GltfEffect;
        private GameTime GltfDrawTime;

        private string _ModelPath;
        private Vector3 _Offset;
        private Vector3 _Scale;
        private Vector3 _Rotation;

        public RotatingModelSpawner(BattleMap Map)
            : base("Rotating 3D model", PropCategories.Visual, new bool[,] { { true } }, false)
        {
            this.Map = Map;

            RotatingModel = new BattleMapRotatingModel(string.Empty);
            _ModelPath = string.Empty;
            GltfDrawTime = new GameTime();

            _Scale = Vector3.One;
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
            RotatingModel.Name = BR.ReadString();
            _ModelPath = BR.ReadString();

            _Offset = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
            _Scale = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
            _Rotation = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());

            LoadModel();

            Map.ListRotatingModel.Add(RotatingModel);
        }

        /// <summary>The path is a .glb file inside the Content folder.</summary>
        private void LoadModel()
        {
            if (GltfModelToDraw != null)
            {
                GltfModelToDraw.Dispose();
            }

            GltfModelToDraw = null;

            if (string.IsNullOrEmpty(_ModelPath))
            {
                return;
            }

            GltfModelToDraw = new Animated3DModel(GameScreen.GraphicsDevice, Map.Content, ContentPaths.GetReadPath("Content/" + _ModelPath), null, Map.GetModelLighting());
            GltfModelToDraw.IsLooping = true;
            if (GltfModelToDraw.AnimationNames.Count > 0)
            {
                GltfModelToDraw.PlayAnimation(0);
            }
        }

        public override void DoSave(BinaryWriter BW)
        {
            BW.Write(RotatingModel.Name);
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
            float PosX = (Position.X - Map.Camera2DPosition.X) * Map.TileSize.X;
            float PosY = (Position.Y - Map.Camera2DPosition.Y) * Map.TileSize.Y;
            g.Draw(GameScreen.sprPixel, new Rectangle((int)PosX, (int)PosY, 32, 32), Color.Red);
        }

        public override void Draw3D(GraphicsDevice GraphicsDevice, Matrix View, CustomSpriteBatch g)
        {
            if (GltfModelToDraw == null || !Map.Show3DObjects)
            {
                return;
            }

            if (GltfEffect == null || GltfEffect.IsDisposed || GltfEffect.GraphicsDevice != GraphicsDevice)
            {
                GltfEffect = new AlphaTestEffect(GraphicsDevice);
            }

            GltfModelToDraw.Draw(GraphicsDevice, GltfDrawTime, GltfEffect, View, Projection, GetWorld());
        }

        /// <summary>
        /// Rotation is in degrees around the render axes, and the scripted yaw turns the model around its own origin on top of it.
        /// Offset is in squares, and its Z is in layers. The map's world matrix places the model of a platform map with it.
        /// </summary>
        private Matrix GetWorld()
        {
            return Matrix.CreateRotationX(MathHelper.ToRadians(_Rotation.X))
                * Matrix.CreateRotationY(MathHelper.ToRadians(_Rotation.Y) + RotatingModel.Yaw)
                * Matrix.CreateRotationZ(MathHelper.ToRadians(_Rotation.Z))
                * Matrix.CreateScale(_Scale.X, _Scale.Y, _Scale.Z)
                * Matrix.CreateTranslation((Position.X + _Offset.X) * Map.TileSize.X, (Position.Z + _Offset.Z) * Map.LayerHeight, (Position.Y + _Offset.Y) * Map.TileSize.Y)
                * Map.World;
        }

        protected override InteractiveProp Copy()
        {
            RotatingModelSpawner NewProp = new RotatingModelSpawner(Map);

            return NewProp;
        }

        #region Properties

        [Category("Model")]
        [Description("The name map scripts use to turn this model.")]
        [DefaultValue("")]
        public string Name
        {
            get
            {
                return RotatingModel.Name;
            }
            set
            {
                RotatingModel.Name = value;
            }
        }

        [Category("Model")]
        [Description("The .glb file to draw, relative to the Content folder.")]
        [DefaultValue("")]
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

        [Category("Model")]
        [Description("The offset from the prop's square, in squares. Its Z is in layers.")]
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

        [Category("Model")]
        [Description("The scale of the model.")]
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

        [Category("Model")]
        [Description("The rotation of the model in degrees around the render axes, before the scripts turn it.")]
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
