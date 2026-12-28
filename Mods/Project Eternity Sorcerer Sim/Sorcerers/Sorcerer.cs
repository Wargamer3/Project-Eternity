using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The person a player is in the world and on the boards: their cards, what they won, and the world of their game.
    /// Their save is a folder with this file and that world. The body itself is a saved character of the world.
    /// </summary>
    public sealed class Sorcerer
    {
        private const string SavesPath = "User data/Saves/Sorcerer Sim";
        private const string SorcererFileName = "Sorcerer.bin";
        private const string WorldFolderName = "Overworld";
        private const string CreatureCardsFolderName = "Creature Cards/";
        private const int FirstBlankCardCount = 5;
        // Nobody needs more copies of a card in a book.
        private const int HighestUsefulCopyCount = 4;
        private const int PointsForSpareCapture = 1;
        private const string StartingWorldsPath = "Content/Sorcerer Sim/Worlds";

        public readonly string Name;
        public readonly string BodyTemplate;
        public readonly Guid BodySaveId;
        public readonly string PiecePath;
        public readonly CardPile Collection;
        // The common cards of the book. The favorite creatures know themselves whether they are in it.
        public readonly CardPile Book;
        public readonly List<FavoriteCreature> ListFavorite;
        // The favorite that walks beside them in the world. Null when they are alone.
        public FavoriteCreature Companion;
        // The boards they won at least once, relative to the folder of the boards.
        public readonly List<string> ListWonBoardPath;
        // Each try to capture a creature uses one.
        public int BlankCardCount;
        public readonly Wildlife Wildlife;
        public readonly CepterCircle Cepters;
        private readonly Dictionary<string, TournamentRecord> DicTournamentRecordByFileName;
        // The hours of the world since the game started. The shops change their cards with them.
        public double PlayedHours;
        // The same in the world and on the boards.
        public int Level;
        // Toward the next level.
        public int EXP;
        // True since they reached a level until they looked at what they can learn.
        public bool HasNewLevel;
        public int RankPoints;
        // Where they last slept, in the world. They wake up there when they fall. Zero until they sleep somewhere.
        public Vector3 RestPoint;
        public uint Money;
        // Null until they stand in their world.
        public PlayerCharacter Body;
        // Null while their companion is in its card.
        public PlayerCharacter CompanionBody;
        // What they just beat, still lying where it fell. Null the rest of the time.
        public PlayerCharacter BeatenCreature;
        // Null when no match was prepared, or when the one that was is being played. It has the cards and the money they had then: what changes them changes it too.
        private ReadyMatch NextMatch;

        // A new game. It has no save yet: CreateWorld, then Save, make one.
        public Sorcerer(string Name, StartingSorcerer Start)
        {
            this.Name = Name;
            BodyTemplate = Start.BodyTemplate;
            BodySaveId = Guid.NewGuid();
            PiecePath = Start.PiecePath;
            Book = Start.CreateBook();
            Collection = new CardPile();
            Collection.AddPile(Book);
            ListFavorite = new List<FavoriteCreature>();
            ListWonBoardPath = new List<string>();
            Wildlife = new Wildlife();
            Cepters = new CepterCircle();
            DicTournamentRecordByFileName = new Dictionary<string, TournamentRecord>();
            BlankCardCount = FirstBlankCardCount;
            Level = 1;
            EXP = 0;
            Money = 0;
        }

        // A saved game.
        public Sorcerer(string Name)
        {
            this.Name = Name;
            using FileStream FS = new FileStream(Path.Combine(GetSaveFolder(Name), SorcererFileName), FileMode.Open, FileAccess.Read);
            using BinaryReader BR = new BinaryReader(FS);
            BodyTemplate = BR.ReadString();
            BodySaveId = new Guid(BR.ReadBytes(16));
            PiecePath = BR.ReadString();
            Collection = new CardPile(BR);
            Book = new CardPile(BR);
            int FavoriteCount = BR.ReadInt32();
            ListFavorite = new List<FavoriteCreature>(FavoriteCount);
            for (int F = 0; F < FavoriteCount; F++)
            {
                ListFavorite.Add(new FavoriteCreature(BR));
            }

            // Empty when they are alone.
            Companion = GetFavorite(BR.ReadString());
            int WonBoardCount = BR.ReadInt32();
            ListWonBoardPath = new List<string>(WonBoardCount);
            for (int B = 0; B < WonBoardCount; B++)
            {
                ListWonBoardPath.Add(BR.ReadString());
            }

            Level = BR.ReadInt32();
            EXP = BR.ReadInt32();
            Money = BR.ReadUInt32();
            Wildlife = new Wildlife(BR);
            BlankCardCount = BR.ReadInt32();
            PlayedHours = BR.ReadDouble();
            Cepters = new CepterCircle(BR);
            HasNewLevel = BR.ReadBoolean();
            RankPoints = BR.ReadInt32();
            RestPoint = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
            int TournamentCount = BR.ReadInt32();
            DicTournamentRecordByFileName = new Dictionary<string, TournamentRecord>(TournamentCount);
            for (int T = 0; T < TournamentCount; T++)
            {
                string TournamentName = BR.ReadString();
                DicTournamentRecordByFileName.Add(TournamentName, new TournamentRecord(BR));
            }
        }

        // Gives the game its own copy of a starting world.
        public void CreateWorld(string StartingWorldName)
        {
            CopyFolder(Path.Combine(ContentPaths.GetReadPath(StartingWorldsPath), StartingWorldName, WorldFolderName), GetWorldFolder());
        }

        // Loads a match ahead, so it starts at once when they come to play it.
        public void PrepareMatch(MatchSetup Setup)
        {
            DropReadyMatch();
            NextMatch = new ReadyMatch(Setup, this);
        }

        public bool HasReadyMatch()
        {
            return NextMatch != null;
        }

        public bool HasReadyMatch(MatchSetup Setup)
        {
            return NextMatch != null && NextMatch.Setup.IsSame(Setup);
        }

        // The caller plays it. Takes a few seconds when it wasn't prepared.
        public ReadyMatch TakeReadyMatch(MatchSetup Setup)
        {
            if (!HasReadyMatch(Setup))
            {
                PrepareMatch(Setup);
            }

            ReadyMatch TakenMatch = NextMatch;
            NextMatch = null;
            return TakenMatch;
        }

        public void DropReadyMatch()
        {
            if (NextMatch != null)
            {
                NextMatch.Unload();
                NextMatch = null;
            }
        }

        // Written beside the last save, then put in its place, so a crash never leaves half a save.
        public void Save()
        {
            string SavePath = Path.Combine(GetSaveFolder(Name), SorcererFileName);
            string NewSavePath = SavePath + ".new";
            using (FileStream FS = new FileStream(NewSavePath, FileMode.Create, FileAccess.Write))
            using (BinaryWriter BW = new BinaryWriter(FS))
            {
                BW.Write(BodyTemplate);
                BW.Write(BodySaveId.ToByteArray());
                BW.Write(PiecePath);
                Collection.Write(BW);
                Book.Write(BW);
                BW.Write(ListFavorite.Count);
                foreach (FavoriteCreature SavedFavorite in ListFavorite)
                {
                    SavedFavorite.Write(BW);
                }

                string CompanionPath = string.Empty;
                if (Companion != null)
                {
                    CompanionPath = Companion.CardPath;
                }

                BW.Write(CompanionPath);
                BW.Write(ListWonBoardPath.Count);
                foreach (string WonBoardPath in ListWonBoardPath)
                {
                    BW.Write(WonBoardPath);
                }

                BW.Write(Level);
                BW.Write(EXP);
                BW.Write(Money);
                Wildlife.Write(BW);
                BW.Write(BlankCardCount);
                BW.Write(PlayedHours);
                Cepters.Write(BW);
                BW.Write(HasNewLevel);
                BW.Write(RankPoints);
                BW.Write(RestPoint.X);
                BW.Write(RestPoint.Y);
                BW.Write(RestPoint.Z);
                BW.Write(DicTournamentRecordByFileName.Count);
                foreach (KeyValuePair<string, TournamentRecord> SavedRecord in DicTournamentRecordByFileName)
                {
                    BW.Write(SavedRecord.Key);
                    SavedRecord.Value.Write(BW);
                }
            }

            File.Move(NewSavePath, SavePath, true);
        }

        public static List<string> GetSavedNames()
        {
            List<string> ListName = new List<string>();
            string SavesFolder = ContentPaths.GetUserPath(SavesPath);
            if (Directory.Exists(SavesFolder))
            {
                foreach (string SaveFolder in Directory.GetDirectories(SavesFolder))
                {
                    if (File.Exists(Path.Combine(SaveFolder, SorcererFileName)))
                    {
                        ListName.Add(Path.GetFileName(SaveFolder));
                    }
                }
            }

            ListName.Sort(StringComparer.OrdinalIgnoreCase);
            return ListName;
        }

        // The name itself, or the name and the first number no save uses.
        public static string GetUnusedName(string BaseName)
        {
            string UnusedName = BaseName;
            int NameNumber = 2;
            while (Directory.Exists(GetSaveFolder(UnusedName)))
            {
                UnusedName = BaseName + " " + NameNumber;
                NameNumber++;
            }

            return UnusedName;
        }

        public string GetWorldFolder()
        {
            return Path.Combine(GetSaveFolder(Name), WorldFolderName);
        }

        public void RememberWonBoard(string BoardPath)
        {
            if (!ListWonBoardPath.Contains(BoardPath))
            {
                ListWonBoardPath.Add(BoardPath);
            }
        }

        // CardPath: the folder of its card type, then its path in that folder, without its extension.
        public void ReceiveCard(string CardPath, int CopyCount)
        {
            CardResources.Prepare();
            CardPile ReceivedPile = new CardPile();
            ReceivedPile.AddCard(CardPath, CopyCount);
            Collection.AddPile(ReceivedPile);
            if (NextMatch != null)
            {
                // Its results give back the whole collection it was loaded with.
                NextMatch.AddToCollection(ReceivedPile);
            }

            Save();
        }

        // The copies that are not in their book.
        public int GetSpareCopyCount(string CardType, string CardPath)
        {
            return Collection.GetCopyCount(CardType, CardPath) - Book.GetCopyCount(CardType, CardPath);
        }

        public void BuyBlankCard(uint Price)
        {
            Money -= Price;
            BlankCardCount++;
        }

        public void BuyCard(string CardType, string CardPath, uint Price)
        {
            Money -= Price;
            Collection.AddCopies(CardType, CardPath, 1);
        }

        public void SellCard(string CardType, string CardPath, uint Price)
        {
            Money += Price;
            Collection.RemoveCopy(CardType, CardPath);
        }

        public void EarnMoney(uint Gain)
        {
            Money += Gain;
            FinishTrade();
        }

        // A new game: the body they chose already has a level of its own.
        public void StartAtLevelOfBody()
        {
            Level = Body.Level;
            HasNewLevel = true;
        }

        public void GainExperience(int Gain)
        {
            if (Level >= Experience.HighestLevel)
            {
                return;
            }

            EXP += Gain;
            Body.Logs.AddLog("You gain " + Gain + " EXP.");
            while (EXP >= Experience.LevelEXP && Level < Experience.HighestLevel)
            {
                EXP -= Experience.LevelEXP;
                Level++;
                HasNewLevel = true;
                Body.Logs.AddLog("You reach level " + Level + "! Press " + SorcererSimWorld.GrowthKey + " to choose what you learn.");
            }

            GiveLevelToBody();
            FinishTrade();
        }

        public void GiveLevelToBody()
        {
            if (Body.Level != Level)
            {
                Body.Level = Level;
                Body.UpdateStats();
                Body.HealthRecovery.RecoverFully();
            }
        }

        public TournamentRecord GetTournamentRecord(Tournament PlayedTournament)
        {
            TournamentRecord Record;
            if (!DicTournamentRecordByFileName.TryGetValue(PlayedTournament.FileName, out Record))
            {
                Record = new TournamentRecord();
                DicTournamentRecordByFileName.Add(PlayedTournament.FileName, Record);
            }

            return Record;
        }

        public CepterRank.Ranks GetRank()
        {
            return CepterRank.GetRank(RankPoints);
        }

        public void GainRankPoints(int Gain)
        {
            CepterRank.Ranks FormerRank = GetRank();
            RankPoints += Gain;
            if (GetRank() != FormerRank)
            {
                Body.Logs.AddLog("The Cepters now call you: " + GetRank() + ".");
            }

            Save();
        }

        public void PayMoney(uint Price)
        {
            Money -= Price;
            FinishTrade();
        }

        // The next match was loaded with what they owned before, and gives it back when it ends.
        public void FinishTrade()
        {
            if (NextMatch != null)
            {
                NextMatch.MatchPlayer.TakeBelongings();
            }

            Save();
        }

        // CardPath: relative to the folder of the creature cards, without its extension. Null when they have none of that kind.
        private FavoriteCreature GetFavorite(string CardPath)
        {
            foreach (FavoriteCreature OwnedFavorite in ListFavorite)
            {
                if (OwnedFavorite.CardPath == CardPath)
                {
                    return OwnedFavorite;
                }
            }

            return null;
        }

        public bool HasFavorite(string CardPath)
        {
            return GetFavorite(CardPath) != null;
        }

        // True when they own as many common cards of this creature as a book can hold.
        public bool HasEnoughCopies(string CardPath)
        {
            return Collection.GetCopyCount(SorcererStreetScreen.CreatureCard.CreatureCardType, CardPath) >= HighestUsefulCopyCount;
        }

        // The first creature of a kind becomes a favorite. The next ones are common cards, and past the last useful one, what their favorite learns from. The other paths
        // tell what the favorite is in the world.
        public void CaptureCreature(string CardPath, string BestiaryPath, string LookPath)
        {
            FavoriteCreature OwnedFavorite = GetFavorite(CardPath);
            if (OwnedFavorite != null)
            {
                if (HasEnoughCopies(CardPath))
                {
                    OwnedFavorite.EarnedPoints += PointsForSpareCapture;
                    Body.Logs.AddLog(OwnedFavorite.Name + " learned from one more of its kind: " + PointsForSpareCapture + " point to spend.");
                    Save();
                }
                else
                {
                    ReceiveCard(CreatureCardsFolderName + CardPath, 1);
                }

                return;
            }

            CardResources.Prepare();
            ListFavorite.Add(new FavoriteCreature(CardPath, BestiaryPath, LookPath));
            Save();
        }

        public List<FavoriteCreature> GetBookFavorites()
        {
            List<FavoriteCreature> ListBookFavorite = new List<FavoriteCreature>();
            foreach (FavoriteCreature OwnedFavorite in ListFavorite)
            {
                if (OwnedFavorite.IsInBook)
                {
                    ListBookFavorite.Add(OwnedFavorite);
                }
            }

            return ListBookFavorite;
        }

        public int GetBookCardCount()
        {
            return Book.GetCardCount() + GetBookFavorites().Count;
        }

        public void ChangeBook(CardPile NewBook)
        {
            Book.ReplaceWith(NewBook);
            if (NextMatch != null)
            {
                NextMatch.ChangeBook();
            }

            Save();
        }

        // Only one walks with them: the one that did goes back to its card.
        public void CallCompanion(FavoriteCreature CalledFavorite)
        {
            Companion = CalledFavorite;
            Save();
        }

        public void SendCompanionBack()
        {
            Companion = null;
            Save();
        }

        // A scene hides it, and it takes a moment to be back.
        public bool IsCompanionComing()
        {
            return Companion != null && !Companion.IsTired && CompanionBody == null;
        }

        // It comes back by itself once it is rested.
        public void TireCompanion()
        {
            Companion.IsTired = true;
            Save();
        }

        public bool HasTiredFavorite()
        {
            foreach (FavoriteCreature OwnedFavorite in ListFavorite)
            {
                if (OwnedFavorite.IsTired)
                {
                    return true;
                }
            }

            return false;
        }

        // The caller saves.
        public void RestFavorites()
        {
            foreach (FavoriteCreature OwnedFavorite in ListFavorite)
            {
                OwnedFavorite.IsTired = false;
            }
        }

        // Its points were spent, or its name changed. A match that waits has its card as it was.
        public void KeepFavorite(FavoriteCreature ChangedFavorite)
        {
            if (NextMatch != null && ChangedFavorite.IsInBook)
            {
                NextMatch.ChangeBook();
            }

            Save();
        }

        // What the results of a match gave to the player who sat at the board for them.
        public void TakeMatchGains(SorcererMatchPlayer MatchPlayer)
        {
            Collection.ReplaceWith(MatchPlayer.Inventory.GlobalBook);
            Money = MatchPlayer.Records.CurrentMoney;
        }

        private static string GetSaveFolder(string Name)
        {
            return Path.GetFullPath(Path.Combine(ContentPaths.GetUserPath(SavesPath), Name));
        }

        private static void CopyFolder(string SourceFolder, string DestinationFolder)
        {
            Directory.CreateDirectory(DestinationFolder);
            foreach (string SourceFile in Directory.GetFiles(SourceFolder))
            {
                File.Copy(SourceFile, Path.Combine(DestinationFolder, Path.GetFileName(SourceFile)));
            }

            foreach (string SourceSubfolder in Directory.GetDirectories(SourceFolder))
            {
                CopyFolder(SourceSubfolder, Path.Combine(DestinationFolder, Path.GetFileName(SourceSubfolder)));
            }
        }
    }
}
