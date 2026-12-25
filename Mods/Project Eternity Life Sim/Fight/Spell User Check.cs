using System;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The check the user of a spell or an action makes against a creature as it uses it, as Perception to foresee a foe's moves or Intimidation to frighten it: against the DC of
    // the creature's save or of its Perception, or of a skill it is trained in when higher.
    public sealed class SpellUserCheck
    {
        public const string PerceptionDefense = "Perception";
        // The standard DC of the level of the creature.
        public const string LevelDefense = "Level";
        // The hard DC of the level of the creature.
        public const string HardLevelDefense = "Hard Level";
        private const int HardAdjustment = 2;

        private readonly PlayerCharacter SpellUser;
        // The skill the user rolls, as the content names it, and the attribute that is all an untrained user adds to it. Empty for a Perception check.
        private readonly string RolledSkill;
        private readonly PlayerCharacter.CharacterStats SkillAttribute;
        private readonly string Defense;
        // The skill of the creature whose DC counts when higher. Empty for a check against its defense only.
        private readonly string SkillProficiency;
        // A failure gives what a success does, but not a critical failure.
        private readonly bool FailureSucceeds;
        // The check is rolled once and compared to the DC of every creature, instead of rolled against each.
        private readonly bool RollsOnce;
        private CheckAgainstEachDC SharedCheck;
        // The circumstance penalty against a creature that doesn't understand what the user says. 0 for a check without words.
        public int UnknownLanguagePenalty;
        // A circumstance bonus to the check, as for a threat right after another foe fell. The best one counts.
        public int CircumstanceBonus;
        // A penalty to the check that adds to the others, as for a Sneak in plain sight.
        public int UntypedPenalty;
        // The Athletics maneuver the check is made for, as a Grapple, whose own bonuses and defenses count. Empty for any other check.
        public string ManeuverName = "";
        // The check of the maneuver has the multiple attack penalty, and counts for it.
        public bool IsAttack;
        // The maneuver takes the creature from where it stands.
        public bool MovesCreature;
        // The circumstance penalty to the check for each size the creature is larger than its user, up to two sizes, or the bonus for each size it is smaller.
        public int SizeStep;
        // The circumstance bonus to the DC of the creatures the user remembers under this name, as those it already tried to divert.
        public string WarinessMemory = "";
        public int WarinessBonus;

        public SpellUserCheck(PlayerCharacter SpellUser, string RolledSkill, PlayerCharacter.CharacterStats SkillAttribute, string Defense, string SkillProficiency, bool FailureSucceeds,
            bool RollsOnce)
        {
            this.SpellUser = SpellUser;
            this.RolledSkill = RolledSkill;
            this.SkillAttribute = SkillAttribute;
            this.Defense = Defense;
            this.SkillProficiency = SkillProficiency;
            this.FailureSucceeds = FailureSucceeds;
            this.RollsOnce = RollsOnce;
        }

        // Natural: the d20 of a check rolled once for every creature.
        public void StartRolls(int Natural)
        {
            SharedCheck = null;
            if (RollsOnce)
            {
                SharedCheck = new CheckAgainstEachDC(SpellUser, GetKind(), RolledSkill, Natural);
            }
        }

        // Natural: the d20 of a check rolled against this creature alone.
        public StrikeDegree Roll(PlayerCharacter Creature, Skirmish Fight, int Natural)
        {
            int Bonus = GetBonus(Creature);
            int Penalty = GetPenalty(Creature);
            int DifficultyClass = GetDifficultyClass(Creature);
            StrikeDegree Degree;
            if (ManeuverName.Length > 0)
            {
                Degree = LifeSimCombatOperations.RollSkillCheckAgainst(SpellUser, Creature, RolledSkill, Natural, GetManeuverBonus(Creature), Penalty, DifficultyClass, ManeuverName);
                if (IsAttack)
                {
                    SpellUser.Combat.CountAttack(Creature);
                }
            }
            else if (SharedCheck == null)
            {
                Degree = FightRoll.RollCheck(SpellUser, GetKind(), RolledSkill, Natural, Bonus, Penalty, DifficultyClass);
            }
            else
            {
                Degree = PracticeMath.Degree(SharedCheck.RollNatural(), Bonus, Penalty, DifficultyClass);
                if (SharedCheck.RerollsFailure(Degree))
                {
                    Degree = PracticeMath.Degree(SharedCheck.RollNatural(), Bonus, Penalty, DifficultyClass);
                }

                SharedCheck.NoteDegree(Degree);
            }

            Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" rolled ").AddAction(GetRollName()).AddText(" against ").AddCombatant(Creature).AddText(": ")
                .AddDegree(Degree).AddText("."));
            if (FailureSucceeds && Degree == StrikeDegree.Failure)
            {
                return StrikeDegree.Success;
            }

            return Degree;
        }

        // Once every creature is compared to the one roll, the others are asked about its worst degree.
        public void OfferResult()
        {
            if (SharedCheck != null)
            {
                SharedCheck.OfferResult();
            }
        }

        public AIDegreeOdds GetAIDegreeOdds(PlayerCharacter Creature)
        {
            AIDegreeOdds Odds = new AIDegreeOdds();
            Odds.AddRoll(GetBonus(Creature), GetPenalty(Creature), GetDifficultyClass(Creature));
            if (FailureSucceeds)
            {
                int FailingNaturals = Odds.GetNaturals(StrikeDegree.Failure);
                Odds.Add(StrikeDegree.Failure, -FailingNaturals);
                Odds.Add(StrikeDegree.Success, FailingNaturals);
            }

            return Odds;
        }

        private CheckEvent.CheckKinds GetKind()
        {
            if (RolledSkill.Length > 0)
            {
                return CheckEvent.CheckKinds.Skill;
            }

            return CheckEvent.CheckKinds.Perception;
        }

        private string GetRollName()
        {
            if (RolledSkill.Length > 0)
            {
                return RolledSkill;
            }

            return RollNames.Perception;
        }

        private int GetBonus(PlayerCharacter Creature)
        {
            if (RolledSkill.Length == 0)
            {
                return StealthRules.GetPerceptionModifier(SpellUser) + SpellUser.Combat.CircumstancePenalty(RollNames.Perception);
            }

            int MarkedBonus = SpellUser.ActiveSpells.GetExtraSkillBonusAgainst(RolledSkill, Creature);
            MarkedBonus += Math.Max(0, CircumstanceBonus - SpellUser.ActiveSpells.GetBonus("Circumstance", RolledSkill));
            if (ManeuverName.Length > 0)
            {
                return GetManeuverBonus(Creature) + MarkedBonus;
            }

            if (SpellUser.DicProficiencyLevelByName.ContainsKey(RolledSkill))
            {
                return SpellUser.Combat.GetSkillCheckModifier(RolledSkill) + MarkedBonus;
            }

            int StatusPenalty = Math.Max(SpellUser.Combat.StatusPenalty(RolledSkill), SpellUser.Combat.StatusPenalty(SkillAttribute.ToString()));
            return SpellUser.GetAttributeModifier(SkillAttribute) + SpellUser.ActiveSpells.GetSkillBonus(RolledSkill) + MarkedBonus - StatusPenalty;
        }

        private int GetManeuverBonus(PlayerCharacter Creature)
        {
            int Bonus = AthleticsManeuverRules.GetAthleticsModifier(SpellUser, null, ManeuverName);
            if (ManeuverName == RollNames.Grapple)
            {
                Bonus += SpellUser.Combat.GetStanceGrappleBonus();
            }

            int SizeDifference = Convert.ToInt32(Creature.CreatureSize.GetSize()) - Convert.ToInt32(SpellUser.CreatureSize.GetSize());
            int SizePenalty = Math.Clamp(SizeDifference, -2, 2) * SizeStep;
            if (SizePenalty < 0)
            {
                return Bonus - SizePenalty;
            }

            // The modifier has the other circumstance penalties already, and only the highest one counts.
            return Bonus - Math.Max(0, SizePenalty - SpellUser.Combat.CircumstancePenalty(RolledSkill));
        }

        private int GetPenalty(PlayerCharacter Creature)
        {
            if (ManeuverName.Length > 0)
            {
                if (IsAttack)
                {
                    return AthleticsManeuverRules.GetMultipleAttackPenalty(SpellUser, null);
                }

                return 0;
            }

            int Penalty = SpellUser.Combat.CircumstancePenalty(GetRollName());
            if (UnknownLanguagePenalty > Penalty && !SpokenLanguage.IsUnderstood(SpellUser, Creature))
            {
                Penalty = UnknownLanguagePenalty;
            }

            return Penalty + UntypedPenalty;
        }

        private int GetDifficultyClass(PlayerCharacter Creature)
        {
            if (ManeuverName.Length > 0)
            {
                int ManeuverDC = SaveDifficulty.GetManeuverDC(Creature, Defense, ManeuverName);
                if (MovesCreature)
                {
                    return Creature.Combat.GetForcedMovementDefenseDC(ManeuverDC);
                }

                return ManeuverDC;
            }

            int DifficultyClass = GetDefenseDC(Creature);
            ProficiencyLink Training;
            if (Creature.DicProficiencyLevelByName.TryGetValue(SkillProficiency, out Training))
            {
                string SkillName = SaveEffect.GetTraitName(SkillProficiency);
                int SkillModifier = Training.GetValue(Creature) + Creature.ActiveSpells.GetSkillBonus(SkillName) - Creature.Combat.StatusPenalty(SkillName)
                    - Creature.Combat.CircumstancePenalty(SkillName);
                DifficultyClass = Math.Max(DifficultyClass, 10 + SkillModifier);
            }

            if (WarinessBonus > 0 && SpellUser.Combat.RememberedCreatures.Remembers(WarinessMemory, Creature, SpellUser.SimHour))
            {
                return DifficultyClass + WarinessBonus;
            }

            return DifficultyClass;
        }

        private int GetDefenseDC(PlayerCharacter Creature)
        {
            if (Defense == PerceptionDefense)
            {
                return Creature.Combat.GetPerceptionDC() + Creature.ActiveSpells.GetExtraBonusAgainst("Status", RollNames.Perception, SpellUser);
            }

            if (Defense == LevelDefense)
            {
                return CounteractRules.GetLevelDifficulty(Creature.Level);
            }

            if (Defense == HardLevelDefense)
            {
                return CounteractRules.GetLevelDifficulty(Creature.Level) + HardAdjustment;
            }

            return SaveDifficulty.GetDC(Creature, Defense);
        }
    }
}
