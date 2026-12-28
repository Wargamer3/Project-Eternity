using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The companions a character's unlockables give, such as a ranger's animal companion or a beastmaster's several ones, and the one that is active.
    // Like spell slots, the unlockables define them again on every pass; a companion keeps its creature while its type stays the same.
    public sealed class CharacterCompanions
    {
        private readonly PlayerCharacter Master;
        public readonly List<CharacterCompanion> ListCompanion;
        private readonly List<CharacterCompanion> ListDefinedCompanion;
        // The companions no unlockable defined yet since the reading of the unlockables started. A later pass can take them back.
        private readonly List<CharacterCompanion> ListUnclaimedCompanion;
        private readonly Dictionary<string, List<string>> DicTraitPathsByCompanionName;
        public int ActiveCompanionIndex;

        public CharacterCompanions(PlayerCharacter Master)
        {
            this.Master = Master;
            ListCompanion = new List<CharacterCompanion>();
            ListDefinedCompanion = new List<CharacterCompanion>();
            ListUnclaimedCompanion = new List<CharacterCompanion>();
            DicTraitPathsByCompanionName = new Dictionary<string, List<string>>();
        }

        // The creatures that stand in the world now, beside their master.
        public List<PlayerCharacter> GetCreaturesInWorld()
        {
            List<PlayerCharacter> ListCreature = new List<PlayerCharacter>();
            foreach (CharacterCompanion OwnCompanion in ListCompanion)
            {
                if (OwnCompanion.Creature != null && OwnCompanion.IsInWorld())
                {
                    ListCreature.Add(OwnCompanion.Creature);
                }
            }

            return ListCreature;
        }

        public void ClearDefinitions()
        {
            ListDefinedCompanion.Clear();
            DicTraitPathsByCompanionName.Clear();
        }

        // A companion of this name, of the class and ancestry an unlockable gives. A second definition of the same name is ignored.
        public void DefineCompanion(string CompanionName, string ClassPath, string AncestryPath)
        {
            foreach (CharacterCompanion DefinedCompanion in ListDefinedCompanion)
            {
                if (DefinedCompanion.CompanionName == CompanionName)
                {
                    return;
                }
            }

            ListDefinedCompanion.Add(new CharacterCompanion(CompanionName, ClassPath, AncestryPath));
        }

        // A trait the master gives the companion of this name, such as Mature from the Mature Animal Companion feat.
        public void GiveCompanionTrait(string CompanionName, string TraitPath)
        {
            List<string> ListTraitPath;
            if (!DicTraitPathsByCompanionName.TryGetValue(CompanionName, out ListTraitPath))
            {
                ListTraitPath = new List<string>();
                DicTraitPathsByCompanionName.Add(CompanionName, ListTraitPath);
            }

            if (!ListTraitPath.Contains(TraitPath))
            {
                ListTraitPath.Add(TraitPath);
            }
        }

        // After a pass of the master's unlockables: builds the new companions, gives each its traits and the master's level, and drops the ones no unlockable defines anymore.
        // True when a companion changed, so the requirements that read companions are checked again.
        public bool CompletePass()
        {
            bool HasChanges = false;
            List<CharacterCompanion> ListUpdatedCompanion = new List<CharacterCompanion>();
            foreach (CharacterCompanion DefinedCompanion in ListDefinedCompanion)
            {
                CharacterCompanion LiveCompanion = GetCompanion(DefinedCompanion.CompanionName);
                if (LiveCompanion == null)
                {
                    LiveCompanion = ClaimCompanion(DefinedCompanion.CompanionName);
                }

                if (LiveCompanion == null || !LiveCompanion.HasSameType(DefinedCompanion))
                {
                    LiveCompanion = DefinedCompanion;
                }

                List<string> ListTraitPath;
                if (!DicTraitPathsByCompanionName.TryGetValue(DefinedCompanion.CompanionName, out ListTraitPath))
                {
                    ListTraitPath = new List<string>();
                }

                Dictionary<string, string> DicCompanionSelectionByChoiceName = GetCompanionSelections(LiveCompanion);
                if (LiveCompanion.Creature == null || !LiveCompanion.HasSameTraits(ListTraitPath) || !LiveCompanion.HasSameSelections(DicCompanionSelectionByChoiceName)
                    || LiveCompanion.Creature.Level != Master.Level)
                {
                    LiveCompanion.UpdateCreature(Master, ListTraitPath, DicCompanionSelectionByChoiceName);
                    HasChanges = true;
                }

                LiveCompanion.OfferCreatureChoices(Master);
                ListUpdatedCompanion.Add(LiveCompanion);
            }

            if (ListUpdatedCompanion.Count != ListCompanion.Count)
            {
                HasChanges = true;
            }

            foreach (CharacterCompanion RemovedCompanion in ListCompanion)
            {
                if (!ListUpdatedCompanion.Contains(RemovedCompanion))
                {
                    ListUnclaimedCompanion.Add(RemovedCompanion);
                }
            }

            ListCompanion.Clear();
            ListCompanion.AddRange(ListUpdatedCompanion);
            if (ActiveCompanionIndex >= ListCompanion.Count)
            {
                ActiveCompanionIndex = 0;
            }

            return HasChanges;
        }

        // Once the master's unlockables were all read: what the choices of its companions can be, for those whose options are listed.
        public void ListCreatureOptions()
        {
            foreach (CharacterCompanion LiveCompanion in ListCompanion)
            {
                LiveCompanion.ListCreatureOptions(Master);
            }
        }

        // The companion of this name an earlier pass left out, or null.
        private CharacterCompanion ClaimCompanion(string CompanionName)
        {
            foreach (CharacterCompanion UnclaimedCompanion in ListUnclaimedCompanion)
            {
                if (UnclaimedCompanion.CompanionName == CompanionName)
                {
                    ListUnclaimedCompanion.Remove(UnclaimedCompanion);
                    return UnclaimedCompanion;
                }
            }

            return null;
        }

        // Once the unlockables were all read: the companions none of them defines anymore leave the world.
        public void ReleaseUnclaimed()
        {
            foreach (CharacterCompanion ReleasedCompanion in ListUnclaimedCompanion)
            {
                if (ReleasedCompanion.IsInWorld())
                {
                    ReleasedCompanion.LeaveWorld();
                }

                if (Master.Vitality.Sharer == ReleasedCompanion.Creature)
                {
                    Master.Vitality.Sharer = null;
                }
            }

            ListUnclaimedCompanion.Clear();
        }

        // The master's selections made for this companion's own choices, under the names the companion offers them.
        private Dictionary<string, string> GetCompanionSelections(CharacterCompanion LiveCompanion)
        {
            Dictionary<string, string> DicMasterSelectionByChoiceName = new Dictionary<string, string>();
            Master.CopyLevelUpSelections(DicMasterSelectionByChoiceName);
            Dictionary<string, string> DicCompanionSelectionByChoiceName = new Dictionary<string, string>();
            string ChoicePrefix = LiveCompanion.GetChoicePrefix();
            foreach (KeyValuePair<string, string> MasterSelection in DicMasterSelectionByChoiceName)
            {
                if (MasterSelection.Key.StartsWith(ChoicePrefix, StringComparison.Ordinal))
                {
                    DicCompanionSelectionByChoiceName.Add(MasterSelection.Key.Substring(ChoicePrefix.Length), MasterSelection.Value);
                }
            }

            return DicCompanionSelectionByChoiceName;
        }

        // Once the master's own scores are known, computes again the companions' scores that follow them, such as a familiar's saves.
        public void ComputeCreatureScores()
        {
            foreach (CharacterCompanion LiveCompanion in ListCompanion)
            {
                LiveCompanion.Creature.ComputeProficiencyScores();
            }
        }

        public bool HasCompanionTrait(string CompanionName, string TraitPath)
        {
            List<string> ListTraitPath;
            return DicTraitPathsByCompanionName.TryGetValue(CompanionName, out ListTraitPath) && ListTraitPath.Contains(TraitPath);
        }

        public bool HasCreature(PlayerCharacter Creature)
        {
            return GetCompanionName(Creature).Length > 0;
        }

        // The name of the companion the creature is. Empty when it isn't one of them.
        public string GetCompanionName(PlayerCharacter Creature)
        {
            foreach (CharacterCompanion LiveCompanion in ListCompanion)
            {
                if (LiveCompanion.Creature == Creature)
                {
                    return LiveCompanion.CompanionName;
                }
            }

            return string.Empty;
        }

        // The creature left the world: it has nothing left to do there.
        public void ForgetOrdersOf(PlayerCharacter Creature)
        {
            foreach (CharacterCompanion LiveCompanion in ListCompanion)
            {
                if (LiveCompanion.Creature == Creature)
                {
                    LiveCompanion.ForgetOrders();
                }
            }
        }

        // The companion of that class, or null.
        public CharacterCompanion GetCompanionOfClass(string ClassPath)
        {
            foreach (CharacterCompanion LiveCompanion in ListCompanion)
            {
                if (LiveCompanion.ClassPath == ClassPath)
                {
                    return LiveCompanion;
                }
            }

            return null;
        }

        // Null for a creature that isn't one of the master's companions.
        public CharacterCompanion GetCompanionOfCreature(PlayerCharacter Creature)
        {
            foreach (CharacterCompanion LiveCompanion in ListCompanion)
            {
                if (LiveCompanion.Creature == Creature)
                {
                    return LiveCompanion;
                }
            }

            return null;
        }

        public CharacterCompanion GetCompanion(string CompanionName)
        {
            foreach (CharacterCompanion LiveCompanion in ListCompanion)
            {
                if (LiveCompanion.CompanionName == CompanionName)
                {
                    return LiveCompanion;
                }
            }

            return null;
        }

        // Each update of the master: the active companion stands in the world while the master does, and the other companions do not.
        public void UpdatePresence()
        {
            bool MasterIsInWorld = Master.Movement.ResidentChunk != null;
            for (int C = 0; C < ListCompanion.Count; ++C)
            {
                CharacterCompanion LiveCompanion = ListCompanion[C];
                bool IsShown = MasterIsInWorld && C == ActiveCompanionIndex && LiveCompanion.CanStandBeside(Master);
                if (IsShown && !LiveCompanion.IsInWorld())
                {
                    LiveCompanion.EnterWorld(Master);
                }
                else if (!IsShown && LiveCompanion.IsInWorld())
                {
                    LiveCompanion.LeaveWorld();
                }
            }
        }

        public bool HasActiveCompanion()
        {
            return ListCompanion.Count > 0;
        }

        public CharacterCompanion GetActiveCompanion()
        {
            return ListCompanion[ActiveCompanionIndex];
        }
    }
}
