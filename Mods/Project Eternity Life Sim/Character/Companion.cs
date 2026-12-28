using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature that follows its master, such as an animal companion or a familiar. Its ancestry is its type, such as a horse, and its class its progression.
    // The master's choices define it again every time the master's unlockables are read; only the creature keeps its state, such as its Hit Points.
    // The creature's own choices, such as a horse's size, are offered to the master under the companion's name and saved with the master.
    public sealed class CharacterCompanion
    {
        // The AI profile a companion lives by in the world: it follows its master and fights beside it.
        public const string AIProfilePath = "Companion";
        public const string FollowMasterGoal = "Follow Master";
        // While it is on, the companion can't be called in a fight, as after it was sent away in haste.
        public const string CallCooldownKey = "Call Companion";
        private const float BesideMasterFeet = 5f;

        public readonly string CompanionName;
        public readonly string ClassPath;
        public readonly string AncestryPath;
        public readonly List<string> ListTraitPath;
        private readonly List<Trait> ListGivenTrait;
        private readonly Dictionary<string, string> DicSelectionByChoiceName;
        public PlayerCharacter Creature;

        public CharacterCompanion(string CompanionName, string ClassPath, string AncestryPath)
        {
            this.CompanionName = CompanionName;
            this.ClassPath = ClassPath;
            this.AncestryPath = AncestryPath;
            ListTraitPath = new List<string>();
            ListGivenTrait = new List<Trait>();
            DicSelectionByChoiceName = new Dictionary<string, string>();
        }

        // The start of the master's choice names that hold this companion's own choices.
        public string GetChoicePrefix()
        {
            return CompanionName + ": ";
        }

        public bool HasSameType(CharacterCompanion OtherCompanion)
        {
            return ClassPath == OtherCompanion.ClassPath && AncestryPath == OtherCompanion.AncestryPath;
        }

        public bool HasSameTraits(List<string> ListOtherTraitPath)
        {
            if (ListTraitPath.Count != ListOtherTraitPath.Count)
            {
                return false;
            }

            foreach (string OtherTraitPath in ListOtherTraitPath)
            {
                if (!ListTraitPath.Contains(OtherTraitPath))
                {
                    return false;
                }
            }

            return true;
        }

        public bool HasSameSelections(Dictionary<string, string> DicOtherSelectionByChoiceName)
        {
            if (DicSelectionByChoiceName.Count != DicOtherSelectionByChoiceName.Count)
            {
                return false;
            }

            foreach (KeyValuePair<string, string> OtherSelection in DicOtherSelectionByChoiceName)
            {
                string Selection;
                if (!DicSelectionByChoiceName.TryGetValue(OtherSelection.Key, out Selection) || Selection != OtherSelection.Value)
                {
                    return false;
                }
            }

            return true;
        }

        // Builds the creature the first time, then gives it the master's level, the traits the master's feats give it, such as a mature companion's,
        // and the selections the master made for it.
        public void UpdateCreature(PlayerCharacter Master, List<string> ListMasterTraitPath, Dictionary<string, string> DicCompanionSelectionByChoiceName)
        {
            bool IsNewCreature = Creature == null;
            if (IsNewCreature)
            {
                Creature = new PlayerCharacter(Master.SharedMapContex.RootMapContainer, Master.SharedMapContex.CurrentMapInfo, Vector3.Zero);
                Creature.Ancestry = new CharacterAncestry(AncestryPath, null);
                Creature.Class = new CharacterClass(ClassPath, null);
                Creature.Name = Creature.Ancestry.Name;
                Creature.Combat.Owner = Master;
                Creature.Combat.PrintedArmor = false;
            }

            foreach (Trait GivenTrait in ListGivenTrait)
            {
                Creature.Combat.ListCombatTrait.Remove(GivenTrait);
            }

            ListGivenTrait.Clear();
            ListTraitPath.Clear();
            foreach (string MasterTraitPath in ListMasterTraitPath)
            {
                Trait GivenTrait = new Trait(MasterTraitPath);
                ListGivenTrait.Add(GivenTrait);
                ListTraitPath.Add(MasterTraitPath);
                Creature.Combat.ListCombatTrait.Add(GivenTrait);
            }

            DicSelectionByChoiceName.Clear();
            foreach (KeyValuePair<string, string> CompanionSelection in DicCompanionSelectionByChoiceName)
            {
                DicSelectionByChoiceName.Add(CompanionSelection.Key, CompanionSelection.Value);
            }

            Creature.ReplaceLevelUpSelections(DicSelectionByChoiceName);

            // Not Init: a companion has no life of its own to plan, only its statistics.
            Creature.Level = Master.Level;
            Creature.UpdateStats();
            if (IsNewCreature && !Creature.LivesByMaster())
            {
                Creature.CurrentHP = Creature.MaxHP;
            }

            EquipNaturalAttacks();
            // Afterwards it prepares them with its master, each day.
            if (IsNewCreature)
            {
                Creature.Combat.PrepareSpellSlots();
            }
        }

        // The companion fights with the attacks its type gives it, such as a bear's jaws and claw.
        private void EquipNaturalAttacks()
        {
            for (int A = 0; A < Creature.ListNaturalAttack.Count; ++A)
            {
                Weapon AttackWeapon = Creature.ListNaturalAttack[A].GetWeapon();
                if (A == 0)
                {
                    Creature.Combat.Equip(AttackWeapon);
                }
                else
                {
                    Creature.Combat.Hold(AttackWeapon);
                }
            }
        }

        public bool IsInWorld()
        {
            return Creature.Movement.ResidentChunk != null;
        }

        // A companion that lives by its master's life is there while the master stands, except in a fight, where it only comes and goes when it is called or falls.
        // One a spell keeps in a small space of its own isn't there.
        public bool CanStandBeside(PlayerCharacter Master)
        {
            if (Creature.ActiveSpells.IsKeptAway())
            {
                return false;
            }

            if (!Creature.LivesByMaster())
            {
                return true;
            }

            if (Master.Combat.CombatEncounter != null)
            {
                return IsInWorld();
            }

            return Master.CurrentHP > 0;
        }

        // Places the creature beside its master, in the chunk the master stands in, and gives it the standing order to follow the master.
        public void EnterWorld(PlayerCharacter Master)
        {
            MapInfo MasterChunk = Master.Movement.ResidentChunk;
            Creature.SharedMapContex.RootMapContainer = Master.SharedMapContex.RootMapContainer;
            Creature.Combat.Side = Master.Combat.Side;
            MasterChunk.Adopt(Creature);

            Vector3 BesideMaster = Master.Position + new Vector3(PracticeMath.ToUnits(BesideMasterFeet), 0f, 0f);
            BesideMaster.Z = CombatFrame.GetStandingHeight(MasterChunk, BesideMaster);
            Creature.Movement.PlaceAt(BesideMaster);
            Creature.Movement.Body.CanJump = true;
            Creature.Movement.Body.CanWallRun = true;
            Creature.AI.AIControlled = true;
            if (!Creature.AI.HasAnyBehavior())
            {
                Creature.AI.AIProfilePath = AIProfilePath;
                Creature.AI.AIProfile = new CharacterAIProfile(AIProfilePath);
                Creature.AI.AIProfile.LoadBehaviorSets();
                Creature.AI.InitAI();
            }

            Creature.AI.SeedBelief();
            if (GameScreen.GraphicsDevice != null && Creature.Animation.BodyModel == null)
            {
                Creature.Animation.LoadSelectedBodyModel(GameScreen.GraphicsDevice);
            }

            AIBehavior FollowBehavior = Creature.AISelection.PickAIBehaviorForGoal(FollowMasterGoal);
            if (FollowBehavior != null)
            {
                AIObjective FollowOrder = new AIObjective();
                FollowOrder.GoalName = FollowMasterGoal;
                FollowOrder.ChosenBehavior = FollowBehavior;
                FollowOrder.IsStandingOrder = true;
                Creature.Orders.CommitBottom(FollowOrder);
            }
        }

        // Takes the creature out of the world with its orders, such as when the master leaves the world or makes another companion active.
        public void LeaveWorld()
        {
            ForgetOrders();
            Creature.Movement.ResidentChunk.Drop(Creature);
        }

        public void ForgetOrders()
        {
            while (Creature.Orders.TopObjective() != null)
            {
                Creature.Orders.PopTopObjective();
            }
        }

        // The creature's own choices, offered to the master under the companion's name.
        public void OfferCreatureChoices(PlayerCharacter Master)
        {
            foreach (LevelUpChoice CreatureChoice in Creature.GetOfferedLevelUpChoices())
            {
                OfferCreatureChoice(Master, CreatureChoice);
            }
        }

        // The choices of the creature whose options the master's update lists.
        public void ListCreatureOptions(PlayerCharacter Master)
        {
            foreach (LevelUpChoice CreatureChoice in Creature.GetOfferedLevelUpChoices())
            {
                if (Master.ListsLevelUpOptions(GetChoicePrefix() + CreatureChoice.Name))
                {
                    OfferCreatureChoice(Master, Creature.GetLevelUpChoice(CreatureChoice.Name));
                }
            }
        }

        private void OfferCreatureChoice(PlayerCharacter Master, LevelUpChoice CreatureChoice)
        {
            LevelUpChoice MasterChoice;
            if (CreatureChoice.UsesText)
            {
                MasterChoice = new LevelUpChoice(GetChoicePrefix() + CreatureChoice.Name, CreatureChoice.ListReservedText);
            }
            else
            {
                MasterChoice = new LevelUpChoice(GetChoicePrefix() + CreatureChoice.Name);
            }

            MasterChoice.ListOption.AddRange(CreatureChoice.ListOption);
            MasterChoice.Instruction = CreatureChoice.Instruction;
            Master.OfferLevelUpChoice(MasterChoice);
        }
    }
}
