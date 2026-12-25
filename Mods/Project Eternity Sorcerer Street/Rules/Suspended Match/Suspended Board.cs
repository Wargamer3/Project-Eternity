using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// State of a board at the start of a player's turn.
    /// </summary>
    public static class SuspendedBoard
    {
        public static void Save(BinaryWriter BW, SorcererStreetMap Map)
        {
            SaveScripts(BW, Map);
            SaveRotations(BW, Map);

            BW.Write(Map.ListPlayer.Count);
            foreach (Player MatchPlayer in Map.ListPlayer)
            {
                SuspendedPlayer.Save(BW, Map, MatchPlayer);
            }

            BW.Write(Map.DicTeam.Count);
            foreach (Team MatchTeam in Map.DicTeam.Values)
            {
                MatchTeam.Save(BW);
            }

            SuspendedTerritories.Save(BW, Map);
            foreach (Player MatchPlayer in Map.ListPlayer)
            {
                SuspendedPlayer.SaveOpponentLinks(BW, Map, MatchPlayer);
            }

            Map.SymbolEconomy.Save(BW);
            Map.ShrineEventDraw.Save(BW);
            foreach (BoardMutator ActiveMutator in Map.ListActiveMutator)
            {
                ActiveMutator.Save(BW);
            }

            SaveMatchProgress(BW, Map);
        }

        public static void Load(BinaryReader BR, SorcererStreetMap Map)
        {
            LoadScripts(BR, Map);
            LoadRotations(BR, Map);

            int PlayerCount = BR.ReadInt32();
            for (int P = 0; P < PlayerCount; ++P)
            {
                Map.AddPlayer(SuspendedPlayer.Load(BR, Map));
            }

            LoadTeams(BR, Map);
            SuspendedTerritories.Load(BR, Map);
            foreach (Player MatchPlayer in Map.ListPlayer)
            {
                SuspendedPlayer.LoadOpponentLinks(BR, Map, MatchPlayer);
            }

            Map.SymbolEconomy.Load(BR);
            Map.ShrineEventDraw.Load(BR);
            foreach (BoardMutator ActiveMutator in Map.ListActiveMutator)
            {
                ActiveMutator.Load(BR);
            }

            LoadMatchProgress(BR, Map);
            ReapplyBoardEffects(Map);
        }

        private static void SaveScripts(BinaryWriter BW, SorcererStreetMap Map)
        {
            foreach (MapScript BoardScript in Map.ListMapScript)
            {
                BoardScript.Save(BW);
            }

            BW.Write(Map.DicMapVariables.Count);
            foreach (KeyValuePair<string, double> MapVariable in Map.DicMapVariables)
            {
                BW.Write(MapVariable.Key);
                BW.Write(MapVariable.Value);
            }
        }

        private static void LoadScripts(BinaryReader BR, SorcererStreetMap Map)
        {
            foreach (MapScript BoardScript in Map.ListMapScript)
            {
                BoardScript.Load(BR);
            }

            int MapVariableCount = BR.ReadInt32();
            for (int V = 0; V < MapVariableCount; ++V)
            {
                Map.DicMapVariables.Add(BR.ReadString(), BR.ReadDouble());
            }
        }

        private static void SaveRotations(BinaryWriter BW, SorcererStreetMap Map)
        {
            foreach (BoardPlatform TurnedPlatform in Map.ListBoardPlatform)
            {
                BW.Write(TurnedPlatform.Platform.Yaw);
            }

            foreach (BattleMapRotatingModel TurnedModel in Map.ListRotatingModel)
            {
                BW.Write(TurnedModel.Yaw);
            }
        }

        private static void LoadRotations(BinaryReader BR, SorcererStreetMap Map)
        {
            foreach (BoardPlatform TurnedPlatform in Map.ListBoardPlatform)
            {
                TurnedPlatform.Platform.Yaw = BR.ReadSingle();
                TurnedPlatform.Platform.UpdateWorld();
            }

            foreach (BattleMapRotatingModel TurnedModel in Map.ListRotatingModel)
            {
                TurnedModel.Yaw = BR.ReadSingle();
            }
        }

        private static void LoadTeams(BinaryReader BR, SorcererStreetMap Map)
        {
            int TeamCount = BR.ReadInt32();
            for (int T = 0; T < TeamCount; ++T)
            {
                Team MatchTeam = new Team(BR);
                Map.DicTeam.Add(MatchTeam.TeamIndex, MatchTeam);
            }

            foreach (Player MatchPlayer in Map.ListPlayer)
            {
                Map.DicTeam[MatchPlayer.TeamIndex].ListPlayer.Add(MatchPlayer);
            }
        }

        private static void SaveMatchProgress(BinaryWriter BW, SorcererStreetMap Map)
        {
            BW.Write(Map.GameTurn);
            BW.Write(Map.ActivePlayerIndex);
            BW.Write(Map.MatchStartTime.Ticks);
            BW.Write(Map.GlobalSorcererStreetBattleContext.BattleNumber);
            BW.Write(Map.TotalCreaturesDestroyed);
            BW.Write(Map.LastDestroyedCreaturePath != null);
            if (Map.LastDestroyedCreaturePath != null)
            {
                BW.Write(Map.LastDestroyedCreaturePath);
            }

            BW.Write(Map.SpeakNewRound);
            BW.Write(Map.SpokeCurtain);
            BW.Write(Map.BoardMusicSlot);
            BW.Write(Map.HasFatigueRule);
            BW.Write(Map.NormalDiceCount);
            BW.Write(Map.NeutralMorphElement);
            Map.Weather.Save(BW);
            Map.PathSwitches.Save(BW);
            BW.Write(Map.ActiveWorldEnchant != null);
            if (Map.ActiveWorldEnchant != null)
            {
                Map.ActiveWorldEnchant.Save(BW, Map);
            }
        }

        private static void LoadMatchProgress(BinaryReader BR, SorcererStreetMap Map)
        {
            Map.GameTurn = BR.ReadInt32();
            Map.ActivePlayerIndex = BR.ReadInt32();
            Map.MatchStartTime = new DateTime(BR.ReadInt64());
            Map.GlobalSorcererStreetBattleContext.BattleNumber = BR.ReadInt32();
            Map.TotalCreaturesDestroyed = BR.ReadInt32();
            Map.GlobalSorcererStreetBattleContext.TotalCreaturesDestroyed = Map.TotalCreaturesDestroyed;
            if (BR.ReadBoolean())
            {
                Map.LastDestroyedCreaturePath = BR.ReadString();
            }

            Map.SpeakNewRound = BR.ReadBoolean();
            Map.SpokeCurtain = BR.ReadBoolean();
            Map.BoardMusicSlot = BR.ReadInt32();
            Map.HasFatigueRule = BR.ReadBoolean();
            Map.NormalDiceCount = BR.ReadInt32();
            Map.NeutralMorphElement = BR.ReadString();
            Map.Weather.Load(BR);
            Map.PreloadWeatherSounds();
            Map.PathSwitches.Load(BR);
            if (BR.ReadBoolean())
            {
                Map.ActiveWorldEnchant = new WorldEnchant(BR, Map);
            }
        }

        private static void ReapplyBoardEffects(SorcererStreetMap Map)
        {
            foreach (Player EnchantOwner in Map.ListPlayer)
            {
                EnchantHelper.ReapplyPlayerEnchant(Map, EnchantOwner);
            }

            EnchantHelper.ActivateOnCreatures(Map, Map.GlobalSorcererStreetBattleContext, Map.ListSummonedCreature);
            Map.UpdateTotalMagic();
            Map.RefreshLandBorders();
            Map.GlobalPlayerContext.SetPlayer(Map.ActivePlayerIndex, Map.ListPlayer[Map.ActivePlayerIndex]);
        }
    }
}
