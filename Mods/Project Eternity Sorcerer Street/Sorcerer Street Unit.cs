using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Graphics;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetUnit : UnitMapComponent
    {
        private static readonly Vector3 DarkenedColor = new Vector3(0.4f, 0.4f, 0.5f);

        public string SpriteMapPath;
        public Texture2D SpriteMap;
        public UnitMap3D Unit3DSprite;
        public string Model3DPath;
        public string GltfPath;
        internal UnitStats UnitStat;
        public Animated3DModel UnitGltfModel;
        public PlayerSpellReaction SpellReaction;
        private readonly Dictionary<int, ModelMaterialSample> DicDarkenedSample;
        private BoardModelAnimation _BoardAnimation;
        public BoardModelAnimation BoardAnimation
        {
            get
            {
                if (UnitGltfModel == null)
                {
                    return null;
                }
                if (_BoardAnimation == null || _BoardAnimation.Model != UnitGltfModel)
                {
                    _BoardAnimation = new BoardModelAnimation(UnitGltfModel);
                }
                return _BoardAnimation;
            }
        }

        public SorcererStreetUnit()
        {
            Direction = DirectionDown;
            DicDarkenedSample = new Dictionary<int, ModelMaterialSample>();
        }

        public override int Width => 32;

        public override int Height => 32;

        public override bool IsActive => throw new System.NotImplementedException();

        public override bool[, ] ArrayMapSize
        {
            get
            {
                return new bool[, ]
                {
                    {
                        true
                    }
                };
            }
        }

        public void UpdatePlayerSpellReaction(GameTime gameTime)
        {
            if (SpellReaction != null)
            {
                SpellReaction.Update(gameTime);
                if (SpellReaction.IsComplete)
                {
                    SpellReaction = null;
                }
            }
        }

        public void SetCreatureBoardModel(Animated3DModel Model)
        {
            UnitGltfModel = Model;
            _BoardAnimation = null;

            if (Model != null)
            {
                _BoardAnimation = new BoardModelAnimation(Model);
                DicDarkenedSample.Clear();
                int MaterialCount = Model.GetMaterialNames().Count;
                for (int M = 0; M < MaterialCount; M++)
                {
                    DicDarkenedSample.Add(M, new ModelMaterialSample(DarkenedColor));
                }
            }
        }

        public void DrawDarkenedBoardModel(Matrix View, Matrix Projection, Matrix World, bool IsMirrored)
        {
            UnitGltfModel.SetMaterialSamples(DicDarkenedSample);
            DrawBoardModel(View, Projection, World, IsMirrored);
            UnitGltfModel.SetMaterialSamples(null);
        }

        public void DrawBoardModel(Matrix View, Matrix Projection, Matrix World, bool IsMirrored)
        {
            if (BoardAnimation != null)
            {
                BoardAnimation.ApplyPose();
                UnitGltfModel.AreBillboardsMirrored = IsMirrored;
            }

            SorcererStreetGltf.Draw(UnitGltfModel, View, Projection, World);
        }

        public override void Draw2DOnMap(CustomSpriteBatch g, Vector3 Position, int SizeX, int SizeY, Color UnitColor)
        {
            throw new System.NotImplementedException();
        }

        public override void DrawExtraOnMap(CustomSpriteBatch g, Vector3 PositionY, Color UnitColor)
        {
            throw new System.NotImplementedException();
        }

        public override void DrawOverlayOnMap(CustomSpriteBatch g, Vector3 Position)
        {
            throw new System.NotImplementedException();
        }

        public override void DrawTimeOfDayOverlayOnMap(CustomSpriteBatch g, Vector3 Position, int TimeOfDay)
        {
            throw new System.NotImplementedException();
        }

        public override void Draw3DOnMap(GraphicsDevice GraphicsDevice, Matrix View, Matrix Projection)
        {
            throw new NotImplementedException();
        }

        internal void KillUnit()
        {
            throw new NotImplementedException();
        }
    }
}
