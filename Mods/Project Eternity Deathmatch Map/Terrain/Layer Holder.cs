using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public class LayerHolderDeathmatch : LayerHolder
    {
        public List<MapLayer> ListLayer;

        private readonly DeathmatchMap Map;
        private readonly TileInformationPopupManager TileInformationManager;

        public LayerHolderDeathmatch(DeathmatchMap Map)
        {
            this.Map = Map;
            ListLayer = new List<MapLayer>();
            TileInformationManager = new TileInformationPopupManager(Map, this);
            TileInformationManager.Load(Map.Content);
        }

        public LayerHolderDeathmatch(DeathmatchMap Map, BinaryReader BR)
        {
            this.Map = Map;
            int LayerCount = BR.ReadInt32();
            ListLayer = new List<MapLayer>(LayerCount);

            for (int L = 0; L < LayerCount; ++L)
            {
                ListLayer.Add(new MapLayer(Map, BR, L));
            }

            if (Map.CameraType == "2D")
            {
                LayerHolderDrawable = new Map2DDrawable(Map, Map.LayerManager);
            }
            else
            {
                LayerHolderDrawable = new Map3DDrawable(Map, this, GameScreen.GraphicsDevice);
            }

            TileInformationManager = new TileInformationPopupManager(Map, this);
            TileInformationManager.Load(Map.Content);
        }

        public void CursorMoved()
        {
            LayerHolderDrawable.CursorMoved();

            foreach (DeathmatchMap PlatformMap in Map.ListPlatformMap)
            {
                PlatformMap.LayerManager.CursorMoved();
            }
        }

        public void UnitMoved(int PlayerIndex)
        {
            LayerHolderDrawable.UnitMoved(PlayerIndex);

            foreach (DeathmatchMap PlatformMap in Map.ListPlatformMap)
            {
                PlatformMap.LayerManager.UnitMoved(PlayerIndex);
            }
        }

        public void UnitKilled(int PlayerIndex)
        {
            LayerHolderDrawable.UnitKilled(PlayerIndex);

            foreach (DeathmatchMap PlatformMap in Map.ListPlatformMap)
            {
                PlatformMap.LayerManager.UnitKilled(PlayerIndex);
            }
        }

        public override BaseMapLayer this[int i]
        {
            get
            {
                return ListLayer[i];
            }
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(ListLayer.Count);
            foreach (MapLayer ActiveLayer in ListLayer)
            {
                ActiveLayer.Save(BW);
            }
        }

        public override void Update(GameTime gameTime)
        {
            foreach (MapLayer ActiveMapLayer in ListLayer)
            {
                ActiveMapLayer.Update(gameTime);
            }

            LayerHolderDrawable.Update(gameTime);
            TileInformationManager.Update(gameTime);

            if ((KeyboardHelper.KeyHold(Keys.LeftControl) || KeyboardHelper.KeyHold(Keys.RightControl)) && KeyboardHelper.KeyPressed(Keys.K))
            {
                LayerHolderDrawable = new Map3DDrawable(Map, this, GameScreen.GraphicsDevice);
            }
            if ((KeyboardHelper.KeyHold(Keys.LeftControl) || KeyboardHelper.KeyHold(Keys.RightControl)) && KeyboardHelper.KeyPressed(Keys.L))
            {
                //ListLayer[0].LayerGrid = new CubeMap3D(Map, 0, ListLayer[0], GameScreen.GraphicsDevice);
            }
            if ((KeyboardHelper.KeyHold(Keys.LeftControl) || KeyboardHelper.KeyHold(Keys.RightControl)) && KeyboardHelper.KeyPressed(Keys.O))
            {
                //ListLayer[0].LayerGrid = new SphericalMap3D(Map, 0, ListLayer[0], GameScreen.GraphicsDevice);
            }
            if ((KeyboardHelper.KeyHold(Keys.LeftControl) || KeyboardHelper.KeyHold(Keys.RightControl)) && KeyboardHelper.KeyPressed(Keys.U))
            {
                LayerHolderDrawable = new Map2DDrawable(Map, Map.LayerManager);
            }
        }

        public override void TogglePreview(bool UsePreview)
        {
            if (!UsePreview || Map.CameraType == "2D")
            {
                LayerHolderDrawable = new Map2DDrawable(Map, Map.LayerManager);
            }
            else
            {
                LayerHolderDrawable = new Map3DDrawable(Map, this, GameScreen.GraphicsDevice);
            }

            float aspectRatio = GameScreen.GraphicsDevice.Viewport.Width / (float)GameScreen.GraphicsDevice.Viewport.Height;

            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4,
                                                                    aspectRatio,
                                                                    1, Map3DDrawable.ViewDistance);

            foreach (MapLayer ActiveLayer in ListLayer)
            {
                foreach (InteractiveProp ActiveProp in ActiveLayer.ListProp)
                {
                    ActiveProp.Projection = Projection;
                }
            }
        }

        public override void AddDrawablePath(List<MovementAlgorithmTile> ListPoint)
        {
            LayerHolderDrawable.AddDrawablePath(ListPoint);

            foreach (DeathmatchMap PlatformMap in Map.ListPlatformMap)
            {
                PlatformMap.LayerManager.AddDrawablePath(ListPoint);
            }
        }

        public override void AddDrawablePoints(List<MovementAlgorithmTile> ListPoint, Color PointColor)
        {
            LayerHolderDrawable.AddDrawablePoints(ListPoint, PointColor);

            foreach (DeathmatchMap PlatformMap in Map.ListPlatformMap)
            {
                PlatformMap.LayerManager.AddDrawablePoints(ListPoint, PointColor);
            }
        }

        public override void AddDamageNumber(string Damage, Vector3 Position)
        {
            LayerHolderDrawable.AddDamageNumber(Damage, Position);
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            LayerHolderDrawable.BeginDraw(g);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            LayerHolderDrawable.Draw(g);
            TileInformationManager.Draw(g);
        }

        public override void EndDraw(CustomSpriteBatch g)
        {
            LayerHolderDrawable.EndDraw(g);
        }
    }
}
