using System;
using System.Collections.Generic;
using System.IO;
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
        public int Level;
        public int EXP;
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
        }

        // Gives the game its own copy of a starting world.
        public void CreateWorld(string StartingWorldName)
        {
            CopyFolder(Path.Combine(ContentPaths.GetReadPath(StartingWorldsPath), StartingWorldName, WorldFolderName), GetWorldFolder());
        }

        // Loads a match ahead, so it starts at once when they come to play it.
        public void PrepareMatch(string BoardPath)
        {
            DropReadyMatch();
            NextMatch = new ReadyMatch(BoardPath, this);
        }

        public bool HasReadyMatch()
        {
            return NextMatch != null;
        }

        public bool HasReadyMatch(string BoardPath)
        {
            return NextMatch != null && NextMatch.BoardPath == BoardPath;
        }

        // The caller plays it. Takes a few seconds when it wasn't prepared.
        public ReadyMatch TakeReadyMatch(string BoardPath)
        {
            if (!HasReadyMatch(BoardPath))
            {
                PrepareMatch(BoardPath);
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

        // The first creature of a kind becomes a favorite. The next ones are common cards. The other paths tell what the favorite is in the world.
        public void CaptureCreature(string CardPath, string BestiaryPath, string LookPath)
        {
            if (HasFavorite(CardPath))
            {
                ReceiveCard(CreatureCardsFolderName + CardPath, 1);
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
            Level = MatchPlayer.Level;
            EXP = MatchPlayer.EXP;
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
