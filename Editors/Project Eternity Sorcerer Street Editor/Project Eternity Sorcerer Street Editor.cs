using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Editor;
using ProjectEternity.Core.Scripts;
using ProjectEternity.Editors.MapEditor;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.Editors.SorcererStreetMapEditor
{
    public partial class ProjectEternitySorcererStreetEditor : ProjectEternityMapEditor
    {

        private static SorcererStreetBattleParams Params;
        private SorcererStreetMap ActiveSorcererStreetMap;
        class SorcererStreetMapHelper : IMapHelper
        {
            private SorcererStreetMap ActiveMap;

            public SorcererStreetMapHelper(SorcererStreetMap ActiveMap)
            {
                this.ActiveMap = ActiveMap;
            }

            public void InitMap()
            {
                ActiveMap.Load();
                ActiveMap.Init();
            }

            public List<IMapEditorTab> GetEditorTabs()
            {
                List<IMapEditorTab> ListTab = new List<IMapEditorTab>();

                ListTab.Add(new SorcererStreetTilesetTab());
                ListTab.Add(new EventPointsTab());
                ListTab.Add(new ScriptsTab());
                ListTab.Add(new LayerTab());
                ListTab.Add(new SorcererStreetAreasTab());
                ListTab.Add(new SorcererStreetLandValueTab(ActiveMap));
                ListTab.Add(new SorcererStreetCardShopTab(ActiveMap));
                ListTab.Add(new SorcererStreetSpecialSquareTab(ActiveMap));
                ListTab.Add(new SorcererStreetRoadTab(ActiveMap));
                ListTab.Add(new PropTab());
                ListTab.Add(new ZoneTab());

                return ListTab;
            }

            public ITileAttributes GetTileEditor()
            {
                return new SorcererStreetTileAttributes();
            }

            public Terrain GetTerrain(int GridX, int GridY, int LayerIndex)
            {
                return ActiveMap.LayerManager.ListLayer[LayerIndex].ArrayTerrain[GridX, GridY];
            }

            public DrawableTile GetTile(int GridX, int GridY, int LayerIndex)
            {
                return ActiveMap.LayerManager.ListLayer[LayerIndex].ArrayTile[GridX, GridY];
            }

            public void ResizeTerrain(int NewWidth, int NewHeight, Terrain TerrainPreset, DrawableTile TilePreset)
            {
                for (int L = 0; L < GetLayerCount(); ++L)
                {
                    //Init the MapTiles.
                    TerrainSorcererStreet[,] ArrayTerrain = new TerrainSorcererStreet[NewWidth, NewHeight];
                    DrawableTile[,] ArrayTile2D = new DrawableTile[NewWidth, NewHeight];
                    for (int X = 0; X < NewWidth; X++)
                    {
                        for (int Y = 0; Y < NewHeight; Y++)
                        {
                            if (X < ActiveMap.MapSize.X && Y < ActiveMap.MapSize.Y)
                            {
                                ArrayTerrain[X, Y] = ActiveMap.LayerManager.ListLayer[L].ArrayTerrain[X, Y];
                                ArrayTile2D[X, Y] = ActiveMap.LayerManager.ListLayer[L].ArrayTile[X, Y];
                            }
                            else
                            {
                                if (ActiveMap.ListTilesetPreset.Count > 0)
                                {
                                    TerrainSorcererStreet NewTerrain = new TerrainSorcererStreet(TerrainPreset, new Point(X, Y), L);
                                    DrawableTile NewTile = new DrawableTile(TilePreset);
                                    NewTerrain.Owner = ActiveMap;
                                    NewTerrain.WorldPosition = new Vector3(X * ActiveMap.TileSize.X, Y * ActiveMap.TileSize.Y, (L + NewTerrain.Height) * ActiveMap.LayerHeight);

                                    ArrayTerrain[X, Y] = NewTerrain;
                                    ArrayTile2D[X, Y] = NewTile;
                                }
                                else
                                {
                                    ArrayTerrain[X, Y] = new TerrainSorcererStreet(X, Y, ActiveMap.TileSize.X, ActiveMap.TileSize.Y, L, ActiveMap.LayerHeight, ActiveMap.LayerManager.ListLayer[L].Depth);
                                    ArrayTile2D[X, Y] = ActiveMap.LayerManager.ListLayer[L].ArrayTile[X, Y];
                                }
                            }
                        }
                    }

                    ActiveMap.LayerManager.ListLayer[L].ArrayTerrain = ArrayTerrain;
                    ActiveMap.LayerManager.ListLayer[L].ArrayTile = ArrayTile2D;
                }

                ActiveMap.MapSize = new Point(NewWidth, NewHeight);
            }

            public void ReplaceTile(int GridX, int GridY, DrawableTile TilePreset, Terrain TerrainPreset, int LayerIndex, bool ConsiderSubLayers, bool IsAutotile)
            {
                bool UpdateTerrain = true;
                DrawableTile NewTile = new DrawableTile(TilePreset);

                MapLayer ActiveLayer;

                if (ConsiderSubLayers)
                {
                    ActiveLayer = GetRealLayer(LayerIndex);
                }
                else
                {
                    ActiveLayer = ActiveMap.LayerManager.ListLayer[LayerIndex];
                }

                if (IsAutotile)
                {
                    ActiveMap.ListTilesetPreset[TilePreset.TilesetIndex].UpdateAutotTile(TilePreset, GridX, GridY, ActiveMap.TileSize.X, ActiveMap.TileSize.Y, ActiveLayer.ArrayTile, ActiveLayer.ArrayTerrain, ActiveMap.ListTilesetPreset);
                }
                else
                {
                    ActiveLayer.ArrayTile[GridX, GridY] = NewTile;
                }

                if (UpdateTerrain)
                {
                    TerrainSorcererStreet PaintedTerrain = ActiveLayer.ArrayTerrain[GridX, GridY];
                    PaintedTerrain.TerrainTypeIndex = TerrainPreset.TerrainTypeIndex;
                    UpdateTerrainArea(PaintedTerrain);
                }

                ActiveMap.Reset();
            }

            private void UpdateTerrainArea(TerrainSorcererStreet PaintedTerrain)
            {
                Area TerrainArea = ActiveMap.GetTerrainArea(PaintedTerrain);
                if (ActiveMap.TerrainHolder.ListTerrainType[PaintedTerrain.TerrainTypeIndex] == TerrainSorcererStreet.NotAssigned)
                {
                    if (TerrainArea != null)
                    {
                        TerrainArea.ListTerrainInArea.Remove(PaintedTerrain);
                    }

                    return;
                }

                if (TerrainArea == null)
                {
                    ActiveMap.ListArea[0].ListTerrainInArea.Add(PaintedTerrain);
                }
            }

            public void RemoveTileset(int TilesetIndex)
            {
                ActiveMap.ListTileSet.RemoveAt(TilesetIndex);
                ActiveMap.ListTilesetPreset.RemoveAt(TilesetIndex);

                foreach (MapLayer ActiveLayer in ActiveMap.LayerManager.ListLayer)
                {
                    ActiveLayer.RemoveTileset(TilesetIndex);
                }
            }

            public void ReplaceDestructibleTileset(int GridX, int GridY, int LayerIndex, DrawableTile TilePreset, Terrain TerrainPreset, DestructibleTilesetPreset Preset)
            {
            }

            private MapLayer GetRealLayer(int LayerIndex)
            {
                int RealIndex = 0;

                for (int L = 0; L < ActiveMap.LayerManager.ListLayer.Count; ++L)
                {
                    if (LayerIndex == RealIndex)
                    {
                        return ActiveMap.LayerManager.ListLayer[L];
                    }

                    ++RealIndex;

                    for (int S = 0; S < ActiveMap.LayerManager.ListLayer[L].ListSubLayer.Count; ++S)
                    {
                        if (LayerIndex == RealIndex)
                        {
                            return ActiveMap.LayerManager.ListLayer[L].ListSubLayer[S];
                        }

                        ++RealIndex;
                    }
                }
                return null;
            }

            public BaseMapLayer CreateNewLayer(Terrain TerrainPreset, DrawableTile TilePreset)
            {
                MapLayer NewLayer = new MapLayer(ActiveMap, ActiveMap.LayerManager.ListLayer.Count);

                TerrainSorcererStreet[,] ArrayTerrain = new TerrainSorcererStreet[ActiveMap.MapSize.X, ActiveMap.MapSize.Y];
                DrawableTile[,] ArrayTile2D = new DrawableTile[ActiveMap.MapSize.X, ActiveMap.MapSize.Y];

                for (int X = 0; X < ActiveMap.MapSize.X; X++)
                {
                    for (int Y = 0; Y < ActiveMap.MapSize.Y; Y++)
                    {
                        TerrainSorcererStreet NewTerrain = NewLayer.ArrayTerrain[X, Y];
                        DrawableTile NewTile = new DrawableTile(TilePreset);
                        NewTerrain.WorldPosition = new Vector3(X * ActiveMap.TileSize.X, Y * ActiveMap.TileSize.Y, (ActiveMap.LayerManager.ListLayer.Count - 1 + NewTerrain.Height) * ActiveMap.LayerHeight);

                        ArrayTerrain[X, Y] = NewTerrain;
                        ArrayTile2D[X, Y] = NewTile;
                    }
                }

                NewLayer.ArrayTerrain = ArrayTerrain;
                NewLayer.ArrayTile = ArrayTile2D;

                ActiveMap.LayerManager.ListLayer.Add(NewLayer);
                ActiveMap.Reset();

                return NewLayer;
            }

            public ISubMapLayer CreateNewSubLayer(BaseMapLayer ParentLayer)
            {
                MapLayer RealParent = (MapLayer)ParentLayer;
                SubMapLayer NewLayer = new SubMapLayer(ActiveMap, ActiveMap.LayerManager.ListLayer.IndexOf(RealParent));
                RealParent.ListSubLayer.Add(NewLayer);
                return NewLayer;
            }

            public void RemoveLayer(int Index)
            {
                ActiveMap.LayerManager.ListLayer.RemoveAt(Index);
            }

            public void RemoveSubLayer(BaseMapLayer ParentLayer, ISubMapLayer SubLayer)
            {
                ((MapLayer)ParentLayer).ListSubLayer.Remove((SubMapLayer)SubLayer);
            }

            public void EditLayer(int Index)
            {
                MapLayer NewMapLayer = GetRealLayer(Index);

                ExtraLayerAttributes NewForm = new ExtraLayerAttributes(NewMapLayer.StartupDelay, NewMapLayer.ToggleDelayOn, NewMapLayer.ToggleDelayOff, NewMapLayer.Depth);

                if (NewForm.ShowDialog() == DialogResult.OK)
                {
                    NewMapLayer.StartupDelay = (int)NewForm.txtAnimationStartupDelay.Value;
                    NewMapLayer.ToggleDelayOn = (int)NewForm.txtAnimationToggleDelayOn.Value;
                    NewMapLayer.ToggleDelayOff = (int)NewForm.txtAnimationToggleDelayOff.Value;
                    NewMapLayer.Depth = (float)NewForm.txtDepth.Value;
                }
            }

            public int GetLayerCount()
            {
                return ActiveMap.LayerManager.ListLayer.Count;
            }

            public List<BaseMapLayer> GetLayersAndSubLayers()
            {
                List<BaseMapLayer> ListLayers = new List<BaseMapLayer>();

                foreach (MapLayer ActiveMapLayer in ActiveMap.LayerManager.ListLayer)
                {
                    ListLayers.Add(ActiveMapLayer);
                    foreach (SubMapLayer ActiveSubMapLayer in ActiveMapLayer.ListSubLayer)
                    {
                        ListLayers.Add(ActiveSubMapLayer);
                    }
                }

                return ListLayers;
            }

            public MapZone CreateNewZone(ZoneShape.ZoneShapeTypes ZoneType)
            {
                return new MapZoneSorcererStreet(ActiveMap, ZoneType);
            }

            public TilesetPreset LoadTilesetPreset(string Folder, string TilesetName, int TilesetIndex)
            {
                FileStream FS = new FileStream("Content/" + Folder + "/" + TilesetName + ".pet", FileMode.Open, FileAccess.Read);
                BinaryReader BR = new BinaryReader(FS, Encoding.Unicode);
                BR.BaseStream.Seek(0, SeekOrigin.Begin);

                int TileSizeX = BR.ReadInt32();
                int TileSizeY = BR.ReadInt32();

                TilesetPreset NewTilesetPreset = new TilesetPreset(BR, TileSizeX, TileSizeY, TilesetIndex);

                BR.Close();
                FS.Close();

                ActiveMap.ListTilesetPreset.Add(NewTilesetPreset);

                return NewTilesetPreset;
            }

            public DestructibleTilesetPreset LoadDestructibleTilesetPreset(string Folder, string TilesetName, int TilesetIndex)
            {
                FileStream FS = new FileStream("Content/" + Folder + "/" + TilesetName + ".pet", FileMode.Open, FileAccess.Read);
                BinaryReader BR = new BinaryReader(FS, Encoding.Unicode);
                BR.BaseStream.Seek(0, SeekOrigin.Begin);

                int TileSizeX = BR.ReadInt32();
                int TileSizeY = BR.ReadInt32();

                DestructibleTilesetPreset NewTilesetPreset = new DestructibleTilesetPreset(BR, TileSizeX, TileSizeY, TilesetIndex);

                BR.Close();
                FS.Close();

                ActiveMap.ListTemporaryTilesetPreset.Add(NewTilesetPreset);

                return NewTilesetPreset;
            }

            public TilesetPreset CreateTilesetPresetFromSprite(string TilesetName, int TilesetWidth, int TilesetHeight, int TileSizeX, int TileSizeY, int TilesetIndex)
            {
                return new SorcererStreetTilesetPreset(TilesetName, TilesetWidth, TilesetHeight, TileSizeX, TileSizeY, TilesetIndex);
            }
        }

        public ProjectEternitySorcererStreetEditor()
            : base()
        {
            InitializeComponent();
            if (Params == null)
            {
                Params = new SorcererStreetBattleParams(new SorcererStreetBattleContext());
            }

        }

        public ProjectEternitySorcererStreetEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                FileStream fs = File.Create(FilePath);
                fs.Close();
                SorcererStreetMap NewMap = new SorcererStreetMap(FilePath, new GameModeInfo(), ProjectEternitySorcererStreetEditor.Params);
                BattleMapViewer.ActiveMap = NewMap;
                NewMap.LayerManager.ListLayer.Add(new MapLayer(NewMap, 0));
                NewMap.ListArea.Add(new Area("Center Area"));

                SaveItem(FilePath, FilePath);
            }

            LoadMap(FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathMaps, EditorHelper.GUIRootPathSorcererStreetMaps }, "Sorcerer Street/Maps/", new string[] { ".pem" }, typeof(ProjectEternitySorcererStreetEditor))
            };

            return Info;
        }

        private void LoadMap(string Path)
        {
            string MapLogicName = FilePath.Substring(0, FilePath.Length - 4).Substring(29);

            BattleMapViewer.Preload();
            SorcererStreetMap ActiveMap = new SorcererStreetMap(MapLogicName, new GameModeInfo(), ProjectEternitySorcererStreetEditor.Params);
            ActiveSorcererStreetMap = ActiveMap;
            Helper = new SorcererStreetMapHelper(ActiveMap);
            InitMap(ActiveMap);

            this.Text = BattleMapViewer.ActiveMap.MapName + " - Project Eternity Sorcerer Street Map Editor";
        }

        private void tsmImportBoard_Click(object sender, EventArgs e)
        {
            using OpenFileDialog ImageDialog = new OpenFileDialog
            {
                Title = "Decompressed executable image",
                Filter = "Executable image (*.bin)|*.bin|All files (*.*)|*.*",
            };
            if (ImageDialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            BoardTableImporter Importer = new BoardTableImporter(ImageDialog.FileName);
            using BoardImportDialog BoardDialog = new BoardImportDialog(Importer.ListBoardName);
            if (BoardDialog.ShowDialog(this) != DialogResult.OK || BoardDialog.GetSelectedBoardIndex() < 0)
            {
                return;
            }

            int BoardIndex = BoardDialog.GetSelectedBoardIndex();
            Importer.ImportBoard(BoardIndex, ActiveSorcererStreetMap);
            ActiveSorcererStreetMap.LayerManager.UpdateTileLighting();
            ActiveSorcererStreetMap.Reset();
            BattleMapViewer.RefreshScrollbars();

            foreach (MapScript ImportedScript in ActiveSorcererStreetMap.ListMapScript)
            {
                BattleMapViewer.ScriptHelper.InitScript(ImportedScript);
            }

            int UnsupportedSquareCount = Importer.GetUnsupportedSquareCount(BoardIndex);
            if (UnsupportedSquareCount > 0)
            {
                MessageBox.Show(this, UnsupportedSquareCount + " squares have a type the game does not have yet and were left unassigned.", "Import Board", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        protected override MapStatistics OpenMapProperties()
        {
            return new SorcererStreetMapStatistics((SorcererStreetMap)ActiveMap);
        }

        protected override void ApplyMapPropertiesChanges(MapStatistics MS)
        {
            SorcererStreetMapStatistics PropertiesEditor = (SorcererStreetMapStatistics)MS;
            base.ApplyMapPropertiesChanges(MS);

            SorcererStreetMap ActiveSorcererStreetMap = (SorcererStreetMap)ActiveMap;
            ActiveSorcererStreetMap.MagicAtStart = (int)PropertiesEditor.txtMagicAtStart.Value;
            ActiveSorcererStreetMap.MagicGainPerLap = (int)PropertiesEditor.txtMagicPerLap.Value;
            ActiveSorcererStreetMap.TowerMagicGain = (int)PropertiesEditor.txtMagicPerTower.Value;
            ActiveSorcererStreetMap.MagicGoal = (int)PropertiesEditor.txtMagicGoal.Value;
            ActiveSorcererStreetMap.LowestDieRoll = (int)PropertiesEditor.txtLowestDieRoll.Value;
            ActiveSorcererStreetMap.HighestDieRoll = (int)PropertiesEditor.txtHighestDieRoll.Value;
            ActiveSorcererStreetMap.CardSeries = PropertiesEditor.cbCardSeries.Text;
            ActiveSorcererStreetMap.Lighting = PropertiesEditor.Lighting;
            ActiveSorcererStreetMap.UpdateModelLighting();
            ActiveSorcererStreetMap.LayerManager.UpdateTileLighting();
            ActiveSorcererStreetMap.SetBoardCamera();
        }
    }
}
