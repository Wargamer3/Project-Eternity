using System;
using System.IO;
using System.ComponentModel;
#if !WINDOWS_UAP
using System.Drawing.Design;
using System.Collections.Generic;
using System.Windows.Forms.Design;
#endif
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
#if !WINDOWS_UAP
using ProjectEternity.Core.Editor;
#endif
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BattleMapScreen
{
    public class PlatformSpawner : InteractiveProp
    {
#if !WINDOWS_UAP
        public class MapSelector : UITypeEditor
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
                    List<string> Items = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathMaps);
                    if (Items != null)
                    {
                        value = Items[0].Substring(0, Items[0].Length - 4).Substring(13);
                    }
                }
                return value;
            }
        }
#endif

        private readonly BattleMap Map;

        private BattleMapPlatform Platform;
        private BattleMap PlatformMap;

        private string _MapPath;

        public PlatformSpawner(BattleMap Map)
            : base("Platform", PropCategories.Interactive, new bool[,] { { true } }, false)
        {
            this.Map = Map;

            _MapPath = string.Empty;
            Platform = new BattleMapPlatform();
        }

        public override void LoadPreset(ContentManager Content)
        {
        }

        public override void Unload()
        {
            if (Unit3D != null)
            {
                Unit3D.Unload();
            }

            if (PlatformMap != null)
            {
                //The platform's map is not one of the game's screens, so nothing else unloads it.
                PlatformMap.Content.Unload();
                PlatformMap.Unload();
            }
        }

        public override void DoLoad(BinaryReader BR)
        {
            _MapPath = BR.ReadString();
            float Yaw = BR.ReadSingle();
            float Pitch = BR.ReadSingle();
            float Roll = BR.ReadSingle();

            LoadPlatformMap();

            Platform.Yaw = Yaw;
            Platform.Pitch = Pitch;
            Platform.Roll = Roll;

            Map.AddPlatform(Platform);
        }

        private void LoadPlatformMap()
        {
            if (BattleMap.DicBattmeMapType.Count == 0)
            {
                BattleMap.LoadMapTypes();
            }

            string MapType = _MapPath.Split(new string[] { "/" }, StringSplitOptions.RemoveEmptyEntries)[0];
            BattleMap NewMap = BattleMap.DicBattmeMapType[MapType].GetNewMap(Map.GetAvailableGameModes()[Map.GameRule.Name].Copy(), "Platform " + Map.ListPlatform.Count + 1);

            NewMap.BattleMapPath = _MapPath.Remove(0, MapType.Length + 1);
            NewMap.ListGameScreen = Map.ListGameScreen;

            //The map knows it is a platform before Load and Init, so a map type can leave the sounds and the game to its parent.
            NewMap.IsAPlatform = true;
            NewMap.Load();
            Platform.SetMap(NewMap, Map);
            NewMap.Init();
            NewMap.TogglePreview(true);
            NewMap.IsEditor = Map.IsEditor;
            Platform.Position = Position;
            PlatformMap = NewMap;
        }

        public override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MapPath);
            BW.Write(Yaw);
            BW.Write(Pitch);
            BW.Write(Roll);
        }

        public override void Update(GameTime gameTime)
        {
            if (PlatformMap == null)
            {
                return;
            }

            /*Rotation += (float)gameTime.ElapsedGameTime.TotalSeconds * 10;
            Platform.Yaw = MathHelper.ToRadians(Rotation);

            float CenterX = Map.MapSize.X * Map.TileSize.X / 2;
            float CenterY = Map.MapSize.Y * Map.TileSize.Y / 2;
            float LengthX = CenterX * (float)Math.Sin(Platform.Yaw);
            float LengthY = CenterY * (float)Math.Cos(Platform.Yaw);

            Platform.Position = new Vector3(CenterX + LengthX, 32, CenterY + LengthY);*/
            Platform.Position = new Vector3(Position.X, Position.Z, Position.Y);
            Platform.UpdateWorld();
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
            float PosX = Position.X - Map.Camera2DPosition.X;
            float PosY = Position.Y - Map.Camera2DPosition.Y;
            g.Draw(GameScreen.sprPixel, new Rectangle((int)PosX, (int)PosY, 32, 32), Color.Red);
        }

        public override void Draw3D(GraphicsDevice GraphicsDevice, Matrix View, CustomSpriteBatch g)
        {
        }

        protected override InteractiveProp Copy()
        {
            PlatformSpawner NewProp = new PlatformSpawner(Map);

            NewProp.Unit3D = new UnitMap3D(GameScreen.GraphicsDevice, Map.Content.Load<Effect>("Shaders/Billboard 3D"), GameScreen.sprPixel, 1, 0f);

            return NewProp;
        }

#if !WINDOWS_UAP
        [Editor(typeof(MapSelector), typeof(UITypeEditor))]
#endif
        [CategoryAttribute("Platform"),
        DescriptionAttribute("The Weapon path."),
        DefaultValueAttribute(0)]
        public string MapPath
        {
            get
            {
                return _MapPath;
            }
            set
            {
                _MapPath = value;
                LoadPlatformMap();
            }
        }

        [CategoryAttribute("Platform"),
        DescriptionAttribute("The platform yaw."),
        DefaultValueAttribute(0)]
        public float Yaw
        {
            get
            {
                return MathHelper.ToDegrees(Platform.Yaw);
            }
            set
            {
                Platform.Yaw = MathHelper.ToRadians(value);
            }
        }

        [CategoryAttribute("Platform"),
        DescriptionAttribute("The platform pitch."),
        DefaultValueAttribute(0)]
        public float Pitch
        {
            get
            {
                return MathHelper.ToDegrees(Platform.Pitch);
            }
            set
            {
                Platform.Pitch = MathHelper.ToRadians(value);
            }
        }

        [CategoryAttribute("Platform"),
        DescriptionAttribute("The platform roll."),
        DefaultValueAttribute(0)]
        public float Roll
        {
            get
            {
                return MathHelper.ToDegrees(Platform.Roll);
            }
            set
            {
                Platform.Roll = MathHelper.ToRadians(value);
            }
        }
    }
}
