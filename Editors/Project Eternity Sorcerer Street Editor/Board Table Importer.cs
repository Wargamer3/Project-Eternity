using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;

namespace ProjectEternity.Editors.SorcererStreetMapEditor
{
    public class BoardTableImporter
    {
        private const long ImageBase = 0x82000000;
        private const long BoardTableAddress = 0x8287C988;
        private const int BoardCount = 40;
        private const int BoardRecordSize = 0x1E4;
        private const int BoardNameOffset = 0x00;
        private const int BoardNameSize = 0x1C;
        private const int OriginXOffset = 0x1C;
        private const int OriginZOffset = 0x20;
        private const int SceneryIdOffset = 0x24;
        private const int AreaCountOffset = 0x27;
        private const int AreaNameOffset = 0x28;
        private const int AreaNameSize = 0x10;
        private const int SquareCountOffset = 0x7D;
        private const int PropCountOffset = 0x7F;
        private const int CardRewardWeightOffset = 0x81;
        private const int CardRewardCategoryCount = 14;
        private const int CardRewardQuotaOffset = 0x8F;
        private const int CardRewardRankCount = 4;
        private const int CardRewardQuotaSize = 3;
        private const int SquareListOffset = 0xA0;
        private const int PropListOffset = 0xA4;
        private const int SquareLinkListOffset = 0xA8;
        private const int DescriptionOffset = 0xB0;
        private const int DescriptionSize = 0xFC;

        private const int SquareRecordSize = 32;
        private const int SquareXOffset = 0;
        private const int SquareYOffset = 1;
        private const int SquareHeightOffset = 2;
        private const int SquareAreaOffset = 4;
        private const int SquareTypeOffset = 5;
        private const int SquareLandValueOffset = 6;
        private const int SquareLinkOffset = 7;
        private const int SquareLinkRecordSize = 2;
        private const int SquareLinkDestinationOffset = 1;
        private const string TeleportPointTag = "T";
        private const byte FirstPlatformSquareLink = 0x21;

        private const int PropRecordSize = 12;
        private const int PropXOffset = 0;
        private const int PropYOffset = 1;
        private const int PropHeightOffset = 2;
        private const int PropTypeOffset = 4;
        private const float NativePropHeightStep = 7.874016f;

        private const float HeightStepInLayers = 0.2f;
        private const int StoryBoardCount = 30;
        private const long BoardMusicSelectorTableAddress = 0x820B78A0;
        private const string BoardMusicFolder = "Sorcerer Street/";
        private const string BoardMusicExtension = ".wav";
        private const string MultiplayerSceneryName = "Multiplayer Map";
        private const string SceneryFolder = "Sorcerer Street/Models/Maps/Scenery/";
        private const string PropFolder = "Sorcerer Street/Models/Maps/Props/";
        private const float SceneryModelSquareSize = 39.3701f;
        private const string SceneryPropName = "3D model";
        private const string PlatformPropName = "Platform";
        private const string RotatingModelPropName = "Rotating 3D model";
        private const int KaningunSceneryId = 14;
        private const int EusiaSceneryId = 28;
        private const int SantanaVillageSceneryId = 1;
        private const int AltarOfLightSceneryId = 21;
        private const int AltarOfDarknessSceneryId = 25;
        private const int AltarOfBlessingSceneryId = 29;
        private const string MapFolder = "Content/Sorcerer Street/Maps/";
        private const string PlatformMapFolder = "Platforms/";
        private const string PlatformMapSuffix = " Platform";
        private const string RotatePlatformTriggerName = "Rotate Platform";
        private const string RotateModelTriggerName = "Rotate Model";
        private const int ScriptSpacing = 20;
        private const float MultiplayerOriginX = -10f;
        private const float MultiplayerOriginZ = 10f;
        private const int MultiplayerLightPresetIndex = 1;
        private const long SceneryTableAddress = 0x82851C08;
        private const int SceneryRecordSize = 12;
        private const int SceneryLightPresetOffset = 8;
        private const long LightPresetTableAddress = 0x82851DB8;
        private const int LightPresetRecordSize = 0xC0;
        private const int AmbientColorOffset = 0x1C;
        private const int DirectionalLightOffset = 0x28;
        private const int DirectionalLightSize = 0x18;
        private const int DirectionalLightCount = 2;
        private const int DirectionalLightPitchOffset = 0x00;
        private const int DirectionalLightYawOffset = 0x04;
        private const int DirectionalLightDistanceOffset = 0x08;
        private const int DirectionalLightColorOffset = 0x0C;
        private const byte PlayersMin = 1;
        private const byte PlayersMax = 4;
        private const int MagicAtStart = 500;
        private const int MagicGainPerLap = 200;
        private const int TowerMagicGain = 100;
        private const int MagicGoal = 6000;
        private const int LowestDieRoll = 1;
        private const int HighestDieRoll = 8;
        private const string CardSeries = "Saga";
        private const string RecommendedMutator = "Recommended Cards";
        private const string BoardTilesetName = "Culdcept";

        private readonly byte[] ArrayImage;
        public readonly List<string> ListBoardName;
        private readonly List<RotatingScenery> ListRotatingScenery;
        private readonly Dictionary<int, List<string>> DicListAnimatedModelNameBySceneryId;
        private readonly Dictionary<byte, List<string>> DicListPropModelNameByPropType;

        public BoardTableImporter(string ImagePath)
        {
            ArrayImage = File.ReadAllBytes(ImagePath);
            ListBoardName = new List<string>(BoardCount);

            for (int B = 0; B < BoardCount; B++)
            {
                ListBoardName.Add(ReadText(GetBoardOffset(B) + BoardNameOffset, BoardNameSize));
            }

            ListRotatingScenery = new List<RotatingScenery>();
            ListRotatingScenery.Add(new RotatingScenery(KaningunSceneryId, "Kaningun Rotating Platform", Vector3.Zero, new float[] { 0f, 90f, 180f, 270f }, "SFX/Sorcerer Street/Terrain/Kaningun Platform Rotation.wav"));

            RotatingScenery EusiaScenery = new RotatingScenery(EusiaSceneryId, "Eusia Rotating Platform", new Vector3(39.370079f, -39.370079f, -39.370079f), new float[] { 0f, 270f },
                "SFX/Sorcerer Street/Terrain/Eusia Platform Rotation.wav");
            EusiaScenery.ListModel.Add(new RotatingSceneryModel("Eusia Gear 1", new Vector3(94.173225f, -39.370079f, -125.23622f), new float[] { 0f, 90f }));
            EusiaScenery.ListModel.Add(new RotatingSceneryModel("Eusia Gear 2", new Vector3(163.14961f, -51.181103f, -119.05511f), new float[] { 0f, 270f }));

            DicListAnimatedModelNameBySceneryId = new Dictionary<int, List<string>>();
            DicListAnimatedModelNameBySceneryId.Add(SantanaVillageSceneryId, new List<string> { "Santana Village Waterwheel", "Santana Village Donkey" });
            DicListAnimatedModelNameBySceneryId.Add(AltarOfLightSceneryId, new List<string> { "Altar of Light Effect" });
            DicListAnimatedModelNameBySceneryId.Add(AltarOfDarknessSceneryId, new List<string> { "Altar of Darkness Effect" });
            DicListAnimatedModelNameBySceneryId.Add(AltarOfBlessingSceneryId, new List<string> { "Altar of Blessing Effect" });

            DicListPropModelNameByPropType = new Dictionary<byte, List<string>>();
            DicListPropModelNameByPropType.Add(0x19, new List<string> { "Culdcept Banner" });
            DicListPropModelNameByPropType.Add(0x1A, new List<string> { "Flag Mast", "Culdcept Flag" });
            DicListPropModelNameByPropType.Add(0x1B, new List<string> { "Torch" });
            DicListPropModelNameByPropType.Add(0x1C, new List<string> { "Bird Statue", "Bird Statue Effect" });
            DicListPropModelNameByPropType.Add(0x1D, new List<string> { "Lamp", "Lamp Effect" });
            DicListPropModelNameByPropType.Add(0x1E, new List<string> { "Snake Statue", "Snake Statue Effect" });
            DicListPropModelNameByPropType.Add(0x1F, new List<string> { "Horse Statue" });
            DicListPropModelNameByPropType.Add(0x20, new List<string> { "Angel Statue" });
            DicListPropModelNameByPropType.Add(0x22, new List<string> { "Hut" });
            DicListPropModelNameByPropType.Add(0x23, new List<string> { "Castle Tower" });
            DicListPropModelNameByPropType.Add(0x24, new List<string> { "Windmill", "Windmill Blades" });
            DicListPropModelNameByPropType.Add(0x26, new List<string> { "Rocks" });
            DicListPropModelNameByPropType.Add(0x28, new List<string> { "Crates" });
            DicListPropModelNameByPropType.Add(0x29, new List<string> { "Boulder" });
            DicListPropModelNameByPropType.Add(0x2A, new List<string> { "Green Crystal Base", "Green Crystal" });
            DicListPropModelNameByPropType.Add(0x2B, new List<string> { "Yellow Crystal Base", "Yellow Crystal" });
            DicListPropModelNameByPropType.Add(0x2C, new List<string> { "Blue Crystal Base", "Blue Crystal" });
            DicListPropModelNameByPropType.Add(0x2D, new List<string> { "Red Crystal Base", "Red Crystal" });
            ListRotatingScenery.Add(EusiaScenery);
        }

        public void ImportBoard(int BoardIndex, SorcererStreetMap TargetMap)
        {
            int BoardOffset = GetBoardOffset(BoardIndex);
            int SquareCount = ArrayImage[BoardOffset + SquareCountOffset];
            int SquareListImageOffset = GetImageOffset(ReadAddress(BoardOffset + SquareListOffset));

            Point BoardSize = Point.Zero;
            for (int S = 0; S < SquareCount; S++)
            {
                int SquareOffset = SquareListImageOffset + S * SquareRecordSize;
                BoardSize.X = Math.Max(BoardSize.X, ArrayImage[SquareOffset + SquareXOffset] + 1);
                BoardSize.Y = Math.Max(BoardSize.Y, ArrayImage[SquareOffset + SquareYOffset] + 1);
            }

            TargetMap.MapSize = BoardSize;
            TargetMap.CameraType = "3D";
            TargetMap.Description = ReadText(BoardOffset + DescriptionOffset, DescriptionSize).Replace("\n", string.Empty);

            MapLayer BoardLayer = new MapLayer(TargetMap, 0);
            TargetMap.LayerManager.ListLayer.Clear();
            TargetMap.LayerManager.ListLayer.Add(BoardLayer);

            int BoardTilesetIndex = GetTilesetIndex(TargetMap, BoardTilesetName);
            if (BoardTilesetIndex < 0)
            {
                BoardTilesetIndex = AddTileset(TargetMap, BoardTilesetName);
            }

            Dictionary<byte, DrawableTile> DicBoardTileByTerrainTypeIndex = GetTileByTerrainTypeIndex(TargetMap.ListTilesetPreset[BoardTilesetIndex]);

            for (int X = 0; X < BoardSize.X; X++)
            {
                for (int Y = 0; Y < BoardSize.Y; Y++)
                {
                    BoardLayer.ArrayTile[X, Y] = new DrawableTile(DicBoardTileByTerrainTypeIndex[0]);
                }
            }

            TargetMap.PlayersMin = PlayersMin;
            TargetMap.PlayersMax = PlayersMax;
            TargetMap.ListMultiplayerColor.Clear();
            TargetMap.ListMultiplayerColor.Add(Color.Red);
            TargetMap.ListMultiplayerColor.Add(Color.Blue);
            TargetMap.ListMultiplayerColor.Add(Color.Lime);
            TargetMap.ListMultiplayerColor.Add(Color.Yellow);
            TargetMap.MagicAtStart = MagicAtStart;
            TargetMap.MagicGainPerLap = MagicGainPerLap;
            TargetMap.TowerMagicGain = TowerMagicGain;
            TargetMap.MagicGoal = MagicGoal;
            TargetMap.LowestDieRoll = LowestDieRoll;
            TargetMap.HighestDieRoll = HighestDieRoll;
            TargetMap.CardSeries = CardSeries;
            TargetMap.ListMandatoryMutator.Clear();
            TargetMap.ListMandatoryMutator.Add(RecommendedMutator);
            TargetMap.ListGameType.Clear();
            TargetMap.ListGameType.Add(new GameModeInfoHolder(DeathmatchGameInfo.ModeName, TargetMap.GetAvailableGameModes()[DeathmatchGameInfo.ModeName].Copy()));

            TargetMap.ListArea.Clear();
            int AreaCount = ArrayImage[BoardOffset + AreaCountOffset];
            for (int A = 0; A < AreaCount; A++)
            {
                TargetMap.ListArea.Add(new Area(ReadText(BoardOffset + AreaNameOffset + A * AreaNameSize, AreaNameSize)));
            }

            int SceneryId = ArrayImage[BoardOffset + SceneryIdOffset];
            TargetMap.sndBattleThemePath = GetBoardMusicPath(SceneryId);
            int RotatingSceneryIndex = GetRotatingSceneryIndex(SceneryId);
            List<int> ListPlatformSquareOffset = new List<int>();

            for (int S = 0; S < SquareCount; S++)
            {
                int SquareOffset = SquareListImageOffset + S * SquareRecordSize;
                string TerrainType = GetTerrainType(ArrayImage[SquareOffset + SquareTypeOffset]);
                if (TerrainType.Length == 0)
                {
                    continue;
                }

                if (RotatingSceneryIndex >= 0 && ArrayImage[SquareOffset + SquareLinkOffset] >= FirstPlatformSquareLink)
                {
                    ListPlatformSquareOffset.Add(SquareOffset);
                    continue;
                }

                int SquareX = ArrayImage[SquareOffset + SquareXOffset];
                int SquareY = ArrayImage[SquareOffset + SquareYOffset];
                PlaceSquare(TargetMap, BoardLayer, DicBoardTileByTerrainTypeIndex, SquareOffset, Convert.ToByte(TargetMap.TerrainHolder.ListTerrainType.IndexOf(TerrainType)), SquareX, SquareY);

                if (TerrainType == TerrainSorcererStreet.Castle)
                {
                    AddPlayerSpawns(TargetMap, BoardLayer, SquareX, SquareY);
                }

                if (TerrainType == TerrainSorcererStreet.Bridge || TerrainType == TerrainSorcererStreet.Warp || TerrainType == TerrainSorcererStreet.ForcedWarpCircle)
                {
                    int SquareLinkImageOffset = GetImageOffset(ReadAddress(BoardOffset + SquareLinkListOffset)) + (ArrayImage[SquareOffset + SquareLinkOffset] - 1) * SquareLinkRecordSize;
                    int DestinationSquareOffset = SquareListImageOffset + (ArrayImage[SquareLinkImageOffset + SquareLinkDestinationOffset] - 1) * SquareRecordSize;
                    AddTeleportPoint(BoardLayer, SquareX, SquareY, ArrayImage[DestinationSquareOffset + SquareXOffset], ArrayImage[DestinationSquareOffset + SquareYOffset]);
                }
            }

            float OriginX = MultiplayerOriginX;
            float OriginZ = MultiplayerOriginZ;
            int LightPresetIndex = MultiplayerLightPresetIndex;
            if (SceneryId >= 1 && SceneryId <= StoryBoardCount)
            {
                OriginX = ReadFloat(BoardOffset + OriginXOffset);
                OriginZ = ReadFloat(BoardOffset + OriginZOffset);
                LightPresetIndex = Convert.ToInt32(ReadAddress(GetImageOffset(SceneryTableAddress + (SceneryId - 1) * SceneryRecordSize + SceneryLightPresetOffset)));
            }

            TargetMap.Lighting = ReadLighting(LightPresetIndex);
            TargetMap.UpdateModelLighting();
            TargetMap.CardReward = ReadCardReward(BoardOffset);
            Vector3 SceneryOffset = GetPropOffset(TargetMap, Vector3.Zero, OriginX, OriginZ);
            BoardLayer.ListProp.Add(CreateModelProp(TargetMap, SceneryFolder, GetSceneryName(SceneryId), SceneryOffset));

            List<string> ListAnimatedModelName;
            if (DicListAnimatedModelNameBySceneryId.TryGetValue(SceneryId, out ListAnimatedModelName))
            {
                foreach (string AnimatedModelName in ListAnimatedModelName)
                {
                    BoardLayer.ListProp.Add(CreateModelProp(TargetMap, SceneryFolder, AnimatedModelName, SceneryOffset));
                }
            }

            int PropCount = ArrayImage[BoardOffset + PropCountOffset];
            for (int P = 0; P < PropCount; P++)
            {
                int PropOffset = GetImageOffset(ReadAddress(BoardOffset + PropListOffset)) + P * PropRecordSize;
                float NativeX = (OriginX + ArrayImage[PropOffset + PropXOffset]) * SceneryModelSquareSize;
                float NativeZ = (OriginZ - ArrayImage[PropOffset + PropYOffset]) * SceneryModelSquareSize;
                Vector3 PropNativePosition = new Vector3(NativeX, ArrayImage[PropOffset + PropHeightOffset] * NativePropHeightStep, NativeZ);

                foreach (string PropModelName in DicListPropModelNameByPropType[ArrayImage[PropOffset + PropTypeOffset]])
                {
                    BoardLayer.ListProp.Add(CreateModelProp(TargetMap, PropFolder, PropModelName, GetPropOffset(TargetMap, PropNativePosition, OriginX, OriginZ)));
                }
            }

            TargetMap.ListPlatform.Clear();
            TargetMap.ListBoardPlatform.Clear();
            TargetMap.ListRotatingModel.Clear();
            TargetMap.ListMapScript.Clear();
            TargetMap.ListMapEvent.Clear();

            if (RotatingSceneryIndex >= 0)
            {
                ImportRotatingScenery(TargetMap, BoardLayer, ListRotatingScenery[RotatingSceneryIndex], ListPlatformSquareOffset, GetSceneryName(SceneryId), OriginX, OriginZ);
            }
        }

        private void PlaceSquare(SorcererStreetMap SquareMap, MapLayer SquareLayer, Dictionary<byte, DrawableTile> DicTileByTerrainTypeIndex, int SquareOffset, byte TerrainTypeIndex, int GridX, int GridY)
        {
            TerrainSorcererStreet ImportedSquare = SquareLayer.ArrayTerrain[GridX, GridY];
            ImportedSquare.TerrainTypeIndex = TerrainTypeIndex;
            SquareLayer.ArrayTile[GridX, GridY] = new DrawableTile(DicTileByTerrainTypeIndex[TerrainTypeIndex]);
            ImportedSquare.Height = ArrayImage[SquareOffset + SquareHeightOffset] * HeightStepInLayers;
            ImportedSquare.WorldPosition.Z = ImportedSquare.Height * SquareMap.LayerHeight;
            if (ArrayImage[SquareOffset + SquareLandValueOffset] > 0)
            {
                ImportedSquare.BaseValue = ArrayImage[SquareOffset + SquareLandValueOffset];
            }

            SquareMap.ListArea[ArrayImage[SquareOffset + SquareAreaOffset] - 1].ListTerrainInArea.Add(ImportedSquare);
        }

        private int GetRotatingSceneryIndex(int SceneryId)
        {
            for (int R = 0; R < ListRotatingScenery.Count; R++)
            {
                if (ListRotatingScenery[R].SceneryId == SceneryId)
                {
                    return R;
                }
            }

            return -1;
        }

        private void ImportRotatingScenery(SorcererStreetMap TargetMap, MapLayer BoardLayer, RotatingScenery TurningScenery, List<int> ListPlatformSquareOffset, string SceneryName, float OriginX, float OriginZ)
        {
            Vector3 PivotOffset = GetPropOffset(TargetMap, TurningScenery.PlatformModelPosition, OriginX, OriginZ);
            Point PivotSquare = new Point(Convert.ToInt32(Math.Floor(PivotOffset.X)), Convert.ToInt32(Math.Floor(PivotOffset.Y)));

            int PlatformRadius = 0;
            foreach (int PlatformSquareOffset in ListPlatformSquareOffset)
            {
                PlatformRadius = Math.Max(PlatformRadius, Math.Abs(ArrayImage[PlatformSquareOffset + SquareXOffset] - PivotSquare.X));
                PlatformRadius = Math.Max(PlatformRadius, Math.Abs(ArrayImage[PlatformSquareOffset + SquareYOffset] - PivotSquare.Y));
            }

            string PlatformMapPath = PlatformMapFolder + SceneryName + PlatformMapSuffix;
            SorcererStreetMap PlatformMap = CreatePlatformMap(TargetMap, PlatformMapPath, TurningScenery.PlatformModelName, ListPlatformSquareOffset, PivotSquare, PlatformRadius, PivotOffset.Z);
            Directory.CreateDirectory(MapFolder + PlatformMapFolder);
            PlatformMap.Save(MapFolder + PlatformMapPath + ".pem");

            BoardLayer.ListProp.Add(CreatePlatformProp(TargetMap, PlatformMapPath, PivotSquare.X - PlatformRadius, PivotSquare.Y - PlatformRadius));

            MapScript SwitchEvent = TargetMap.DicMapEvent[SorcererStreetMap.EventTypeMapChangeSwitch].CopyScript();
            SwitchEvent.ScriptSize.X = ScriptSpacing;
            SwitchEvent.ScriptSize.Y = ScriptSpacing;
            TargetMap.ListMapScript.Add(SwitchEvent);
            using (MemoryStream TriggerData = new MemoryStream())
            {
                using BinaryWriter BW = new BinaryWriter(TriggerData, Encoding.UTF8, true);
                WriteRotation(BW, PlatformMapPath, TurningScenery.ArrayPlatformNativeYaw);
                BW.Write(TurningScenery.RotationSoundPath);
                BW.Flush();
                AddRotationTrigger(TargetMap, SwitchEvent, RotatePlatformTriggerName, TriggerData);
            }

            foreach (RotatingSceneryModel TurningModel in TurningScenery.ListModel)
            {
                BoardLayer.ListProp.Add(CreateRotatingModelProp(TargetMap, TurningModel, GetPropOffset(TargetMap, TurningModel.Position, OriginX, OriginZ)));

                using MemoryStream TriggerData = new MemoryStream();
                using BinaryWriter BW = new BinaryWriter(TriggerData, Encoding.UTF8, true);
                WriteRotation(BW, TurningModel.ModelName, TurningModel.ArrayNativeYaw);
                BW.Flush();
                AddRotationTrigger(TargetMap, SwitchEvent, RotateModelTriggerName, TriggerData);
            }
        }

        private SorcererStreetMap CreatePlatformMap(SorcererStreetMap TargetMap, string PlatformMapPath, string PlatformModelName, List<int> ListPlatformSquareOffset, Point PivotSquare, int PlatformRadius, float PivotHeight)
        {
            SorcererStreetMap PlatformMap = new SorcererStreetMap(PlatformMapPath, new GameModeInfo(), new SorcererStreetBattleParams(new SorcererStreetBattleContext()));
            PlatformMap.Content = TargetMap.Content;
            PlatformMap.TileSize = TargetMap.TileSize;
            PlatformMap.LayerHeight = TargetMap.LayerHeight;
            PlatformMap.MapSize = new Point(PlatformRadius * 2 + 1, PlatformRadius * 2 + 1);
            PlatformMap.CameraType = "3D";
            PlatformMap.Lighting = TargetMap.Lighting;
            PlatformMap.UpdateModelLighting();

            MapLayer PlatformLayer = new MapLayer(PlatformMap, 0);
            PlatformMap.LayerManager.ListLayer.Add(PlatformLayer);

            int PlatformTilesetIndex = AddTileset(PlatformMap, BoardTilesetName);
            Dictionary<byte, DrawableTile> DicPlatformTileByTerrainTypeIndex = GetTileByTerrainTypeIndex(PlatformMap.ListTilesetPreset[PlatformTilesetIndex]);

            for (int X = 0; X < PlatformMap.MapSize.X; X++)
            {
                for (int Y = 0; Y < PlatformMap.MapSize.Y; Y++)
                {
                    PlatformLayer.ArrayTile[X, Y] = new DrawableTile(DicPlatformTileByTerrainTypeIndex[0]);
                }
            }

            foreach (Area BoardArea in TargetMap.ListArea)
            {
                PlatformMap.ListArea.Add(new Area(BoardArea.Name));
            }

            foreach (int PlatformSquareOffset in ListPlatformSquareOffset)
            {
                string TerrainType = GetTerrainType(ArrayImage[PlatformSquareOffset + SquareTypeOffset]);
                int GridX = ArrayImage[PlatformSquareOffset + SquareXOffset] - PivotSquare.X + PlatformRadius;
                int GridY = ArrayImage[PlatformSquareOffset + SquareYOffset] - PivotSquare.Y + PlatformRadius;
                PlaceSquare(PlatformMap, PlatformLayer, DicPlatformTileByTerrainTypeIndex, PlatformSquareOffset, Convert.ToByte(TargetMap.TerrainHolder.ListTerrainType.IndexOf(TerrainType)), GridX, GridY);
            }

            PlatformLayer.ListProp.Add(CreateModelProp(TargetMap, SceneryFolder, PlatformModelName, new Vector3(PlatformRadius + 0.5f, PlatformRadius + 0.5f, PivotHeight)));

            return PlatformMap;
        }

        private static InteractiveProp CreatePlatformProp(SorcererStreetMap TargetMap, string PlatformMapPath, int CellX, int CellY)
        {
            using MemoryStream PropData = new MemoryStream();
            using BinaryWriter BW = new BinaryWriter(PropData, Encoding.UTF8, true);
            BW.Write((float)CellX);
            BW.Write((float)CellY);
            BW.Write(SorcererStreetMap.MapType + "/" + PlatformMapPath);
            BW.Write(0f);
            BW.Write(0f);
            BW.Write(0f);
            BW.Write(0f);
            BW.Write(0f);
            BW.Write(0f);
            BW.Write(string.Empty);
            BW.Flush();

            PropData.Position = 0;
            using BinaryReader BR = new BinaryReader(PropData, Encoding.UTF8, true);
            return TargetMap.DicInteractiveProp[PlatformPropName].LoadCopy(BR, 0);
        }

        private static InteractiveProp CreateRotatingModelProp(SorcererStreetMap TargetMap, RotatingSceneryModel TurningModel, Vector3 PropOffset)
        {
            float SceneryScale = TargetMap.TileSize.X / SceneryModelSquareSize;

            using MemoryStream PropData = new MemoryStream();
            using BinaryWriter BW = new BinaryWriter(PropData, Encoding.UTF8, true);
            BW.Write(0f);
            BW.Write(0f);
            BW.Write(TurningModel.ModelName);
            BW.Write(SceneryFolder + TurningModel.ModelName + ".glb");
            BW.Write(PropOffset.X);
            BW.Write(PropOffset.Y);
            BW.Write(PropOffset.Z);
            BW.Write(SceneryScale);
            BW.Write(SceneryScale);
            BW.Write(SceneryScale);
            BW.Write(0f);
            BW.Write(0f);
            BW.Write(0f);
            BW.Flush();

            PropData.Position = 0;
            using BinaryReader BR = new BinaryReader(PropData, Encoding.UTF8, true);
            return TargetMap.DicInteractiveProp[RotatingModelPropName].LoadCopy(BR, 0);
        }

        private static void WriteRotation(BinaryWriter BW, string TurningPartName, float[] ArrayNativeYaw)
        {
            BW.Write(TurningPartName);
            BW.Write(ArrayNativeYaw.Length);
            foreach (float NativeYaw in ArrayNativeYaw)
            {
                BW.Write(GetBoardYaw(NativeYaw));
            }
        }

        private static void AddRotationTrigger(SorcererStreetMap TargetMap, MapScript SwitchEvent, string TriggerName, MemoryStream TriggerData)
        {
            TriggerData.Position = 0;
            using BinaryReader BR = new BinaryReader(TriggerData, Encoding.UTF8, true);
            MapScript RotationTrigger = TargetMap.DicMapTrigger[TriggerName].CopyScript();
            RotationTrigger.Load(BR);
            RotationTrigger.ScriptSize.X = SwitchEvent.ScriptSize.Right + ScriptSpacing;
            RotationTrigger.ScriptSize.Y = SwitchEvent.ScriptSize.Y + SwitchEvent.ArrayEvents[0].Count * (RotationTrigger.ScriptSize.Height + ScriptSpacing);

            SwitchEvent.ArrayEvents[0].Add(new EventInfo(TargetMap.ListMapScript.Count, 0));
            TargetMap.ListMapScript.Add(RotationTrigger);
        }

        private static float GetBoardYaw(float NativeYaw)
        {
            return (360f - NativeYaw) % 360f;
        }

        private static int GetTilesetIndex(SorcererStreetMap TargetMap, string TilesetName)
        {
            for (int T = 0; T < TargetMap.ListTilesetPreset.Count; T++)
            {
                if (TargetMap.ListTilesetPreset[T].RelativePath == TilesetName)
                {
                    return T;
                }
            }

            return -1;
        }

        private static int AddTileset(SorcererStreetMap TargetMap, string TilesetName)
        {
            int TilesetIndex = TargetMap.ListTilesetPreset.Count;
            TargetMap.ListTilesetPreset.Add(SorcererStreetTilesetPreset.FromFile(TilesetName, TilesetIndex));
            TargetMap.ListTileSet.Add(TargetMap.Content.Load<Texture2D>("Assets/Tilesets/" + TilesetName));

            return TilesetIndex;
        }

        private static Dictionary<byte, DrawableTile> GetTileByTerrainTypeIndex(TilesetPreset BoardTileset)
        {
            TilesetPresetInformation BoardTilesetInformation = BoardTileset.ArrayTilesetInformation[0];
            Dictionary<byte, DrawableTile> DicTileByTerrainTypeIndex = new Dictionary<byte, DrawableTile>();

            for (int Y = 0; Y < BoardTilesetInformation.ArrayTerrain.GetLength(1); Y++)
            {
                for (int X = 0; X < BoardTilesetInformation.ArrayTerrain.GetLength(0); X++)
                {
                    byte TerrainTypeIndex = BoardTilesetInformation.ArrayTerrain[X, Y].TerrainTypeIndex;
                    if (!DicTileByTerrainTypeIndex.ContainsKey(TerrainTypeIndex))
                    {
                        DicTileByTerrainTypeIndex.Add(TerrainTypeIndex, BoardTilesetInformation.ArrayTiles[X, Y]);
                    }
                }
            }

            return DicTileByTerrainTypeIndex;
        }

        private BoardCardReward ReadCardReward(int BoardOffset)
        {
            BoardCardReward NativeCardReward = new BoardCardReward();
            NativeCardReward.DicWeightByCategory.Clear();
            for (int C = 0; C < CardRewardCategoryCount; C++)
            {
                NativeCardReward.DicWeightByCategory.Add((BoardCardReward.RewardCategories)C, ArrayImage[BoardOffset + CardRewardWeightOffset + C]);
            }

            NativeCardReward.ListRankQuota.Clear();
            for (int R = 0; R < CardRewardRankCount; R++)
            {
                int QuotaOffset = BoardOffset + CardRewardQuotaOffset + R * CardRewardQuotaSize;
                NativeCardReward.ListRankQuota.Add(new RankCardQuota(ArrayImage[QuotaOffset], ArrayImage[QuotaOffset + 1], ArrayImage[QuotaOffset + 2]));
            }

            return NativeCardReward;
        }

        private BoardLighting ReadLighting(int LightPresetIndex)
        {
            int LightPresetOffset = GetImageOffset(LightPresetTableAddress + LightPresetIndex * LightPresetRecordSize);
            BoardLighting NativeLighting = new BoardLighting();
            NativeLighting.Ambient = ReadColor(LightPresetOffset + AmbientColorOffset);

            for (int L = 0; L < DirectionalLightCount; L++)
            {
                int LightOffset = LightPresetOffset + DirectionalLightOffset + L * DirectionalLightSize;
                Vector3 LightColor = ReadColor(LightOffset + DirectionalLightColorOffset);
                if (LightColor == Vector3.Zero)
                {
                    continue;
                }

                float Pitch = ReadFloat(LightOffset + DirectionalLightPitchOffset);
                float Yaw = ReadFloat(LightOffset + DirectionalLightYawOffset);
                if (ReadFloat(LightOffset + DirectionalLightDistanceOffset) < 0)
                {
                    Pitch = -Pitch;
                    Yaw += 180f;
                }

                NativeLighting.ListDirectionalLight.Add(new BoardDirectionalLight(GetNormalizedAngle(Pitch), GetNormalizedAngle(Yaw), LightColor));
            }

            return NativeLighting;
        }

        private static float GetNormalizedAngle(float Degrees)
        {
            float NormalizedDegrees = Degrees % 360f;
            if (NormalizedDegrees > 180f)
            {
                NormalizedDegrees -= 360f;
            }
            else if (NormalizedDegrees <= -180f)
            {
                NormalizedDegrees += 360f;
            }

            return NormalizedDegrees;
        }

        private static void AddPlayerSpawns(SorcererStreetMap TargetMap, MapLayer BoardLayer, int CastleX, int CastleY)
        {
            for (int P = 0; P < TargetMap.ListMultiplayerColor.Count; P++)
            {
                Color PlayerColor = TargetMap.ListMultiplayerColor[P];
                BoardLayer.ListMultiplayerSpawns.Add(new EventPoint(new Vector3(CastleX, CastleY, 0), (P + 1).ToString(), PlayerColor.R, PlayerColor.G, PlayerColor.B));
            }
        }

        private static void AddTeleportPoint(MapLayer BoardLayer, int SourceX, int SourceY, int DestinationX, int DestinationY)
        {
            System.Drawing.Color TeleportPointColor = System.Drawing.Color.Firebrick;
            TeleportPoint SquareLink = new TeleportPoint(new Vector3(SourceX, SourceY, 0), TeleportPointTag, TeleportPointColor.R, TeleportPointColor.G, TeleportPointColor.B);
            SquareLink.OtherMapEntryPoint = new Point(DestinationX, DestinationY);
            SquareLink.OtherMapEntryLayer = 0;
            BoardLayer.ListTeleportPoint.Add(SquareLink);
        }

        public int GetUnsupportedSquareCount(int BoardIndex)
        {
            int BoardOffset = GetBoardOffset(BoardIndex);
            int SquareCount = ArrayImage[BoardOffset + SquareCountOffset];
            int SquareListImageOffset = GetImageOffset(ReadAddress(BoardOffset + SquareListOffset));
            int UnsupportedSquareCount = 0;

            for (int S = 0; S < SquareCount; S++)
            {
                if (GetTerrainType(ArrayImage[SquareListImageOffset + S * SquareRecordSize + SquareTypeOffset]).Length == 0)
                {
                    UnsupportedSquareCount++;
                }
            }

            return UnsupportedSquareCount;
        }

        private string GetBoardMusicPath(int SceneryId)
        {
            if (SceneryId < 1 || SceneryId > StoryBoardCount)
            {
                return string.Empty;
            }

            int BoardMusicSelectorTableOffset = GetImageOffset(BoardMusicSelectorTableAddress);
            byte BoardMusicSelector = ArrayImage[BoardMusicSelectorTableOffset + SceneryId - 1];
            int MusicOwnerBoardIndex = 0;
            while (ArrayImage[BoardMusicSelectorTableOffset + MusicOwnerBoardIndex] != BoardMusicSelector)
            {
                MusicOwnerBoardIndex++;
            }

            return BoardMusicFolder + ListBoardName[MusicOwnerBoardIndex] + BoardMusicExtension;
        }

        private string GetSceneryName(int SceneryId)
        {
            if (SceneryId >= 1 && SceneryId <= StoryBoardCount)
            {
                return ListBoardName[SceneryId - 1];
            }

            return MultiplayerSceneryName;
        }

        private static Vector3 GetPropOffset(SorcererStreetMap TargetMap, Vector3 NativePosition, float OriginX, float OriginZ)
        {
            float OffsetX = 0.5f - OriginX + NativePosition.X / SceneryModelSquareSize;
            float OffsetY = 0.5f + OriginZ - NativePosition.Z / SceneryModelSquareSize;
            float OffsetZ = NativePosition.Y / SceneryModelSquareSize * TargetMap.TileSize.X / TargetMap.LayerHeight;

            return new Vector3(OffsetX, OffsetY, OffsetZ);
        }

        private static InteractiveProp CreateModelProp(SorcererStreetMap TargetMap, string ModelFolder, string ModelName, Vector3 PropOffset)
        {
            float SceneryScale = TargetMap.TileSize.X / SceneryModelSquareSize;

            using MemoryStream PropData = new MemoryStream();
            using BinaryWriter BW = new BinaryWriter(PropData, Encoding.UTF8, true);
            BW.Write(0f);
            BW.Write(0f);
            BW.Write(ModelFolder + ModelName + ".glb");
            BW.Write(PropOffset.X);
            BW.Write(PropOffset.Y);
            BW.Write(PropOffset.Z);
            BW.Write(SceneryScale);
            BW.Write(SceneryScale);
            BW.Write(SceneryScale);
            BW.Write(0f);
            BW.Write(0f);
            BW.Write(0f);
            BW.Flush();

            PropData.Position = 0;
            using BinaryReader BR = new BinaryReader(PropData, Encoding.UTF8, true);
            return TargetMap.DicInteractiveProp[SceneryPropName].LoadCopy(BR, 0);
        }

        private static string GetTerrainType(byte SquareType)
        {
            switch (SquareType)
            {
                case 1:
                    return TerrainSorcererStreet.EarthElement;

                case 2:
                    return TerrainSorcererStreet.WaterElement;

                case 3:
                    return TerrainSorcererStreet.FireElement;

                case 4:
                    return TerrainSorcererStreet.AirElement;

                case 5:
                    return TerrainSorcererStreet.NeutralElement;

                case 6:
                    return TerrainSorcererStreet.MultiElement;

                case 7:
                    return TerrainSorcererStreet.MorphElement;

                case 8:
                    return TerrainSorcererStreet.Castle;

                case 9:
                    return TerrainSorcererStreet.EastTower;

                case 10:
                    return TerrainSorcererStreet.WestTower;

                case 11:
                    return TerrainSorcererStreet.SouthTower;

                case 12:
                    return TerrainSorcererStreet.NorthTower;

                case 13:
                    return TerrainSorcererStreet.Shrine;

                case 14:
                    return TerrainSorcererStreet.LightShrine;

                case 15:
                    return TerrainSorcererStreet.DarkShrine;

                case 16:
                    return TerrainSorcererStreet.Temple;

                case 17:
                    return TerrainSorcererStreet.Fountain;

                case 18:
                    return TerrainSorcererStreet.FortuneTeller;

                case 20:
                    return TerrainSorcererStreet.Bridge;

                case 21:
                    return TerrainSorcererStreet.Warp;

                case 22:
                    return TerrainSorcererStreet.ForcedWarpCircle;

                case 23:
                    return TerrainSorcererStreet.MapChangeSwitch;
            }

            return string.Empty;
        }

        private static int GetBoardOffset(int BoardIndex)
        {
            return GetImageOffset(BoardTableAddress + BoardIndex * BoardRecordSize);
        }

        private static int GetImageOffset(long Address)
        {
            return Convert.ToInt32(Address - ImageBase);
        }

        private long ReadAddress(int Offset)
        {
            return ArrayImage[Offset] * 0x1000000L + ArrayImage[Offset + 1] * 0x10000L + ArrayImage[Offset + 2] * 0x100L + ArrayImage[Offset + 3];
        }

        private float ReadFloat(int Offset)
        {
            byte[] ArrayValue = new byte[4];
            for (int B = 0; B < 4; B++)
            {
                ArrayValue[B] = ArrayImage[Offset + 3 - B];
            }

            return BitConverter.ToSingle(ArrayValue, 0);
        }

        private Vector3 ReadColor(int Offset)
        {
            return new Vector3(ReadFloat(Offset), ReadFloat(Offset + 4), ReadFloat(Offset + 8));
        }

        private string ReadText(int Offset, int MaxLength)
        {
            int Length = 0;
            while (Length < MaxLength && ArrayImage[Offset + Length] != 0)
            {
                Length++;
            }

            return Encoding.ASCII.GetString(ArrayImage, Offset, Length);
        }
    }
}
