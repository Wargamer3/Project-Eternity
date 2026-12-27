using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using FMOD;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Characters;
using ProjectEternity.GameScreens.AnimationScreen;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public partial class DeathmatchMap : BattleMap
    {
        public override void Resize(int Width, int Height)
        {
            base.Resize(Width, Height);
            Reset();
        }

        public override void Init()
        {
            base.Init();

            GameRule.Init();

            if (IsClient && ListPlayer.Count > 0)
            {
                ListActionMenuChoice.Add(new ActionPanelPhaseChange(this));
            }

            ActionPanelPhaseChange.OnNewTurn(this);
        }

        /// <summary>
        /// Move the cursor on the map.
        /// </summary>
        /// <returns>Returns true if the cursor was moved</returns>
        public override bool CursorControl(GameTime gameTime, PlayerInput ActiveInputManager)
        {
            Point GridOffset;

            bool CursorMoved = CursorControlGrid(gameTime, ActiveInputManager, out GridOffset, out _);

            if (CursorMoved)
            {
                MovementAlgorithmTile StartTerrain = CursorTerrain;
                Vector3 NextTerrain = GetNextLayerTile(StartTerrain, GridOffset.X, GridOffset.Y, 1f, 15f, out _);

                if (NextTerrain != StartTerrain.WorldPosition)
                {
                    CursorPosition = NextTerrain + new Vector3(TileSize.X / 2, TileSize.Y / 2, 0);
                }
                else
                {
                    ForceCursorMovement(StartTerrain, GridOffset);
                }

                Terrain ExitTerrain = GetTeleporterExit(CursorTerrain);
                if (ExitTerrain != null)
                {
                    PlaceCursor(ExitTerrain);
                }
            }

            if (ActiveInputManager.InputLButtonPressed())
            {
                if (ListPlayer[ActivePlayerIndex].ListSquad.Count == 0)
                    return CursorMoved;

                int UnitIndex = 0;
                if (ActiveSquad != null)
                    UnitIndex = ListPlayer[ActivePlayerIndex].ListSquad.IndexOf(ActiveSquad);

                int StartIndex = UnitIndex;
                bool UnmovedSquadFound = false;

                do
                {
                    ++UnitIndex;

                    if (UnitIndex >= ListPlayer[ActivePlayerIndex].ListSquad.Count)
                        UnitIndex = 0;

                    if (ListPlayer[ActivePlayerIndex].ListSquad[UnitIndex].CurrentLeader != null && ListPlayer[ActivePlayerIndex].ListSquad[UnitIndex].CanMove)
                    {
                        UnmovedSquadFound = true;
                    }
                }
                while (StartIndex != UnitIndex && !UnmovedSquadFound);

                if (!UnmovedSquadFound)
                {
                    do
                    {
                        if (++UnitIndex >= ListPlayer[ActivePlayerIndex].ListSquad.Count)
                            UnitIndex = 0;
                    }
                    while (ListPlayer[ActivePlayerIndex].ListSquad[UnitIndex].CurrentLeader == null);
                }

                ActiveSquadIndex = UnitIndex;
                CursorPosition = ActiveSquad.Position;
                CursorPositionVisible = CursorPosition;

                if (!IsOnScreen(ActiveSquad))
                {
                    PushScreen(new CenterOnSquadCutscene(CenterCamera, this, ActiveSquad.Position));
                }
            }
            else if (ActiveInputManager.InputRButtonPressed())
            {
                if (ListPlayer[ActivePlayerIndex].ListSquad.Count == 0)
                    return CursorMoved;

                int UnitIndex = 0;
                if (ActiveSquad != null)
                    UnitIndex = ListPlayer[ActivePlayerIndex].ListSquad.IndexOf(ActiveSquad);
                int StartIndex = UnitIndex;
                bool UnmovedSquadFound = false;

                do
                {
                    --UnitIndex;

                    if (UnitIndex < 0)
                        UnitIndex = ListPlayer[ActivePlayerIndex].ListSquad.Count - 1;

                    if (ListPlayer[ActivePlayerIndex].ListSquad[UnitIndex].CurrentLeader != null && ListPlayer[ActivePlayerIndex].ListSquad[UnitIndex].CanMove)
                    {
                        UnmovedSquadFound = true;
                    }
                }
                while (StartIndex != UnitIndex && !UnmovedSquadFound);

                if (!UnmovedSquadFound)
                {
                    do
                    {
                        if (--UnitIndex < 0)
                            UnitIndex = ListPlayer[ActivePlayerIndex].ListSquad.Count - 1;
                    }
                    while (ListPlayer[ActivePlayerIndex].ListSquad[UnitIndex].CurrentLeader == null);
                }

                ActiveSquadIndex = UnitIndex;
                CursorPosition = ActiveSquad.Position;
                CursorPositionVisible = CursorPosition;

                if (!IsOnScreen(ActiveSquad))
                {
                    PushScreen(new CenterOnSquadCutscene(CenterCamera, this, ActiveSquad.Position));
                }
            }
            return CursorMoved;
        }

        protected override bool CanCursorLeaveMap()
        {
            return ListPlatformMap.Count > 0;
        }

        private void PlaceCursor(Terrain DestinationTerrain)
        {
            CursorPosition = GetCenterWorldPosition(DestinationTerrain);
            CursorPositionVisible = CursorPosition;
        }

        /// <summary>
        /// The cursor goes where no unit can walk. From the edge of a map it goes to the closest one in that direction, when there are platforms.
        /// </summary>
        private void ForceCursorMovement(MovementAlgorithmTile StartTerrain, Point GridOffset)
        {
            DeathmatchMap OwnerMap = GetOwnerMap(StartTerrain);
            int NextX = Math.Max(0, Math.Min(OwnerMap.MapSize.X - 1, StartTerrain.GridPosition.X + GridOffset.X));
            int NextY = Math.Max(0, Math.Min(OwnerMap.MapSize.Y - 1, StartTerrain.GridPosition.Y + GridOffset.Y));

            if (NextX != StartTerrain.GridPosition.X || NextY != StartTerrain.GridPosition.Y)
            {
                CursorPosition = new Vector3(StartTerrain.WorldPosition.X + (NextX - StartTerrain.GridPosition.X) * TileSize.X + TileSize.X / 2,
                    StartTerrain.WorldPosition.Y + (NextY - StartTerrain.GridPosition.Y) * TileSize.Y + TileSize.Y / 2, StartTerrain.WorldPosition.Z);
                return;
            }

            Terrain ClosestTerrain = GetClosestTerrainOnOtherMap(StartTerrain, OwnerMap, GridOffset);
            if (ClosestTerrain != null)
            {
                PlaceCursor(ClosestTerrain);
            }
        }

        /// <summary>
        /// Null when no other map is in that direction.
        /// </summary>
        private Terrain GetClosestTerrainOnOtherMap(MovementAlgorithmTile StartTerrain, DeathmatchMap OwnerMap, Point Direction)
        {
            List<DeathmatchMap> ListOtherMap = new List<DeathmatchMap>(ListPlatformMap);
            ListOtherMap.Add(this);
            ListOtherMap.Remove(OwnerMap);

            Terrain ClosestTerrain = null;
            float ClosestDistance = float.MaxValue;

            foreach (DeathmatchMap OtherMap in ListOtherMap)
            {
                foreach (MapLayer ActiveLayer in OtherMap.LayerManager.ListLayer)
                {
                    foreach (Terrain ActiveTerrain in ActiveLayer.ArrayTerrain)
                    {
                        if (ActiveTerrain.TerrainTypeIndex == UnitStats.TerrainVoidIndex || ActiveTerrain.TerrainTypeIndex == UnitStats.TerrainWallIndex)
                        {
                            continue;
                        }

                        float DistanceX = ActiveTerrain.WorldPosition.X - StartTerrain.WorldPosition.X;
                        float DistanceY = ActiveTerrain.WorldPosition.Y - StartTerrain.WorldPosition.Y;
                        float DistanceForward = DistanceX * Direction.X + DistanceY * Direction.Y;
                        float DistanceSideways = Math.Abs(DistanceX * Direction.Y - DistanceY * Direction.X);
                        if (DistanceForward <= DistanceSideways)
                        {
                            continue;
                        }

                        float Distance = DistanceForward + DistanceSideways;
                        if (Distance < ClosestDistance && !IsUnderAnotherTerrain(ActiveTerrain))
                        {
                            ClosestDistance = Distance;
                            ClosestTerrain = ActiveTerrain;
                        }
                    }
                }
            }

            return ClosestTerrain;
        }

        public override Vector3 GetFinalPosition(Vector3 WorldPosition)
        {
            return GetPositionOnTerrain(WorldPosition, GetTerrain(WorldPosition));
        }

        private Vector3 GetPositionOnTerrain(Vector3 WorldPosition, Terrain ActiveTerrain)
        {
            DrawableTile ActiveTile = GetOwnerMap(ActiveTerrain).LayerManager.ListLayer[ActiveTerrain.LayerIndex].ArrayTile[ActiveTerrain.GridPosition.X, ActiveTerrain.GridPosition.Y];

            Vector2 PositionInTile = new Vector2((WorldPosition.X - ActiveTerrain.WorldPosition.X) / TileSize.X, (WorldPosition.Y - ActiveTerrain.WorldPosition.Y) / TileSize.Y);

            return WorldPosition + new Vector3(0, 0, ActiveTile.Terrain3DInfo.GetZOffset(PositionInTile, ActiveTerrain.Height) * LayerHeight);
        }

        public override Vector3 GetNextPosition(Vector3 WorldPosition, Vector3 Movement)
        {
            Vector3 NextWorldPosition = WorldPosition + Movement;
            DeathmatchMap OwnerMap = GetMapAtPosition(NextWorldPosition);
            Vector3 NextGridPosition = OwnerMap.ConvertToGridPosition(NextWorldPosition);
            float TargetZ = NextWorldPosition.Z;
            float ClosestDistance = float.MaxValue;

            for (int L = 0; L < OwnerMap.LayerManager.ListLayer.Count; L++)
            {
                Terrain ActiveTerrain = OwnerMap.GetTerrainAtGridPosition((int)NextGridPosition.X, (int)NextGridPosition.Y, L);
                if (ActiveTerrain == null || ActiveTerrain.TerrainTypeIndex == UnitStats.TerrainVoidIndex || ActiveTerrain.TerrainTypeIndex == UnitStats.TerrainWallIndex
                    || IsUnderAnotherTerrain(ActiveTerrain))
                {
                    continue;
                }

                float Distance = Math.Abs(ActiveTerrain.WorldPosition.Z - TargetZ);
                if (Distance < ClosestDistance)
                {
                    ClosestDistance = Distance;
                    NextWorldPosition.Z = ActiveTerrain.WorldPosition.Z;
                }
            }

            return NextWorldPosition;
        }

        public override Tile3D CreateTile3D(int TilesetIndex, Vector3 WorldPosition, Point Origin, Point TileSize, Point TextureSize, float PositionOffset)
        {
            Terrain ActiveTerrain = GetTerrain(WorldPosition);
            Vector3 TopFrontLeft = GetPositionOnTerrain(new Vector3(WorldPosition.X, WorldPosition.Y + TileSize.Y, WorldPosition.Z), ActiveTerrain);
            Vector3 TopFrontRight = GetPositionOnTerrain(new Vector3(WorldPosition.X + TileSize.X, WorldPosition.Y + TileSize.Y, WorldPosition.Z), ActiveTerrain);
            Vector3 TopBackLeft = GetPositionOnTerrain(new Vector3(WorldPosition.X, WorldPosition.Y, WorldPosition.Z), ActiveTerrain);
            Vector3 TopBackRight = GetPositionOnTerrain(new Vector3(WorldPosition.X + TileSize.X, WorldPosition.Y, WorldPosition.Z), ActiveTerrain);

            return Terrain3D.CreateTile3D(TilesetIndex, TopFrontLeft, TopFrontRight, TopBackLeft, TopBackRight, TileSize, Origin, TextureSize.X, TextureSize.Y, PositionOffset);
        }

        /// <summary>
        /// Used by Cutscene
        /// </summary>
        public void SpawnSquad(int PlayerIndex, Squad NewSquad, uint ID, Vector2 GridPosition, int LayerIndex)
        {
            while (ListPlayer.Count <= PlayerIndex)
            {
                Player NewPlayer = new Player("Enemy", "CPU", false, false, PlayerIndex, Color.Red);
                ListPlayer.Add(NewPlayer);
            }
            if (Content != null)
            {
                NewSquad.CurrentLeader.Unit3DSprite = new UnitMap3D(GraphicsDevice, Content.Load<Effect>("Shaders/Squad shader 3D"), NewSquad.CurrentLeader.SpriteMap, 1, 1f, 0f);
                Color OutlineColor = ListPlayer[PlayerIndex].Color;
                NewSquad.CurrentLeader.Unit3DSprite.UnitEffect3D.Parameters["OutlineColor"].SetValue(new Vector4(OutlineColor.R / 255f, OutlineColor.G / 255f, OutlineColor.B / 255f, 1));
                NewSquad.CurrentLeader.Unit3DSprite.UnitEffect3D.Parameters["World"].SetValue(_World);
                LoadUnitModels(NewSquad);
            }

            ListPlayer[PlayerIndex].IsAlive = true;

            NewSquad.Init(GlobalBattleParams.GlobalContext);
            NewSquad.StartTurn();
            ActivateAutomaticSkills(NewSquad, string.Empty);
            NewSquad.ID = ID;
            NewSquad.SetPosition(GetCenterWorldPosition(GetTerrainAtGridPosition((int)GridPosition.X, (int)GridPosition.Y, LayerIndex)));

            ListPlayer[PlayerIndex].ListSquad.Add(NewSquad);

            NewSquad.CurrentTerrainIndex = UnitStats.TerrainLandIndex;
        }

        private void LoadUnitModels(Squad NewSquad)
        {
            for (int U = 0; U < NewSquad.UnitsInSquad; U++)
            {
                if (NewSquad.At(U).Unit3DModel != null)
                {
                    NewSquad.At(U).Unit3DModel.LoadContent(GraphicsDevice, Content);
                }
            }
        }

        public override void RemoveUnit(int PlayerIndex, object UnitToRemove)
        {
            ListPlayer[ActivePlayerIndex].ListSquad.Remove((Squad)UnitToRemove);
            ListPlayer[ActivePlayerIndex].UpdateAliveStatus();
        }

        public override void AddUnit(int PlayerIndex, object UnitToAdd, Vector3 NewPosition)
        {
            Squad ActiveSquad = (Squad)UnitToAdd;
            for (int U = 0; U < ActiveSquad.UnitsInSquad; ++U)
            {
                ActiveSquad.At(U).ReinitializeMembers(GlobalBattleParams.DicUnitType[ActiveSquad.At(U).UnitTypeName]);
            }

            ActiveSquad.ReloadSkills(GlobalBattleParams.DicUnitType, GlobalBattleParams.DicRequirement, GlobalBattleParams.DicEffect, GlobalBattleParams.DicAutomaticSkillTarget, GlobalBattleParams.DicManualSkillTarget);
            ListPlayer[PlayerIndex].ListSquad.Add(ActiveSquad);
            ListPlayer[PlayerIndex].UpdateAliveStatus();
            ActiveSquad.SetPosition(new Vector3(NewPosition.X, NewPosition.Y, NewPosition.Z));

            ActiveSquad.CurrentLeader.Unit3DSprite.UnitEffect3D.Parameters["World"].SetValue(_World);
        }

        public void AddProjectile(Projectile3D NewProjectile)
        {
        }

        public override List<Vector3> GetCampaignEnemySpawnLocations()
        {
            List<Vector3> ListPossibleSpawnPoint = new List<Vector3>();

            foreach (DeathmatchMap PlatformMap in ListPlatformMap)
            {
                foreach (Vector3 SpawnGridPosition in PlatformMap.GetCampaignEnemySpawnLocations())
                {
                    ListPossibleSpawnPoint.Add(ConvertToGridPosition(PlatformMap.GetCellWorldPosition(SpawnGridPosition)));
                }
            }

            for (int L = 0; L < LayerManager.ListLayer.Count; L++)
            {
                MapLayer ActiveLayer = LayerManager.ListLayer[L];
                for (int S = 0; S < ActiveLayer.ListCampaignSpawns.Count; S++)
                {
                    if (ActiveLayer.ListCampaignSpawns[S].Tag == "E")
                    {
                        ListPossibleSpawnPoint.Add(new Vector3(ActiveLayer.ListCampaignSpawns[S].Position.X, ActiveLayer.ListCampaignSpawns[S].Position.Y, L));
                    }
                }
            }

            return ListPossibleSpawnPoint;
        }

        public override List<Vector3> GetMultiplayerSpawnLocations(int Team)
        {
            List<Vector3> ListPossibleSpawnPoint = new List<Vector3>();

            foreach (DeathmatchMap PlatformMap in ListPlatformMap)
            {
                foreach (Vector3 SpawnGridPosition in PlatformMap.GetMultiplayerSpawnLocations(Team))
                {
                    ListPossibleSpawnPoint.Add(ConvertToGridPosition(PlatformMap.GetCellWorldPosition(SpawnGridPosition)));
                }
            }

            string PlayerTag = (Team + 1).ToString();
            for (int L = 0; L < LayerManager.ListLayer.Count; L++)
            {
                MapLayer ActiveLayer = LayerManager.ListLayer[L];
                for (int S = 0; S < ActiveLayer.ListMultiplayerSpawns.Count; S++)
                {
                    if (ActiveLayer.ListMultiplayerSpawns[S].Tag == PlayerTag)
                    {
                        ListPossibleSpawnPoint.Add(new Vector3(ActiveLayer.ListMultiplayerSpawns[S].Position.X, ActiveLayer.ListMultiplayerSpawns[S].Position.Y, L));
                    }
                }
            }

            return ListPossibleSpawnPoint;
        }

        public override void SaveTemporaryMap()
        {
            FileStream FS = new FileStream("User Data/Saves/TempSave.sav", FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);

            BW.Write(BattleMapPath);
            BW.Write(typeof(DeathmatchMap).AssemblyQualifiedName);

            BW.Write(DicMapVariables.Count);
            foreach (KeyValuePair<string, double> Variables in DicMapVariables)
            {
                BW.Write(Variables.Key);
                BW.Write(Variables.Value);
            }

            BW.Write(CursorPosition.X);
            BW.Write(CursorPosition.Y);

            BW.Write(Camera2DPosition.X);
            BW.Write(Camera2DPosition.Y);

            BW.Write(ActivePlayerIndex);
            BW.Write(GameTurn);
            BW.Write(VictoryCondition);
            BW.Write(LossCondition);
            BW.Write(SkillPoint);

            BW.Write(ListBackground.Count);
            for (int B = 0; B < ListBackground.Count; ++B)
            {
                BW.Write(ListBackground[B].AnimationFullPath);
            }
            BW.Write(ListForeground.Count);
            for (int F = 0; F < ListForeground.Count; ++F)
            {
                BW.Write(ListForeground[F].AnimationFullPath);
            }

            BW.Write(sndBattleThemePath);

            BW.Write(FMODSystem.sndActiveBGMName);
            BW.Write(FMODSystem.GetPosition(FMODSystem.sndActiveBGM));

            BW.Write(ListPlayer.Count);
            foreach (Player ActivePlayer in ListPlayer)
            {
                BW.Write(ActivePlayer.Name);
                BW.Write(ActivePlayer.OnlinePlayerType);
                BW.Write(ActivePlayer.IsPlayerControlled);
                BW.Write(ActivePlayer.TeamIndex);
                BW.Write(ActivePlayer.Color.R);
                BW.Write(ActivePlayer.Color.G);
                BW.Write(ActivePlayer.Color.B);

                BW.Write(ActivePlayer.ListSquad.Count);
                foreach (Squad ActiveSquad in ActivePlayer.ListSquad)
                {
                    ActiveSquad.QuickSave(BW);
                }
            }

            for (int P = 0; P < ListPlayer.Count; P++)
            {
                for (int S = 0; S < ListPlayer[P].ListSquad.Count; S++)
                {
                    if (!ListPlayer[P].ListSquad[S].IsDead)
                    {
                        for (int U = 0; U < ListPlayer[P].ListSquad[S].UnitsInSquad; ++U)
                        {
                            for (int C = 0; C < ListPlayer[P].ListSquad[S].At(U).ArrayCharacterActive.Length; C++)
                            {
                                Character ActiveCharacter = ListPlayer[P].ListSquad[S].At(U).ArrayCharacterActive[C];
                                ActiveCharacter.Effects.QuickSave(BW);
                            }
                        }
                    }
                }
            }

            BW.Write(ListMapScript.Count);
            for (int S = 0; S < ListMapScript.Count; S++)
            {
                ListMapScript[S].Save(BW);
            }

            DataScreen.SaveProgression(BW, ListPlayer[0], PlayerRoster);

            FS.Close();
            BW.Close();
        }

        public override BattleMap LoadTemporaryMap(BinaryReader BR)
        {
            PlayerRoster = new Roster();
            PlayerRoster.LoadRoster();

            Load();

            //Initialise the ScreenSize based on the map loaded.
            ScreenSize = new Point(Constants.Width / TileSize.X, Constants.Height / TileSize.Y);

            IsInit = true;
            RequireDrawFocus = false;

            TogglePreview(true);

            int DicMapVariablesCount = BR.ReadInt32();
            DicMapVariables = new Dictionary<string, double>(DicMapVariablesCount);
            for (int i = 0; i < DicMapVariablesCount; ++i)
                DicMapVariables.Add(BR.ReadString(), BR.ReadDouble());

            CursorPosition.X = BR.ReadSingle();
            CursorPosition.Y = BR.ReadSingle();
            
            Camera2DPosition.X = BR.ReadSingle();
            Camera2DPosition.Y = BR.ReadSingle();

            ActivePlayerIndex = BR.ReadInt32();
            GameTurn = BR.ReadInt32();

            VictoryCondition = BR.ReadString();
            LossCondition = BR.ReadString();
            SkillPoint = BR.ReadString();

            ListBackground.Clear();
            int ListBackgroundCount = BR.ReadInt32();
            for (int B = 0; B < ListBackgroundCount; ++B)
            {
                ListBackground.Add(AnimationBackground.LoadAnimationBackground(BR.ReadString(), Content, GraphicsDevice));
            }

            ListForeground.Clear();
            int ListForegroundCount = BR.ReadInt32();
            for (int F = 0; F < ListForegroundCount; ++F)
            {
                ListForeground.Add(AnimationBackground.LoadAnimationBackground(BR.ReadString(), Content, GraphicsDevice));
            }

            sndBattleThemePath = BR.ReadString();
            if (!string.IsNullOrEmpty(sndBattleThemePath))
            {
                FMODSound NewBattleTheme = new FMODSound(FMODSystem, "Content/Maps/BGM/" + sndBattleThemePath);

                NewBattleTheme.SetLoop(true);
                sndBattleTheme = NewBattleTheme;
            }

            string ThemePath = BR.ReadString();
            uint ThemePosition = BR.ReadUInt32();

            if (!string.IsNullOrEmpty(ThemePath))
            {
                FMODSound NewTheme = new FMODSound(FMODSystem, "Content/Maps/BGM/" + ThemePath);
                NewTheme.SetLoop(true);
                NewTheme.PlayAsBGM();
                FMODSystem.sndActiveBGMName = ThemePath;
                NewTheme.SetPosition(ThemePosition);
            }

            Dictionary<uint, Squad> DicLoadedSquad = new Dictionary<uint, Squad>();

            int ListPlayerCount = BR.ReadInt32();
            ListPlayer = new List<Player>(ListPlayerCount);
            SharePlayersWithPlatforms();
            for (int P = 0; P < ListPlayerCount; ++P)
            {
                string ActivePlayerName = BR.ReadString();
                string ActivePlayerType = BR.ReadString();
                bool ActivePlayerIsHuman = BR.ReadBoolean();
                int ActivePlayerTeam = BR.ReadInt32();
                byte ActivePlayerColorRed = BR.ReadByte();
                byte ActivePlayerColorGreen = BR.ReadByte();
                byte ActivePlayerColorBlue = BR.ReadByte();

                Player NewPlayer = new Player(ActivePlayerName, ActivePlayerType, ActivePlayerIsHuman, false, ActivePlayerTeam,
                    Color.FromNonPremultiplied(ActivePlayerColorRed, ActivePlayerColorGreen, ActivePlayerColorBlue, 255));
                
                ListPlayer.Add(NewPlayer);

                int ActivePlayerListSquadCount = BR.ReadInt32();
                for (int S = 0; S < ActivePlayerListSquadCount; ++S)
                {
                    Squad NewSquad;
                    UInt32 ActiveSquadID = BR.ReadUInt32();
                    bool CanMove = BR.ReadBoolean();
                    int ActionsRemaining = BR.ReadInt32();
                    float ActiveSquadPositionX = BR.ReadSingle();
                    float ActiveSquadPositionY = BR.ReadSingle();
                    float ActiveSquadPositionZ = BR.ReadSingle();
                    string ActiveSquadSquadName = BR.ReadString();
                    byte ActiveSquadCurrentMovement = BR.ReadByte();
                    bool ActiveSquadIsUnderTerrain = BR.ReadBoolean();
                    bool ActiveSquadIsPlayerControlled = BR.ReadBoolean();
                    string ActiveSquadSquadAI = BR.ReadString();

                    int ActiveSquadUnitsInSquad = BR.ReadInt32();
                    int CurrentLeaderIndex = BR.ReadInt32();
                    int CurrentWingmanAIndex = BR.ReadInt32();
                    int CurrentWingmanBIndex = BR.ReadInt32();

                    Unit[] ArrayNewUnit = new Unit[ActiveSquadUnitsInSquad];
                    for (int U = 0; U < ActiveSquadUnitsInSquad; ++U)
                    {
                        string UnitTypeName = BR.ReadString();
                        string RelativePath = BR.ReadString();
                        string TeamEventID = BR.ReadString();

                        if (string.IsNullOrEmpty(TeamEventID))
                        {
                            ArrayNewUnit[U] = GlobalBattleParams.DicUnitType[UnitTypeName].FromFile(RelativePath, Content, GlobalBattleParams.DicRequirement, GlobalBattleParams.DicEffect, GlobalBattleParams.DicAutomaticSkillTarget);
                        }
                        else
                        {
                            foreach (Unit ActiveUnit in PlayerRoster.TeamUnits.GetAll())
                            {
                                if (ActiveUnit.ID == TeamEventID)
                                {
                                    ArrayNewUnit[U] = ActiveUnit;
                                    break;
                                }
                            }
                        }

                        ArrayNewUnit[U].QuickLoad(BR, Content, GlobalBattleParams.DicRequirement, GlobalBattleParams.DicEffect, GlobalBattleParams.DicAutomaticSkillTarget, GlobalBattleParams.DicManualSkillTarget);
                    }

                    NewSquad = new Squad(ActiveSquadSquadName, ArrayNewUnit[0],
                                         ArrayNewUnit.Length >= 2 ? ArrayNewUnit[1] : null,
                                         ArrayNewUnit.Length >= 3 ? ArrayNewUnit[2] : null);

                    int ListAttackedTeamCount = BR.ReadInt32();
                    NewSquad.ListAttackedTeam = new List<int>(ListAttackedTeamCount);
                    for (int U = 0; U < ListAttackedTeamCount; ++U)
                        NewSquad.ListAttackedTeam.Add(BR.ReadInt32());

                    NewSquad.SetLeader(CurrentLeaderIndex);
                    NewSquad.SetWingmanA(CurrentWingmanAIndex);
                    NewSquad.SetWingmanB(CurrentWingmanBIndex);

                    if (!CanMove)
                    {
                        NewSquad.EndTurn();
                    }

                    NewSquad.ActionsRemaining = ActionsRemaining;
                    NewSquad.SquadName = ActiveSquadSquadName;
                    NewSquad.ID = ActiveSquadID;

                    DicLoadedSquad.Add(ActiveSquadID, NewSquad);

                    if (NewSquad.CurrentLeader != null)
                    {
                        //Do not spawn squads as it will trigger effect that were already activated
                        if (Content != null)
                        {
                            NewSquad.CurrentLeader.Unit3DSprite = new UnitMap3D(GraphicsDevice, Content.Load<Effect>("Shaders/Squad shader 3D"), NewSquad.CurrentLeader.SpriteMap, 1, 1f, 0f);
                            LoadUnitModels(NewSquad);
                        }

                        if (!string.IsNullOrEmpty(ActiveSquadSquadAI))
                        {
                            NewSquad.SquadAI = new DeathmatchScripAIContainer(new DeathmatchAIInfo(this, NewSquad));
                            NewSquad.SquadAI.Load(ActiveSquadSquadAI);
                        }

                        NewPlayer.IsAlive = true;

                        ActivateAutomaticSkills(NewSquad, string.Empty);
                    }

                    NewSquad.UpdateSquad();

                    //Load the Battle Themes.
                    for (int U = 0; U < NewSquad.UnitsInSquad; ++U)
                    {
                        for (int C = NewSquad.At(U).ArrayCharacterActive.Length - 1; C >= 0; --C)
                            if (!string.IsNullOrEmpty(NewSquad.At(U).ArrayCharacterActive[C].BattleThemeName))
                                if (!Character.DicBattleTheme.ContainsKey(NewSquad.At(U).ArrayCharacterActive[C].BattleThemeName))
                                    Character.DicBattleTheme.Add(NewSquad.At(U).ArrayCharacterActive[C].BattleThemeName, new FMODSound(FMODSystem, "Content/Maps/BGM/" + NewSquad.At(U).ArrayCharacterActive[C].BattleThemeName));
                    }

                    NewSquad.CurrentTerrainIndex = ActiveSquadCurrentMovement;
                    NewSquad.IsUnderTerrain = ActiveSquadIsUnderTerrain;
                    NewSquad.IsPlayerControlled = ActiveSquadIsPlayerControlled;
                    NewSquad.SetPosition(new Vector3(ActiveSquadPositionX, ActiveSquadPositionY, ActiveSquadPositionZ));
                    NewPlayer.ListSquad.Add(NewSquad);
                }
            }

            GlobalBattleParams.GlobalQuickLoadContext.SetContext(DicLoadedSquad);

            for (int P = 0; P < ListPlayer.Count; P++)
            {
                for (int S = 0; S < ListPlayer[P].ListSquad.Count; S++)
                {
                    if (!ListPlayer[P].ListSquad[S].IsDead)
                    {
                        for (int U = 0; U < ListPlayer[P].ListSquad[S].UnitsInSquad; ++U)
                        {
                            for (int C = 0; C < ListPlayer[P].ListSquad[S].At(U).ArrayCharacterActive.Length; C++)
                            {
                                Character ActiveCharacter = ListPlayer[P].ListSquad[S].At(U).ArrayCharacterActive[C];
                                ActiveCharacter.Effects.QuickLoad(BR, Params.ActiveParser, GlobalBattleParams.DicRequirement, GlobalBattleParams.DicEffect, GlobalBattleParams.DicAutomaticSkillTarget);
                            }
                        }
                    }
                }
            }

            for (int P = 0; P < ListPlayer.Count; ++P)
            {
                for (int S = 0; S < ListPlayer[P].ListSquad.Count; ++S)
                {
                    ListPlayer[P].ListSquad[S].ReloadSkills(GlobalBattleParams.DicUnitType, GlobalBattleParams.DicRequirement, GlobalBattleParams.DicEffect, GlobalBattleParams.DicAutomaticSkillTarget, GlobalBattleParams.DicManualSkillTarget);

                }
            }

            int ListMapScriptCount = BR.ReadInt32();
            if (ListMapScript.Count != ListMapScriptCount)
                throw new Exception("An error occured while loading the map.");

            for (int S = 0; S < ListMapScript.Count; S++)
            {
                ListMapScript[S].Load(BR);
            }

            DataScreen.LoadProgression(BR, ListPlayer[0], PlayerRoster, GlobalBattleParams.DicUnitType, GlobalBattleParams.DicRequirement, GlobalBattleParams.DicEffect, GlobalBattleParams.DicAutomaticSkillTarget, GlobalBattleParams.DicManualSkillTarget);
            ListActionMenuChoice.Add(new ActionPanelPhaseChange(this));

            return this;
        }

        public override GameScreen GetMultiplayerScreen()
        {
            return new MultiplayerScreen();
        }

        public override BattleMap GetNewMap(GameModeInfo GameInfo, string ParamsID)
        {
            DeathmatchParams Params;
            DeathmatchMap NewMap;

            if (!DeathmatchParams.DicParams.TryGetValue(ParamsID, out Params))
            {
                Params = new DeathmatchParams();
                Params.ID = ParamsID;
                DeathmatchParams.DicParams.TryAdd(ParamsID, Params);
                Params.Reload(this.Params, ParamsID);
            }

            NewMap = new DeathmatchMap(GameInfo, Params);
            Params.Map = NewMap;
            return NewMap;
        }

        public override string GetMapType()
        {
            return MapType;
        }

        public override Dictionary<string, GameModeInfo> GetAvailableGameModes()
        {
            Dictionary<string, GameModeInfo> DicGameType = new Dictionary<string, GameModeInfo>();

            DicGameType.Add(CampaignGameInfo.ModeName, new CampaignGameInfo(true, null));
            DicGameType.Add(HordeGameInfo.ModeName, new HordeGameInfo(true, null));
            GameModeInfo GametypeBaseDefense = new GameModeInfo("Base Defense", "Wave survival mode, respawn at the start of each wave. Must defend a base by building turrets.", GameModeInfo.CategoryPVE, false, null);

            DicGameType.Add(DeathmatchGameInfo.ModeName, new DeathmatchGameInfo(true, null));
            DicGameType.Add(CaptureTheFlagGameInfo.ModeName, new CaptureTheFlagGameInfo(true, null));
            GameModeInfo GametypeObjective = new GameModeInfo("Objective", "One team must complete objectives while another prevent them.", GameModeInfo­.CategoryPVP, false, null);
            GameModeInfo GametypeAssault = new GameModeInfo("Assault", "Team deathmatch with limited respawns.", GameModeInfo­.CategoryPVP, false, null);
            GameModeInfo GametypeConquest = new GameModeInfo("Conquest", "Teams must fight to capture respawn bases that give them points. The starting base may or may not be capturable.", GameModeInfo­.CategoryPVP, false, null);
            GameModeInfo GametypeOnslaught = new GameModeInfo("Onslaught", "Teams must fight to capture respawn bases that give them access to the enemy base's core. Last team with a core win.", GameModeInfo­.CategoryPVP, false, null);
            DicGameType.Add(TitanGameInfo.ModeName, new TitanGameInfo(true, null));
            GameModeInfo GametypeBaseAssault = new GameModeInfo("Base Assault", "Each team has 3 bases to attack and defend. After destroying the walls with artillery you can plant a bomb to completely destroy it.", GameModeInfo­.CategoryPVP, false, null);
            GameModeInfo GametypeKingOfTheHill = new GameModeInfo("King Of The Hill", "Hold a position without enemies to win points.", GameModeInfo­.CategoryPVP, false, null);
            GameModeInfo GametypeBunny = new GameModeInfo("Bunny", "Unit that holds the flag become the bunny and gets points for kills, everyone else try to kill the bunny.", GameModeInfo­.CategoryPVP, false, null);
            GameModeInfo GametypeFreezeTag = new GameModeInfo("Freeze Tag", "Killing an enemy freeze him, when every enemies are frozen you win. Teamates can unfreeze allie by staying next to them for 2 turns.", GameModeInfo­.CategoryPVP, false, null);
            GameModeInfo GametypeJailbreak = new GameModeInfo("Jailbreak", "Killing an enemy send him to your prison, capture everyone to win. Teamates can be freed by standing on a switch.", GameModeInfo­.CategoryPVP, false, null);
            GameModeInfo GametypeMutant = new GameModeInfo("Mutant", "First kill transform you into the mutant, a unit with overpowered stats and attacks. Only the Mutant can kill or be killed.", GameModeInfo­.CategoryPVP, false, null);
            GameModeInfo GametypeProtectThaPimp = new GameModeInfo("Protect Tha Pimp", "Try to kill the enemy Pimp before it can escape. The pimp move slower and only has a 1 HKO melee attack.", GameModeInfo­.CategoryPVP, false, null);
            GameModeInfo GametypeKaiju = new GameModeInfo("Kaiju", "One player controls giant monsters while the other players use their units.", GameModeInfo­.CategoryPVP, false, null);

            return DicGameType;
        }

        public override void AddPlatform(BattleMapPlatform NewPlatform)
        {
            ListPlatform.Add(NewPlatform);
            ListPlatformMap.Add((DeathmatchMap)NewPlatform.Map);
            SharePlayersWithPlatforms();
        }

        /// <summary>
        /// A platform draws the squares under the units that stand on it.
        /// </summary>
        private void SharePlayersWithPlatforms()
        {
            foreach (DeathmatchMap PlatformMap in ListPlatformMap)
            {
                PlatformMap.ListPlayer = ListPlayer;
            }
        }

        public override void SetWorld(Matrix World)
        {
            if (World == _World)
            {
                return;
            }

            _World = World;
            InverseWorld = Matrix.Invert(World);
            LayerManager.LayerHolderDrawable.SetWorld(World);

            //Transform each cell's center so a quarter turn keeps WorldPosition on the cell's smallest corner, in pixels like an unmoved map.
            float HalfTileX = TileSize.X / 2f;
            float HalfTileY = TileSize.Y / 2f;

            for (int Z = 0; Z < LayerManager.ListLayer.Count; ++Z)
            {
                Vector3[] ArrayNewPosition = new Vector3[MapSize.X * MapSize.Y];
                for (int X = 0; X < MapSize.X; ++X)
                {
                    for (int Y = 0; Y < MapSize.Y; ++Y)
                    {
                        ArrayNewPosition[X + Y * MapSize.X] = new Vector3(X * TileSize.X + HalfTileX, (LayerManager.ListLayer[Z].ArrayTerrain[X, Y].Height + Z) * LayerHeight, Y * TileSize.Y + HalfTileY);
                    }
                }

                Vector3.Transform(ArrayNewPosition, ref World, ArrayNewPosition);

                for (int X = 0; X < MapSize.X; ++X)
                {
                    for (int Y = 0; Y < MapSize.Y; ++Y)
                    {
                        Vector3 NewPosition = ArrayNewPosition[X + Y * MapSize.X];
                        LayerManager.ListLayer[Z].ArrayTerrain[X, Y].WorldPosition = new Vector3((float)Math.Round(NewPosition.X - HalfTileX), (float)Math.Round(NewPosition.Z - HalfTileY), NewPosition.Y);
                    }
                }
            }

            for (int P = 0; P < ListPlayer.Count; P++)
            {
                //If the selected unit have the order to move, draw the possible positions it can go to.
                foreach (Squad ActiveSquad in ListPlayer[P].ListSquad)
                {
                    ActiveSquad.CurrentLeader.Unit3DSprite.UnitEffect3D.Parameters["World"].SetValue(World);
                }
            }
        }

        public override Dictionary<string, ActionPanel> GetOnlineActionPanel()
        {
            Dictionary<string, ActionPanel> DicActionPanel = new Dictionary<string, ActionPanel>();

            Assembly ActiveAssembly = ReflectionHelper.LoadPluginAssembly("Mods/Project Eternity Deathmatch Map.dll");
            if (ActiveAssembly != null)
            {
                Dictionary<string, BattleMapActionPanel> DicActionPanelMap = BattleMapActionPanel.LoadFromAssembly(ActiveAssembly, typeof(ActionPanelDeathmatch), this);
                foreach (KeyValuePair<string, BattleMapActionPanel> ActiveRequirement in DicActionPanelMap)
                {
                    DicActionPanel.Add(ActiveRequirement.Key, ActiveRequirement.Value);
                }
            }

            Dictionary<string, BattleMapActionPanel> DicActionPanelUnit = BattleMapActionPanel.LoadFromAssemblyFiles(Directory.GetFiles("Units/Deathmatch Map", "*.dll"), typeof(ActionPanelDeathmatch), this);
            foreach (KeyValuePair<string, BattleMapActionPanel> ActiveRequirement in DicActionPanelUnit)
            {
                DicActionPanel.Add(ActiveRequirement.Key, ActiveRequirement.Value);
            }

            return DicActionPanel;
        }
    }
}
