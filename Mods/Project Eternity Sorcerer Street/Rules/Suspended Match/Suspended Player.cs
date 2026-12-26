using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Player of a suspended match. A local player keeps the inventory of its profile, so what the match gives goes to the profile.
    /// </summary>
    public static class SuspendedPlayer
    {
        public static void Save(BinaryWriter BW, SorcererStreetMap Map, Player MatchPlayer)
        {
            bool IsBot = MatchPlayer.OnlinePlayerType == OnlinePlayerBase.PlayerTypeBot;
            BW.Write(IsBot);
            if (IsBot)
            {
                CardBook PlayedBook = MatchPlayer.Inventory.ActiveBook;
                Dictionary<string, CardBook> DicBookByName = new Dictionary<string, CardBook>();
                DicBookByName.Add(PlayedBook.BookName, PlayedBook);
                new Bot(MatchPlayer.Name, MatchPlayer.Inventory.Character.Character, DicBookByName).Save(BW);
            }
            else
            {
                BW.Write(MatchPlayer.Name);
                BW.Write(MatchPlayer.Inventory.Character.Character.CharacterPath);
                BW.Write(MatchPlayer.Inventory.ActiveBook.BookName);
            }

            BW.Write(MatchPlayer.IsPlayerControlled);
            BW.Write(MatchPlayer.TeamIndex);
            BW.Write(MatchPlayer.Color.PackedValue);
            BW.Write(MatchPlayer.Gold);
            BW.Write(MatchPlayer.CompletedLaps);
            BW.Write(MatchPlayer.GamePiece.Position.X);
            BW.Write(MatchPlayer.GamePiece.Position.Y);
            BW.Write(MatchPlayer.GamePiece.Position.Z);
            BW.Write(MatchPlayer.GamePiece.Direction);
            BW.Write(MatchPlayer.ListPassedCheckpoint.Count);
            foreach (SorcererStreetMap.Checkpoints PassedCheckpoint in MatchPlayer.ListPassedCheckpoint)
            {
                BW.Write(Convert.ToByte(PassedCheckpoint));
            }

            foreach (Area SymbolArea in Map.ListArea)
            {
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    BW.Write(MatchPlayer.GetOwnedSymbols(SymbolArea, Element));
                    BW.Write(MatchPlayer.GetAnnouncedOwnedSymbols(SymbolArea, Element));
                    BW.Write(MatchPlayer.GetAnnouncedChainLevel(SymbolArea, Element));
                }
            }

            SaveCards(BW, MatchPlayer.ListCardInDeck);
            SaveCards(BW, MatchPlayer.ListRemainingCardInDeck);
            SaveCards(BW, MatchPlayer.ListCardInHand);
        }

        public static Player Load(BinaryReader BR, SorcererStreetMap Map)
        {
            Player MatchPlayer;
            if (BR.ReadBoolean())
            {
                MatchPlayer = LoadBot(BR, Map);
            }
            else
            {
                MatchPlayer = LoadLocalPlayer(BR, Map);
            }

            MatchPlayer.IsPlayerControlled = BR.ReadBoolean();
            MatchPlayer.TeamIndex = BR.ReadInt32();
            MatchPlayer.Color = new Color(BR.ReadUInt32());
            MatchPlayer.Gold = BR.ReadInt32();
            MatchPlayer.CompletedLaps = BR.ReadInt32();
            MatchPlayer.GamePiece.SetPosition(new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle()));
            MatchPlayer.GamePiece.Direction = BR.ReadSingle();
            int CheckpointCount = BR.ReadInt32();
            for (int C = 0; C < CheckpointCount; ++C)
            {
                MatchPlayer.ListPassedCheckpoint.Add((SorcererStreetMap.Checkpoints)BR.ReadByte());
            }

            foreach (Area SymbolArea in Map.ListArea)
            {
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    MatchPlayer.ChangeOwnedSymbols(SymbolArea, Element, BR.ReadInt32());
                    MatchPlayer.SetAnnouncedOwnedSymbols(SymbolArea, Element, BR.ReadInt32());
                    MatchPlayer.SetAnnouncedChainLevel(SymbolArea, Element, BR.ReadInt32());
                }
            }

            LoadCards(BR, Map, MatchPlayer.ListCardInDeck);
            LoadCards(BR, Map, MatchPlayer.ListRemainingCardInDeck);
            LoadCards(BR, Map, MatchPlayer.ListCardInHand);
            return MatchPlayer;
        }

        public static void SaveOpponentLinks(BinaryWriter BW, SorcererStreetMap Map, Player MatchPlayer)
        {
            BW.Write(Map.ListPlayer.IndexOf(MatchPlayer.LastHostileSpellUser));
            BW.Write(MatchPlayer.Enchant != null);
            if (MatchPlayer.Enchant != null)
            {
                MatchPlayer.Enchant.Save(BW, Map);
            }
        }

        public static void LoadOpponentLinks(BinaryReader BR, SorcererStreetMap Map, Player MatchPlayer)
        {
            int LastHostileSpellUserIndex = BR.ReadInt32();
            if (LastHostileSpellUserIndex >= 0)
            {
                MatchPlayer.LastHostileSpellUser = Map.ListPlayer[LastHostileSpellUserIndex];
            }

            if (BR.ReadBoolean())
            {
                MatchPlayer.Enchant = new Enchant(BR, Map);
            }
        }

        private static Player LoadLocalPlayer(BinaryReader BR, SorcererStreetMap Map)
        {
            Player ProfilePlayer = GetProfilePlayer(BR.ReadString(), Map);
            ProfilePlayer.Inventory.Character = ProfilePlayer.Inventory.DicOwnedCharacter[BR.ReadString()];
            CardBookInfo PlayedBook;
            if (ProfilePlayer.Inventory.DicOwnedBook.TryGetValue(BR.ReadString(), out PlayedBook))
            {
                ProfilePlayer.Inventory.UseBook(PlayedBook.Book);
            }

            return new Player(ProfilePlayer, Map.SorcererStreetParams, Map.Content);
        }

        private static Player GetProfilePlayer(string ProfileName, SorcererStreetMap Map)
        {
            foreach (Player LocalPlayer in PlayerManager.ListLocalPlayer)
            {
                if (LocalPlayer.Name == ProfileName)
                {
                    return LocalPlayer;
                }
            }

            Player ProfilePlayer = new Player(PlayerManager.OnlinePlayerID, ProfileName, OnlinePlayerBase.PlayerTypes.Player, false, 0, true, Color.Blue);
            PlayerManager.ListLocalPlayer.Add(ProfilePlayer);
            ProfilePlayer.LoadLocally(Map.Content);
            return ProfilePlayer;
        }

        private static Player LoadBot(BinaryReader BR, SorcererStreetMap Map)
        {
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            Bot MatchBot = new Bot(BR, Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            Player BotPlayer = new Player(PlayerManager.OnlinePlayerID, MatchBot.Name, OnlinePlayerBase.PlayerTypes.Bot, false, 0, false, Color.White);
            BotPlayer.UseBot(MatchBot);
            return BotPlayer;
        }

        private static void SaveCards(BinaryWriter BW, List<Card> ListCard)
        {
            BW.Write(ListCard.Count);
            foreach (Card SavedCard in ListCard)
            {
                BW.Write(SavedCard.CardType);
                BW.Write(SavedCard.Path);
            }
        }

        private static void LoadCards(BinaryReader BR, SorcererStreetMap Map, List<Card> ListCard)
        {
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            ListCard.Clear();
            int CardCount = BR.ReadInt32();
            for (int C = 0; C < CardCount; ++C)
            {
                string CardType = BR.ReadString();
                string CardPath = BR.ReadString();
                ListCard.Add(Card.FromType(CardType, CardPath, Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget));
            }
        }
    }
}
