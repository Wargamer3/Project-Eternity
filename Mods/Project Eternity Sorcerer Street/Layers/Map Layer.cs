using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class MapLayer : BaseMapLayer
    {
        public List<SubMapLayer> ListSubLayer;
        private float _Depth;

        public TerrainSorcererStreet[,] ArrayTerrain;//Array of every tile on the map.

        public readonly List<CardShopStock> ListCardShopStock;
        public readonly List<SpellCircleStock> ListSpellCircleStock;
        public readonly List<PathSwitchExits> ListPathSwitchExits;

        public bool IsVisible;
        private int ToggleTimer;
        private SorcererStreetMap Map;
        public float Depth
        {
            get
            {
                return _Depth;
            }

            set
            {
                _Depth = value;
            }
        }

        public MapLayer(SorcererStreetMap Map, int LayerIndex)
        {
            this.Map = Map;

            ListCampaignSpawns = new List<EventPoint>();
            ListMultiplayerSpawns = new List<EventPoint>();
            ListMapSwitchPoint = new List<MapSwitchPoint>();
            ListTeleportPoint = new List<TeleportPoint>();

            ListSubLayer = new List<SubMapLayer>();
            ListCardShopStock = new List<CardShopStock>();
            ListSpellCircleStock = new List<SpellCircleStock>();
            ListPathSwitchExits = new List<PathSwitchExits>();
            ListProp = new List<InteractiveProp>();
            ListHoldableItem = new List<Core.Units.HoldableItem>();
            ListAttackPickup = new List<Core.Attacks.TemporaryAttackPickup>();
            IsVisible = true;

            //Tiles
            ArrayTerrain = new TerrainSorcererStreet[Map.MapSize.X, Map.MapSize.Y];
            for (int Y = 0; Y < Map.MapSize.Y; Y++)
            {
                for (int X = 0; X < Map.MapSize.X; X++)
                {
                    ArrayTerrain[X, Y] = new TerrainSorcererStreet(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, _Depth);
                    ArrayTerrain[X, Y].Owner = Map;
                    ArrayTerrain[X, Y].WorldPosition.Z = (ArrayTerrain[X, Y].Height + LayerIndex) * Map.LayerHeight;
                }
            }

            ArrayTile = new DrawableTile[Map.MapSize.X, Map.MapSize.Y];

            for (int X = Map.MapSize.X - 1; X >= 0; --X)
            {
                for (int Y = Map.MapSize.Y - 1; Y >= 0; --Y)
                {
                    ArrayTile[X, Y] = new DrawableTile(new Rectangle(0, 0, Map.TileSize.X, Map.TileSize.Y), 0);
                }
            }
        }

        public MapLayer(SorcererStreetMap Map, BinaryReader BR, int LayerIndex)
        {
            this.Map = Map;

            ListCampaignSpawns = new List<EventPoint>();
            ListMultiplayerSpawns = new List<EventPoint>();
            ListMapSwitchPoint = new List<MapSwitchPoint>();
            ListTeleportPoint = new List<TeleportPoint>();

            ListSubLayer = new List<SubMapLayer>();
            ListCardShopStock = new List<CardShopStock>();
            ListSpellCircleStock = new List<SpellCircleStock>();
            ListPathSwitchExits = new List<PathSwitchExits>();
            ListProp = new List<InteractiveProp>();
            ListHoldableItem = new List<Core.Units.HoldableItem>();
            ListAttackPickup = new List<Core.Attacks.TemporaryAttackPickup>();

            StartupDelay = BR.ReadInt32();
            ToggleDelayOn = BR.ReadInt32();
            ToggleDelayOff = BR.ReadInt32();
            _Depth = BR.ReadSingle();

            if (StartupDelay == 0)
            {
                IsVisible = true;
                ToggleTimer = ToggleDelayOn;
            }
            else
            {
                IsVisible = false;
                ToggleTimer = StartupDelay;
            }

            ArrayTerrain = new TerrainSorcererStreet[Map.MapSize.X, Map.MapSize.Y];
            for (int Y = 0; Y < Map.MapSize.Y; Y++)
            {
                for (int X = 0; X < Map.MapSize.X; X++)
                {
                    byte TerrainTypeIndex = BR.ReadByte();
                    float Height = BR.ReadSingle();
                    int BaseValue = BR.ReadInt32();

                    switch (Map.TerrainHolder.ListTerrainType[TerrainTypeIndex])
                    {
                        case TerrainSorcererStreet.Castle:
                            ArrayTerrain[X, Y] = new CastleTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex);
                            Map.HasCastle = true;
                            break;

                        case TerrainSorcererStreet.FireElement:
                        case TerrainSorcererStreet.WaterElement:
                        case TerrainSorcererStreet.EarthElement:
                        case TerrainSorcererStreet.AirElement:
                        case TerrainSorcererStreet.NeutralElement:
                        case TerrainSorcererStreet.MorphElement:
                        case TerrainSorcererStreet.MultiElement:
                            ArrayTerrain[X, Y] = new ElementalTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex);
                            break;

                        case TerrainSorcererStreet.EastTower:
                            ArrayTerrain[X, Y] = new TowerTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex);
                            Map.AddCheckpoint(SorcererStreetMap.Checkpoints.East);
                            break;

                        case TerrainSorcererStreet.WestTower:
                            ArrayTerrain[X, Y] = new TowerTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex);
                            Map.AddCheckpoint(SorcererStreetMap.Checkpoints.West);
                            break;

                        case TerrainSorcererStreet.SouthTower:
                            ArrayTerrain[X, Y] = new TowerTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex);
                            Map.AddCheckpoint(SorcererStreetMap.Checkpoints.South);
                            break;

                        case TerrainSorcererStreet.NorthTower:
                            ArrayTerrain[X, Y] = new TowerTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex);
                            Map.AddCheckpoint(SorcererStreetMap.Checkpoints.North);
                            break;

                        case TerrainSorcererStreet.Temple:
                        case TerrainSorcererStreet.GemStore:
                            bool AllowsTheft = Map.TerrainHolder.ListTerrainType[TerrainTypeIndex] == TerrainSorcererStreet.GemStore;
                            ArrayTerrain[X, Y] = new TempleTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex, AllowsTheft);
                            break;

                        case TerrainSorcererStreet.FortuneTeller:
                            ArrayTerrain[X, Y] = new FortuneTellerTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex);
                            break;

                        case TerrainSorcererStreet.Fountain:
                            ArrayTerrain[X, Y] = new FountainTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex);
                            break;

                        case TerrainSorcererStreet.CardShop:
                            CardShopStock LoadedStock = new CardShopStock(X, Y, BR);
                            ListCardShopStock.Add(LoadedStock);
                            ArrayTerrain[X, Y] = new CardShopTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex, LoadedStock);
                            break;

                        case TerrainSorcererStreet.SpellCircle:
                            SpellCircleStock LoadedSpellStock = new SpellCircleStock(X, Y, BR);
                            ListSpellCircleStock.Add(LoadedSpellStock);
                            ArrayTerrain[X, Y] = new SpellCircleTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex, LoadedSpellStock);
                            break;

                        case TerrainSorcererStreet.PathSwitch:
                            PathSwitchExits LoadedExits = new PathSwitchExits(X, Y, BR);
                            ListPathSwitchExits.Add(LoadedExits);
                            ArrayTerrain[X, Y] = new PathSwitchTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex, LoadedExits);
                            Map.HasPathSwitch = true;
                            break;

                        case TerrainSorcererStreet.MagicTrap:
                            ArrayTerrain[X, Y] = new MagicTrapTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex);
                            break;

                        case TerrainSorcererStreet.SiegeTower:
                            ArrayTerrain[X, Y] = new SiegeTowerTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex);
                            break;

                        case TerrainSorcererStreet.Warp:
                        case TerrainSorcererStreet.ForcedWarpCircle:
                            bool WarpWhilePassing = Map.TerrainHolder.ListTerrainType[TerrainTypeIndex] == TerrainSorcererStreet.ForcedWarpCircle;
                            ArrayTerrain[X, Y] = new WarpCircleTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex, WarpWhilePassing);
                            break;

                        case TerrainSorcererStreet.Bridge:
                            ArrayTerrain[X, Y] = new BridgeTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex);
                            break;

                        case TerrainSorcererStreet.MapChangeSwitch:
                            ArrayTerrain[X, Y] = new MapChangeSwitchTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex);
                            break;

                        case TerrainSorcererStreet.Shrine:
                        case TerrainSorcererStreet.LightShrine:
                        case TerrainSorcererStreet.DarkShrine:
                            ArrayTerrain[X, Y] = new ShrineTerrain(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex);
                            break;

                        default:
                            ArrayTerrain[X, Y] = new TerrainSorcererStreet(X, Y, Map.TileSize.X, Map.TileSize.Y, LayerIndex, Map.LayerHeight, Depth, TerrainTypeIndex);
                            break;
                    }

                    ArrayTerrain[X, Y].Owner = Map;
                    ArrayTerrain[X, Y].Height = Height;
                    ArrayTerrain[X, Y].BaseValue = BaseValue;
                    ArrayTerrain[X, Y].WorldPosition.Z = (ArrayTerrain[X, Y].Height + LayerIndex) * Map.LayerHeight;
                }
            }

            ArrayTile = new DrawableTile[Map.MapSize.X, Map.MapSize.Y];
            for (int X = Map.MapSize.X - 1; X >= 0; --X)
            {
                for (int Y = Map.MapSize.Y - 1; Y >= 0; --Y)
                {
                    ArrayTile[X, Y] = new DrawableTile(BR, Map.TileSize.X, Map.TileSize.Y);
                }
            }

            int ListSubLayerCount = BR.ReadInt32();
            ListSubLayer = new List<SubMapLayer>(ListSubLayerCount);
            for (int L = 0; L < ListSubLayerCount; L++)
            {
                ListSubLayer.Add(new SubMapLayer(Map, BR, LayerIndex));
            }

            int ListSingleplayerSpawnsCount = BR.ReadInt32();
            ListCampaignSpawns = new List<EventPoint>(ListSingleplayerSpawnsCount);

            for (int S = 0; S < ListSingleplayerSpawnsCount; S++)
            {
                EventPoint NewPoint = new EventPoint(BR);
                NewPoint.ColorRed = Color.Blue.R;
                NewPoint.ColorGreen = Color.Blue.G;
                NewPoint.ColorBlue = Color.Blue.B;

                ListCampaignSpawns.Add(NewPoint);
            }

            int ListMultiplayerSpawnsCount = BR.ReadInt32();
            ListMultiplayerSpawns = new List<EventPoint>(ListMultiplayerSpawnsCount);

            for (int S = 0; S < ListMultiplayerSpawnsCount; S++)
            {
                EventPoint NewPoint = new EventPoint(BR);
                int ColorIndex = Convert.ToInt32(NewPoint.Tag) - 1;
                /*NewPoint.ColorRed = Map.ListMultiplayerColor[ColorIndex].R;
                NewPoint.ColorGreen = Map.ListMultiplayerColor[ColorIndex].G;
                NewPoint.ColorBlue = Map.ListMultiplayerColor[ColorIndex].B;*/
                ListMultiplayerSpawns.Add(NewPoint);
            }

            int ListMapSwitchPointCount = BR.ReadInt32();
            ListMapSwitchPoint = new List<MapSwitchPoint>(ListMapSwitchPointCount);

            for (int S = 0; S < ListMapSwitchPointCount; S++)
            {
                MapSwitchPoint NewMapSwitchPoint = new MapSwitchPoint(BR);
                ListMapSwitchPoint.Add(NewMapSwitchPoint);
                string SwitchMapType = NewMapSwitchPoint.SwitchMapPath.Split(new string[] { "/" }, StringSplitOptions.None)[0];
                if (BattleMap.DicBattmeMapType.Count > 0 && !string.IsNullOrEmpty(NewMapSwitchPoint.SwitchMapPath)
                    && Map.ListSubMap.Find(x => x.BattleMapPath == NewMapSwitchPoint.SwitchMapPath) == null)
                {
                    string ActiveGameModeName = BR.ReadString();
                    GameModeInfo GameInfo = BattleMap.DicBattmeMapType[SwitchMapType].GetAvailableGameModes()[ActiveGameModeName];
                    GameInfo.Load(BR);
                    SorcererStreetMap NewMap = (SorcererStreetMap)BattleMap.DicBattmeMapType[SwitchMapType].GetNewMap(GameInfo, string.Empty);
                    NewMap.BattleMapPath = NewMapSwitchPoint.SwitchMapPath.Substring(SwitchMapType.Length + 1);
                    NewMap.ListGameScreen = Map.ListGameScreen;
                    NewMap.ListSubMap = Map.ListSubMap;
                    NewMap.Load();
                }
            }

            int ListTeleportPointCount = BR.ReadInt32();
            ListTeleportPoint = new List<TeleportPoint>(ListTeleportPointCount);

            for (int S = 0; S < ListTeleportPointCount; S++)
            {
                TeleportPoint NewTeleportPoint = new TeleportPoint(BR);
                ListTeleportPoint.Add(NewTeleportPoint);
            }

            int ListPropCount = BR.ReadInt32();
            ListProp = new List<InteractiveProp>(ListPropCount);
            for (int L = 0; L < ListPropCount; L++)
            {
                ListProp.Add(Map.DicInteractiveProp[BR.ReadString()].LoadCopy(BR, LayerIndex));
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(StartupDelay);
            BW.Write(ToggleDelayOn);
            BW.Write(ToggleDelayOff);
            BW.Write(Depth);

            for (int Y = 0; Y < Map.MapSize.Y; Y++)
            {
                for (int X = 0; X < Map.MapSize.X; X++)
                {
                    ArrayTerrain[X, Y].Save(BW);
                    BW.Write(ArrayTerrain[X, Y].BaseValue);
                    switch (Map.TerrainHolder.ListTerrainType[ArrayTerrain[X, Y].TerrainTypeIndex])
                    {
                        case TerrainSorcererStreet.CardShop:
                            GetCardShopStock(X, Y).Save(BW);
                            break;

                        case TerrainSorcererStreet.SpellCircle:
                            GetSpellCircleStock(X, Y).Save(BW);
                            break;

                        case TerrainSorcererStreet.PathSwitch:
                            GetPathSwitchExits(X, Y).Save(BW);
                            break;
                    }
                }
            }

            for (int X = Map.MapSize.X - 1; X >= 0; --X)
            {
                for (int Y = Map.MapSize.Y - 1; Y >= 0; --Y)
                {
                    ArrayTile[X, Y].Save(BW);
                }
            }

            BW.Write(ListSubLayer.Count);
            for (int L = 0; L < ListSubLayer.Count; L++)
            {
                ListSubLayer[L].Save(BW);
            }

            BW.Write(ListCampaignSpawns.Count);
            for (int S = 0; S < ListCampaignSpawns.Count; S++)
            {
                ListCampaignSpawns[S].Save(BW);
            }
            BW.Write(ListMultiplayerSpawns.Count);
            for (int S = 0; S < ListMultiplayerSpawns.Count; S++)
            {
                ListMultiplayerSpawns[S].Save(BW);
            }
            BW.Write(ListMapSwitchPoint.Count);
            for (int S = 0; S < ListMapSwitchPoint.Count; S++)
            {
                ListMapSwitchPoint[S].Save(BW);
            }
            BW.Write(ListTeleportPoint.Count);
            for (int T = 0; T < ListTeleportPoint.Count; T++)
            {
                ListTeleportPoint[T].Save(BW);
            }

            BW.Write(ListProp.Count);
            for (int P = 0; P < ListProp.Count; P++)
            {
                ListProp[P].Save(BW);
            }
        }

        /// <summary>
        /// The shop of a square that was just painted starts with an empty stock.
        /// </summary>
        public CardShopStock GetCardShopStock(int X, int Y)
        {
            foreach (CardShopStock ExistingStock in ListCardShopStock)
            {
                if (ExistingStock.X == X && ExistingStock.Y == Y)
                {
                    return ExistingStock;
                }
            }

            CardShopStock NewStock = new CardShopStock(X, Y);
            ListCardShopStock.Add(NewStock);
            return NewStock;
        }

        /// <summary>
        /// The spell circle of a square that was just painted starts without spells.
        /// </summary>
        public SpellCircleStock GetSpellCircleStock(int X, int Y)
        {
            foreach (SpellCircleStock ExistingStock in ListSpellCircleStock)
            {
                if (ExistingStock.X == X && ExistingStock.Y == Y)
                {
                    return ExistingStock;
                }
            }

            SpellCircleStock NewStock = new SpellCircleStock(X, Y);
            ListSpellCircleStock.Add(NewStock);
            return NewStock;
        }

        public PathSwitchExits GetPathSwitchExits(int X, int Y)
        {
            foreach (PathSwitchExits ExistingExits in ListPathSwitchExits)
            {
                if (ExistingExits.X == X && ExistingExits.Y == Y)
                {
                    return ExistingExits;
                }
            }

            PathSwitchExits NewExits = new PathSwitchExits(X, Y);
            ListPathSwitchExits.Add(NewExits);
            return NewExits;
        }

        public void Unload()
        {
            foreach (InteractiveProp ActiveProp in ListProp)
            {
                ActiveProp.Unload();
            }

            foreach (SubMapLayer ActiveSubLayer in ListSubLayer)
            {
                ActiveSubLayer.Unload();
            }
        }

        public void Update(GameTime gameTime)
        {
            if (ToggleDelayOn > 0)
            {
                ToggleTimer -= gameTime.ElapsedGameTime.Milliseconds;

                if (ToggleTimer <= 0)
                {
                    IsVisible = !IsVisible;
                    if (IsVisible)
                    {
                        ToggleTimer += ToggleDelayOn;
                    }
                    else
                    {
                        ToggleTimer += ToggleDelayOff;
                    }
                }
            }

            for (int P = 0; P < ListProp.Count; ++P)
            {
                ListProp[P].Update(gameTime);
            }

            foreach (SubMapLayer ActiveSubLayer in ListSubLayer)
            {
                ActiveSubLayer.Update(gameTime);
            }
        }

        public override MovementAlgorithmTile GetTile(int X, int Y)
        {
            return ArrayTerrain[X, Y];
        }

        public override string ToString()
        {
            return "Layer";
        }
    }
}
