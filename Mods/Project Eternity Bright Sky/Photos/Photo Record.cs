using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the party keeps of its photos (CInventUserData, CDC2AlbumData and CScoopDataManager): the ones it carries, the album, the ideas written in
    /// the idea book, everything it ever photographed, which makes the level, the inventions and the scoops. The game keeps the album on the memory card;
    /// here it goes with the save.
    /// </summary>
    public class PhotoRecord
    {
        public enum SubjectKinds { Idea, Person, Monster }

        public const int CarriedCount = 30;
        public const int AlbumCount = 50;
        public const int NoSlot = -1;
        private const int MaximumShutterCount = 99999;
        private const int IdeaExperience = 2;
        private const int ScoopExperience = 5;
        private const int LevelExperience = 100;

        public readonly Photo[] ArrayPhoto;
        public readonly Photo[] ArrayAlbum;

        /// <summary>
        /// The idea book, in the order the ideas were written.
        /// </summary>
        public readonly List<int> ListBookIdea;

        /// <summary>
        /// The inventions, in the order they were made up.
        /// </summary>
        public readonly List<int> ListInvention;

        /// <summary>
        /// The scoops the memo tells of, and those the party has.
        /// </summary>
        public readonly List<int> ListKnownScoop;
        public readonly List<int> ListObtainedScoop;
        private readonly List<int> ListPhotographedIdea;
        /// <summary>
        /// What Donny gave for the photographer's levels.
        /// </summary>
        public readonly List<int> ListTakenPrize;

        public int ShutterCount;

        public PhotoRecord()
        {
            ArrayPhoto = new Photo[CarriedCount];
            ArrayAlbum = new Photo[AlbumCount];
            ListBookIdea = new List<int>();
            ListInvention = new List<int>();
            ListKnownScoop = new List<int>();
            ListObtainedScoop = new List<int>();
            ListTakenPrize = new List<int>();
            ListPhotographedIdea = new List<int>();
            ShutterCount = 0;
        }

        public static int GetFreeSlot(Photo[] ArraySlot)
        {
            return Array.IndexOf(ArraySlot, null);
        }

        public static int CountPhotos(Photo[] ArraySlot)
        {
            int PhotoCount = 0;
            foreach (Photo ActivePhoto in ArraySlot)
            {
                if (ActivePhoto != null)
                {
                    ++PhotoCount;
                }
            }

            return PhotoCount;
        }

        public static void Erase(Photo[] ArraySlot, int Slot)
        {
            if (ArraySlot[Slot] != null)
            {
                ArraySlot[Slot].Dispose();
                ArraySlot[Slot] = null;
            }
        }

        /// <summary>
        /// SetTookPhotoData and LevelCheck for a photo of something with a name. True when the photographer's level went up.
        /// </summary>
        public bool CountShot(Photo NewPhoto)
        {
            ShutterCount = Math.Min(MaximumShutterCount, ShutterCount + 1);
            int IdeaNumber = NewPhoto.Subject.IdeaNumber;
            if (!NewPhoto.Subject.HasIdea() || ListPhotographedIdea.Contains(IdeaNumber))
            {
                return false;
            }

            int OldLevel = GetLevel();
            ListPhotographedIdea.Add(IdeaNumber);
            return GetLevel() != OldLevel;
        }

        /// <summary>
        /// The photographer's score: an idea photographed for the first time is worth less than a scoop.
        /// </summary>
        public int GetExperience()
        {
            return CountPhotographed(false) * IdeaExperience + CountPhotographed(true) * ScoopExperience;
        }

        public int GetLevel()
        {
            return GetExperience() / LevelExperience + 1;
        }

        /// <summary>
        /// CountNeta and CountScoop.
        /// </summary>
        public int CountPhotographed(bool IsScoop)
        {
            int IdeaCount = 0;
            foreach (int ActiveIdea in ListPhotographedIdea)
            {
                if (ActiveIdea >= PhotoIdea.FirstScoop == IsScoop)
                {
                    ++IdeaCount;
                }
            }

            return IdeaCount;
        }

        /// <summary>
        /// CheckInventPhoto: how many of the photos the party carries show that.
        /// </summary>
        public int CountSubject(SubjectKinds SubjectKind, int Number)
        {
            int PhotoCount = 0;
            foreach (Photo ActivePhoto in ArrayPhoto)
            {
                if (ActivePhoto == null)
                {
                    continue;
                }

                int ShownNumber = ActivePhoto.Subject.IdeaNumber;
                if (SubjectKind == SubjectKinds.Person)
                {
                    ShownNumber = ActivePhoto.Subject.PersonNumber;
                }
                else if (SubjectKind == SubjectKinds.Monster)
                {
                    ShownNumber = ActivePhoto.Subject.MonsterNumber;
                }

                if (ShownNumber == Number)
                {
                    ++PhotoCount;
                }
            }

            return PhotoCount;
        }

        /// <summary>
        /// An idea on one of the photos the party carries or in its book.
        /// </summary>
        public bool HasIdea(int IdeaNumber)
        {
            return ListBookIdea.Contains(IdeaNumber) || CountSubject(SubjectKinds.Idea, IdeaNumber) > 0;
        }

        /// <summary>
        /// CheckInventItem: the party has every idea of the invention, on photos or in its book.
        /// </summary>
        public bool HasIdeas(InventionRecipe Recipe)
        {
            foreach (int ActiveIdea in Recipe.ArrayIdea)
            {
                if (!HasIdea(ActiveIdea))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// CheckPhotoFlag: the ideas of the photos the party carries go in the idea book. False when it had them all.
        /// </summary>
        public bool WriteIdeas()
        {
            bool IsAnyNew = false;
            foreach (Photo ActivePhoto in ArrayPhoto)
            {
                if (ActivePhoto != null && ActivePhoto.Subject.HasIdea())
                {
                    IsAnyNew |= WriteIdea(ActivePhoto.Subject.IdeaNumber);
                }
            }

            return IsAnyNew;
        }

        public bool WriteIdea(int IdeaNumber)
        {
            if (ListBookIdea.Contains(IdeaNumber))
            {
                return false;
            }

            ListBookIdea.Add(IdeaNumber);
            return true;
        }

        /// <summary>
        /// PictureSeiton: the photos of a board put together, those of the subject asked for first, by its number, and the empty places last.
        /// </summary>
        public static void Sort(Photo[] ArraySlot, SubjectKinds SubjectKind, bool IsByPlace)
        {
            List<Photo> ListSorted = new List<Photo>();
            foreach (Photo ActivePhoto in ArraySlot)
            {
                if (ActivePhoto == null)
                {
                    continue;
                }

                int Place = ListSorted.Count;
                int Order = GetSortOrder(ActivePhoto, SubjectKind, IsByPlace);
                while (Place > 0 && GetSortOrder(ListSorted[Place - 1], SubjectKind, IsByPlace) > Order)
                {
                    --Place;
                }

                ListSorted.Insert(Place, ActivePhoto);
            }

            for (int P = 0; P < ArraySlot.Length; ++P)
            {
                ArraySlot[P] = null;
                if (P < ListSorted.Count)
                {
                    ArraySlot[P] = ListSorted[P];
                }
            }
        }

        private static int GetSortOrder(Photo SortedPhoto, SubjectKinds SubjectKind, bool IsByPlace)
        {
            int Number = SortedPhoto.Subject.IdeaNumber;
            if (IsByPlace)
            {
                Number = SortedPhoto.MapNumber;
            }
            else if (SubjectKind == SubjectKinds.Person)
            {
                Number = SortedPhoto.Subject.PersonNumber;
            }
            else if (SubjectKind == SubjectKinds.Monster)
            {
                Number = SortedPhoto.Subject.MonsterNumber;
            }

            if (Number < 0)
            {
                return int.MaxValue;
            }

            return Number;
        }

        /// <summary>
        /// KnowScoop: Donny's memo tells of the scoops the story came to. The number of new ones.
        /// </summary>
        public int LearnScoops(InventionTables Tables, StoryEventPlayer StoryEvents)
        {
            int NewCount = 0;
            foreach (ScoopNote ActiveNote in Tables.ListScoop)
            {
                if (!ListKnownScoop.Contains(ActiveNote.Number) && StoryEvents.GetFlag(ActiveNote.Flag) != 0)
                {
                    ListKnownScoop.Add(ActiveNote.Number);
                    ++NewCount;
                }
            }

            return NewCount;
        }

        /// <summary>
        /// CheckScoop: Donny looks at the photos and the idea book. The number of scoops he had not seen.
        /// </summary>
        public int ShowScoops(InventionTables Tables)
        {
            int NewCount = 0;
            foreach (ScoopNote ActiveNote in Tables.ListScoop)
            {
                if (HasIdea(ActiveNote.Number) && !ListObtainedScoop.Contains(ActiveNote.Number))
                {
                    ListObtainedScoop.Add(ActiveNote.Number);
                    ++NewCount;
                }
            }

            WriteIdeas();
            return NewCount;
        }

        /// <summary>
        /// PhotoCheckEnd: the photos were seen.
        /// </summary>
        public void ClearNew()
        {
            foreach (Photo ActivePhoto in ArrayPhoto)
            {
                if (ActivePhoto != null)
                {
                    ActivePhoto.IsNew = false;
                }
            }
        }

        public void Dispose()
        {
            ErasePhotos(ArrayPhoto);
            ErasePhotos(ArrayAlbum);
        }

        private static void ErasePhotos(Photo[] ArraySlot)
        {
            for (int P = 0; P < ArraySlot.Length; ++P)
            {
                Erase(ArraySlot, P);
            }
        }

        public void Save(BinaryWriter BW)
        {
            SavePhotos(BW, ArrayPhoto);
            SavePhotos(BW, ArrayAlbum);
            BrightSky2SaveData.WriteNumbers(BW, ListBookIdea);
            BrightSky2SaveData.WriteNumbers(BW, ListInvention);
            BrightSky2SaveData.WriteNumbers(BW, ListKnownScoop);
            BrightSky2SaveData.WriteNumbers(BW, ListObtainedScoop);
            BrightSky2SaveData.WriteNumbers(BW, ListTakenPrize);
            BrightSky2SaveData.WriteNumbers(BW, ListPhotographedIdea);
            BW.Write(ShutterCount);
        }

        public void Load(BinaryReader BR)
        {
            LoadPhotos(BR, ArrayPhoto);
            LoadPhotos(BR, ArrayAlbum);
            BrightSky2SaveData.ReadNumbers(BR, ListBookIdea);
            BrightSky2SaveData.ReadNumbers(BR, ListInvention);
            BrightSky2SaveData.ReadNumbers(BR, ListKnownScoop);
            BrightSky2SaveData.ReadNumbers(BR, ListObtainedScoop);
            BrightSky2SaveData.ReadNumbers(BR, ListTakenPrize);
            BrightSky2SaveData.ReadNumbers(BR, ListPhotographedIdea);
            ShutterCount = BR.ReadInt32();
        }

        private static void SavePhotos(BinaryWriter BW, Photo[] ArraySlot)
        {
            foreach (Photo ActivePhoto in ArraySlot)
            {
                BW.Write(ActivePhoto != null);
                if (ActivePhoto != null)
                {
                    ActivePhoto.Save(BW);
                }
            }
        }

        private static void LoadPhotos(BinaryReader BR, Photo[] ArraySlot)
        {
            for (int P = 0; P < ArraySlot.Length; ++P)
            {
                Erase(ArraySlot, P);
                if (BR.ReadBoolean())
                {
                    ArraySlot[P] = new Photo(BR);
                }
            }
        }
    }
}
