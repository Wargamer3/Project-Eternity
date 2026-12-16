using System.Collections.Generic;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public partial class SorcererStreetPlayerUnlockInventory
    {
        public static class CharacterLoader
        {
            public static readonly Dictionary<string, UnlockablePlayerCharacter> DicUnlockableCharacter = new Dictionary<string, UnlockablePlayerCharacter>();

            private static readonly List<string> ListPrioritizedCharacter = new List<string>();
            private static readonly List<string> ListCharacterToLoad = new List<string>();

            public static bool HasPending
            {
                get
                {
                    return ListPrioritizedCharacter.Count > 0 || ListCharacterToLoad.Count > 0;
                }
            }

            public static void ReadUnlockHeader(string ItemPath, Dictionary<string, string> DicHeaderValues)
            {
                if (!DicUnlockableCharacter.ContainsKey(ItemPath))
                {
                    DicUnlockableCharacter.Add(ItemPath, new UnlockablePlayerCharacter(ItemPath, DicHeaderValues));
                }
                else
                {
                    DicUnlockableCharacter[ItemPath].ReadHeaders(DicHeaderValues);
                }
            }

            public static void EnqueueAll()
            {
                foreach (string ItemPath in DicUnlockableCharacter.Keys)
                {
                    Enqueue(ItemPath, false);
                }
            }

            public static UnlockablePlayerCharacter GetOrAdd(string ItemPath)
            {
                lock (LockObject)
                {
                    UnlockablePlayerCharacter Found;
                    if (!DicUnlockableCharacter.TryGetValue(ItemPath, out Found))
                    {
                        Found = new UnlockablePlayerCharacter(ItemPath);
                        DicUnlockableCharacter.Add(ItemPath, Found);
                        if (IsContentFileRead)
                        {
                            Enqueue(ItemPath, false);
                            AreAssetsAllLoaded = false;
                        }
                    }

                    return Found;
                }
            }

            public static void ClearPriority()
            {
                lock (LockObject)
                {
                    for (int C = 0; C < ListPrioritizedCharacter.Count; ++C)
                    {
                        string Path = ListPrioritizedCharacter[C];
                        UnlockablePlayerCharacter FoundCharacter;
                        if (DicUnlockableCharacter.TryGetValue(Path, out FoundCharacter) && FoundCharacter.CharacterToBuy != null)
                        {
                            continue;
                        }

                        if (!ListCharacterToLoad.Contains(Path))
                        {
                            ListCharacterToLoad.Add(Path);
                        }
                    }

                    ListPrioritizedCharacter.Clear();
                }
            }

            public static void Prioritize(List<UnlockablePlayerCharacter> ListCharacter)
            {
                for (int C = 0; C < ListCharacter.Count; ++C)
                {
                    Prioritize(ListCharacter[C].Path);
                }
            }

            public static void Prioritize(string Path)
            {
                lock (LockObject)
                {
                    UnlockablePlayerCharacter Found;
                    if (!DicUnlockableCharacter.TryGetValue(Path, out Found))
                    {
                        return;
                    }

                    if (Found.CharacterToBuy != null)
                    {
                        return;
                    }

                    Enqueue(Path, true);
                }
            }

            public static bool LoadNextPriority()
            {
                string Path;
                lock (LockObject)
                {
                    if (ListPrioritizedCharacter.Count == 0)
                    {
                        return false;
                    }

                    Path = ListPrioritizedCharacter[0];
                    ListPrioritizedCharacter.RemoveAt(0);
                }

                Load(Path);
                return true;
            }

            public static bool LoadNext()
            {
                string Path;
                lock (LockObject)
                {
                    if (ListCharacterToLoad.Count == 0)
                    {
                        return false;
                    }

                    Path = ListCharacterToLoad[0];
                    ListCharacterToLoad.RemoveAt(0);
                }

                Load(Path);
                return true;
            }

            private static void Enqueue(string Path, bool Priority)
            {
                UnlockablePlayerCharacter Found;
                if (DicUnlockableCharacter.TryGetValue(Path, out Found) && Found.CharacterToBuy != null)
                {
                    return;
                }

                if (ListPrioritizedCharacter.Contains(Path))
                {
                    return;
                }

                if (ListCharacterToLoad.Contains(Path))
                {
                    if (Priority)
                    {
                        ListCharacterToLoad.Remove(Path);
                        ListPrioritizedCharacter.Add(Path);
                    }

                    return;
                }

                if (Priority)
                {
                    ListPrioritizedCharacter.Add(Path);
                }
                else
                {
                    ListCharacterToLoad.Add(Path);
                }
            }

            private static void Load(string Path)
            {
                UnlockablePlayerCharacter CharacterToLoad;
                lock (LockObject)
                {
                    CharacterToLoad = DicUnlockableCharacter[Path];
                }

                PlayerCharacter LoadedCharacter = new PlayerCharacter(CharacterToLoad.Path, GameScreen.ContentFallback, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                CharacterToLoad.CharacterToBuy = LoadedCharacter;
            }
        }
    }
}
