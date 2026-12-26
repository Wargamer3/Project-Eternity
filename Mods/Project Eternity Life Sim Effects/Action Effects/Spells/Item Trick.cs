using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// An attempt to fool a scroll or a wand into casting its spell for a creature that has it on none of its lists: a check with the skill of one of the traditions of the spell against the DC of
    /// the level of the item. On a success the creature can cast from it until the end of its turn. A failure keeps it from another attempt this turn, and a critical one for a day.
    /// </summary>
    public sealed class ItemTrick
    {
        private const string CooldownPrefix = "Trick ";
        private const double CriticalFailureHours = 24d;
        private const double TurnHours = 6d / 3600d;
        private const double OutsideHours = 1d / 60d;
        private static readonly string[] ArrayTradition = new string[] { "Arcane", "Divine", "Occult", "Primal" };
        private static readonly PlayerCharacter.CharacterStats[] ArrayCastingAttribute = new PlayerCharacter.CharacterStats[]
        {
            PlayerCharacter.CharacterStats.INT, PlayerCharacter.CharacterStats.WIS, PlayerCharacter.CharacterStats.CHA,
        };

        public readonly PlayerCharacter User;
        public readonly Item FooledItem;
        public readonly Spell HeldSpell;
        public readonly int HeldRank;
        public readonly string SkillPath;
        public readonly int DifficultyClass;
        private readonly string Tradition;

        private ItemTrick(PlayerCharacter User, Item FooledItem, string Tradition, string SkillPath)
        {
            this.User = User;
            this.FooledItem = FooledItem;
            this.Tradition = Tradition;
            this.SkillPath = SkillPath;
            HeldSpell = FooledItem.GetStoredSpell();
            HeldRank = Math.Max(1, FooledItem.HeldSpellRank);
            // A wand, which casts its spell every day, is an item of a higher level than the scroll of the same spell.
            int ItemLevel = HeldRank * 2 - 1;
            if (FooledItem.UsesPerDay > 0)
            {
                ItemLevel += 2;
            }

            DifficultyClass = CounteractRules.GetLevelDifficulty(ItemLevel) + SpellRecognition.GetRarityAdjustment(HeldSpell);
        }

        // The items the creature carries, can't cast from and can still try to fool, each with its best skill for it.
        public static List<ItemTrick> GetTricks(PlayerCharacter User)
        {
            List<ItemTrick> ListTrick = new List<ItemTrick>();
            List<CharacterCapability> ListItemCapability = new List<CharacterCapability>();
            User.Inventory.CopyCarriedItemCapabilities(ListItemCapability);
            foreach (CharacterCapability ItemCapability in ListItemCapability)
            {
                Item CarriedItem = ItemCapability.SourceItem;
                if (CarriedItem == null || !CanFool(User, CarriedItem))
                {
                    continue;
                }

                ItemTrick BestTrick = GetBestTrick(User, CarriedItem);
                if (BestTrick != null)
                {
                    ListTrick.Add(BestTrick);
                }
            }

            return ListTrick;
        }

        // The spell of a scroll or a wand that can still be activated today, which the creature couldn't cast from it otherwise. A staff only works for whoever prepared it.
        private static bool CanFool(PlayerCharacter User, Item CarriedItem)
        {
            if (!CarriedItem.HasStoredSpell() || CarriedItem.IsStaff() || !CarriedItem.CanBeActivatedToday() || CarriedItem.NeedsOvercharge() || HasFailed(User, CarriedItem))
            {
                return false;
            }

            Spell StoredSpell = CarriedItem.GetStoredSpell();
            CastableSpell OwnCast = new CastableSpell(User, StoredSpell, string.Empty, CarriedItem, CarriedItem.HeldSpellRank, false);
            return StoredSpell.CastingTime != Spell.CastingTimes.Reaction && OwnCast.GetSourceName().Length == 0;
        }

        // Null when the creature is trained in the skill of none of the traditions of the spell.
        private static ItemTrick GetBestTrick(PlayerCharacter User, Item CarriedItem)
        {
            ItemTrick BestTrick = null;
            foreach (string SpellTradition in ArrayTradition)
            {
                string UsableSkillPath = User.Combat.GetUsableSkill(SpellRecognition.GetTraditionSkill(SpellTradition));
                if (!CarriedItem.GetStoredSpell().IsInTradition(SpellTradition) || User.Combat.GetSkillRank(UsableSkillPath) == Proficiency.ProficiencyRanks.None)
                {
                    continue;
                }

                ItemTrick OfferedTrick = new ItemTrick(User, CarriedItem, SpellTradition, UsableSkillPath);
                if (BestTrick == null || OfferedTrick.GetModifier() > BestTrick.GetModifier())
                {
                    BestTrick = OfferedTrick;
                }
            }

            return BestTrick;
        }

        private static string GetCooldownKey(Item CarriedItem)
        {
            return CooldownPrefix + CarriedItem.RelativePath + " " + CarriedItem.GetStoredSpell().RelativePath;
        }

        private static string GetTurnCooldownKey(Item CarriedItem)
        {
            return GetCooldownKey(CarriedItem) + " This Turn";
        }

        private static bool HasFailed(PlayerCharacter User, Item CarriedItem)
        {
            return User.Combat.HasTimedCooldown(GetCooldownKey(CarriedItem)) || User.Combat.HasTimedCooldown(GetTurnCooldownKey(CarriedItem))
                || User.Combat.HasEncounterCooldown(GetTurnCooldownKey(CarriedItem));
        }

        public int GetModifier()
        {
            return User.Combat.GetSkillCheckModifier(SkillPath);
        }

        public bool CanStillTry()
        {
            return User.Inventory.CarriesItem(FooledItem) && !HasFailed(User, FooledItem);
        }

        // Natural: the d20 of the check.
        public void Attempt(int Natural)
        {
            StrikeDegree Degree = FightRoll.RollCheck(User, CheckEvent.CheckKinds.Skill, SkillPath, Natural, GetModifier(), User.Combat.CircumstancePenalty(SkillPath), DifficultyClass);
            CombatLogLine TrickLine = new CombatLogLine().AddCombatant(User).AddText(" tries to trick ").AddAction(FooledItem.GetDisplayName()).AddText(" with " + SkillPath + ": ").AddDegree(Degree);
            Tell(TrickLine.AddText("."));
            if (Degree >= StrikeDegree.Success)
            {
                User.Combat.FooledItem = CreateFooledItem();
                return;
            }

            if (User.Combat.CombatEncounter != null)
            {
                User.Combat.StartEncounterCooldown(GetTurnCooldownKey(FooledItem), 1);
            }
            else
            {
                User.Combat.StartTimedCooldown(GetTurnCooldownKey(FooledItem), TurnHours);
            }

            if (Degree == StrikeDegree.CriticalFailure)
            {
                User.Combat.StartTimedCooldown(GetCooldownKey(FooledItem), CriticalFailureHours);
            }
        }

        private void Tell(CombatLogLine Line)
        {
            if (User.Combat.CombatEncounter != null)
            {
                User.Combat.CombatEncounter.Fight.ReportOutcome(Line);
            }
            else
            {
                User.Logs.AddLog(Line.GetPlainText());
            }
        }

        // The best of the attributes spells are cast with, and the level of the user, or the bonus of a rank below its own in the skill for a master of it.
        private TrickedItem CreateFooledItem()
        {
            PlayerCharacter.CharacterStats BestAttribute = ArrayCastingAttribute[0];
            foreach (PlayerCharacter.CharacterStats CastingAttribute in ArrayCastingAttribute)
            {
                if (User.GetAttributeModifier(CastingAttribute) > User.GetAttributeModifier(BestAttribute))
                {
                    BestAttribute = CastingAttribute;
                }
            }

            int ProficiencyBonus = User.Level;
            Proficiency.ProficiencyRanks Rank = User.Combat.GetSkillRank(SkillPath);
            if (Rank == Proficiency.ProficiencyRanks.Legendary)
            {
                ProficiencyBonus += PracticeMath.RankBonus(Proficiency.ProficiencyRanks.Expert);
            }
            else if (Rank == Proficiency.ProficiencyRanks.Master)
            {
                ProficiencyBonus += PracticeMath.RankBonus(Proficiency.ProficiencyRanks.Trained);
            }

            SpellcastingSource Source = new SpellcastingSource(Tradition, BestAttribute, SpellcastingSource.Preparations.FromKnownSpells, new List<string>());
            return new TrickedItem(FooledItem, Source, ProficiencyBonus, User.SimHour + OutsideHours);
        }
    }
}
