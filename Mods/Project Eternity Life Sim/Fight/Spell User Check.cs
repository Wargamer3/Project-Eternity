using System;
using System.Collections.Generic;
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
        private string RolledSkill;
        private readonly PlayerCharacter.CharacterStats SkillAttribute;
        private readonly string Defense;
        // The skill of the creature whose DC counts when higher. Empty for a check against its defense only.
        private readonly string SkillProficiency;
        // A failure gives what a success does, but not a critical failure.
        private readonly bool FailureSucceeds;
        // The check is rolled once and compared to the DC of every creature, instead of rolled against each.
        private readonly bool RollsOnce;
        private CheckAgainstEachDC SharedCheck;
        private readonly List<PlayerCharacter> ListComparedCreature;
        // The circumstance penalty against a creature that doesn't understand what the user says. 0 for a check without words.
        public int UnknownLanguagePenalty;
        // A circumstance bonus to the check, as for a threat right after another foe fell. The best one counts.
        public int CircumstanceBonus;
        // A penalty to the check that adds to the others, as for a Sneak in plain sight.
        public int UntypedPenalty;
        // The Athletics maneuver the check is made for, as a Grapple, whose own bonuses and defenses count. Empty for any other check.
        public string ManeuverName = "";
        // The name of the action the check is made for, as Demoralize, for the feats that answer its result.
        public string ActionName = "";
        // The check has the multiple attack penalty, and counts for it.
        public bool IsAttack;
        // How many attacks one roll against every creature counts for, once it was compared to each.
        public int SharedAttackCount;
        // The check is an attack roll with the weapon of its user, as to help an ally strike.
        public bool UsesAttackRoll;
        // The check uses the spell attack modifier of its user.
        public bool UsesSpellAttack;
        public int SpellAttackModifier;
        // The maneuver takes the creature from where it stands.
        public bool MovesCreature;
        // The circumstance penalty to the check for each size the creature is larger than its user, up to two sizes, or the bonus for each size it is smaller.
        public int SizeStep;
        // The circumstance bonus to the DC of the creatures the user remembers under this name, as those it already tried to divert.
        public string WarinessMemory = "";
        public int WarinessBonus;
        // The DC of a check made for a patient, friends included, as to treat its wounds. Null for a check against a defense of a foe.
        public SpellCheckDifficulty Difficulty;
        // The best one counts, with those of the user.
        public int ItemBonus;
        public bool SuccessIsCritical;
        // The skill that turns a critical failure into a failure, against the Perception DC of the patient. Empty for none.
        public string SofteningSkill = "";
        // The bonuses that come with the skill it is rolled with (OfferSkill).
        private int SkillCircumstanceBonus;
        private int SkillItemBonus;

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
            ListComparedCreature = new List<PlayerCharacter>();
        }

        public bool IsForPatient()
        {
            return Difficulty != null;
        }

        // Empty for a Perception check or an attack roll.
        public string GetRolledSkill()
        {
            return RolledSkill;
        }

        // The check is rolled with the other skill, and gets the bonuses that come with it, when its user is trained in it and better with it.
        public void OfferSkill(string OtherSkill, int OtherCircumstanceBonus, int OtherItemBonus)
        {
            if (!SpellUser.DicProficiencyLevelByName.ContainsKey(OtherSkill)
                || GetSkillBonus(OtherSkill, OtherCircumstanceBonus, OtherItemBonus) <= GetSkillBonus(RolledSkill, SkillCircumstanceBonus, SkillItemBonus))
            {
                return;
            }

            RolledSkill = OtherSkill;
            SkillCircumstanceBonus = OtherCircumstanceBonus;
            SkillItemBonus = OtherItemBonus;
        }

        // Natural: the d20 of a check rolled once for every creature.
        public void StartRolls(int Natural)
        {
            SharedCheck = null;
            ListComparedCreature.Clear();
            if (RollsOnce)
            {
                SharedCheck = new CheckAgainstEachDC(SpellUser, GetKind(), RolledSkill, Natural, ActionName);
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
                Degree = FightRoll.RollCheck(SpellUser, Creature, GetKind(), RolledSkill, Natural, Bonus, Penalty, DifficultyClass, ActionName);
                if (IsAttack)
                {
                    SpellUser.Combat.CountAttack(Creature);
                }
            }
            else
            {
                ListComparedCreature.Add(Creature);
                Degree = SharedCheck.GetDegree(Bonus, Penalty, DifficultyClass);
                if (SharedCheck.RerollsFailure(Degree))
                {
                    Degree = SharedCheck.GetDegree(Bonus, Penalty, DifficultyClass);
                }

                Degree = SpellUser.Combat.GetImprovedDegree(ActionName, RolledSkill, Degree);
                SharedCheck.NoteDegree(Degree);
            }

            Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" rolled ").AddAction(GetRollName()).AddText(" against ").AddCombatant(Creature).AddText(": ")
                .AddDegree(Degree).AddText("."));
            if (FailureSucceeds && Degree == StrikeDegree.Failure)
            {
                return StrikeDegree.Success;
            }

            if (Degree == StrikeDegree.Success && SuccessIsCritical)
            {
                Fight.ReportOutcome(new CombatLogLine().AddText("It becomes a ").AddDegree(StrikeDegree.CriticalSuccess).AddText("."));
                return StrikeDegree.CriticalSuccess;
            }

            if (Degree == StrikeDegree.CriticalFailure && SofteningSkill.Length > 0)
            {
                return RollSoftening(Creature, Fight);
            }

            return Degree;
        }

        // The second check of its user, who stops in time to do no harm.
        private StrikeDegree RollSoftening(PlayerCharacter Creature, Skirmish Fight)
        {
            StrikeDegree Degree = FightRoll.RollCheck(SpellUser, CheckEvent.CheckKinds.Skill, SofteningSkill, RandomHelper.Next(20) + 1, SpellUser.Combat.GetSkillCheckModifier(SofteningSkill),
                SpellUser.Combat.CircumstancePenalty(SofteningSkill), Creature.Combat.GetPerceptionDC());
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" rolled ").AddAction(SofteningSkill).AddText(" to do no harm: ").AddDegree(Degree).AddText("."));
            if (Degree >= StrikeDegree.Success)
            {
                return StrikeDegree.Failure;
            }

            return StrikeDegree.CriticalFailure;
        }

        // Once every creature is compared to the one roll, the others are asked about its worst degree.
        public void OfferResult()
        {
            if (SharedCheck == null)
            {
                return;
            }

            SharedCheck.OfferResult();
            for (int A = 0; A < SharedAttackCount && ListComparedCreature.Count > 0; A++)
            {
                SpellUser.Combat.CountAttack(ListComparedCreature[Math.Min(A, ListComparedCreature.Count - 1)]);
            }
        }

        public AIDegreeOdds GetAIDegreeOdds(PlayerCharacter Creature)
        {
            AIDegreeOdds Odds = new AIDegreeOdds();
            Odds.AddSkillRoll(SpellUser, RolledSkill, GetBonus(Creature), GetPenalty(Creature), GetDifficultyClass(Creature));
            if (FailureSucceeds)
            {
                int FailingNaturals = Odds.GetNaturals(StrikeDegree.Failure);
                Odds.Add(StrikeDegree.Failure, -FailingNaturals);
                Odds.Add(StrikeDegree.Success, FailingNaturals);
            }

            if (SuccessIsCritical)
            {
                int SucceedingNaturals = Odds.GetNaturals(StrikeDegree.Success);
                Odds.Add(StrikeDegree.Success, -SucceedingNaturals);
                Odds.Add(StrikeDegree.CriticalSuccess, SucceedingNaturals);
            }

            return Odds;
        }

        private CheckEvent.CheckKinds GetKind()
        {
            if (UsesAttackRoll || UsesSpellAttack)
            {
                return CheckEvent.CheckKinds.Attack;
            }

            if (RolledSkill.Length > 0)
            {
                return CheckEvent.CheckKinds.Skill;
            }

            return CheckEvent.CheckKinds.Perception;
        }

        private string GetRollName()
        {
            if (UsesSpellAttack)
            {
                return RollNames.SpellAttack;
            }

            if (UsesAttackRoll)
            {
                return RollNames.Attack;
            }

            if (RolledSkill.Length > 0)
            {
                return RolledSkill;
            }

            return RollNames.Perception;
        }

        private int GetBonus(PlayerCharacter Creature)
        {
            if (UsesSpellAttack)
            {
                return SpellAttackModifier;
            }

            if (UsesAttackRoll)
            {
                return GetAttackBonus();
            }

            if (RolledSkill.Length == 0)
            {
                return StealthRules.GetPerceptionModifier(SpellUser) + SpellUser.Combat.CircumstancePenalty(RollNames.Perception);
            }

            int MarkedBonus = SpellUser.ActiveSpells.GetExtraSkillBonusAgainst(RolledSkill, Creature);
            MarkedBonus += Math.Max(0, Math.Max(GetActionBonus(), SkillCircumstanceBonus) - SpellUser.ActiveSpells.GetBonus("Circumstance", RolledSkill));
            if (ManeuverName.Length > 0)
            {
                return GetManeuverBonus(Creature) + MarkedBonus;
            }

            return GetSkillModifier(RolledSkill) + MarkedBonus + GetAddedItemBonus(RolledSkill, Math.Max(ItemBonus, SkillItemBonus));
        }

        // The circumstance bonus to this check alone: the one it was given, or the one its user always has for the action, as to Aid.
        private int GetActionBonus()
        {
            if (ActionName.Length == 0)
            {
                return CircumstanceBonus;
            }

            return Math.Max(CircumstanceBonus, SpellUser.ActiveSpells.GetBonus("Circumstance", ActionName));
        }

        private int GetAttackBonus()
        {
            int AttackCircumstanceBonus = Math.Max(GetActionBonus(), SpellUser.ActiveSpells.GetBonus("Circumstance", RollNames.Attack));
            int AttackBonus = PracticeMath.AttackBonus(SpellUser, OverworldEncounter.GetEncounterStrikeWeapon(SpellUser)) + SpellUser.DayAttackBonus;
            return AttackBonus + AttackCircumstanceBonus + SpellUser.ActiveSpells.GetBonus("Status", RollNames.Attack) - SpellUser.Combat.StatusPenalty(RollNames.Attack);
        }

        // The modifier to a check with the skill and bonuses for this check alone. Only the best bonus of a kind counts.
        private int GetSkillBonus(string Skill, int AddedCircumstanceBonus, int AddedItemBonus)
        {
            return GetSkillModifier(Skill) + Math.Max(0, AddedCircumstanceBonus - SpellUser.ActiveSpells.GetBonus("Circumstance", Skill)) + GetAddedItemBonus(Skill, AddedItemBonus);
        }

        private int GetAddedItemBonus(string Skill, int AddedItemBonus)
        {
            int OwnItemBonus = Math.Max(SpellUser.GetProficiencyItemBonus(Skill), SpellUser.ActiveSpells.GetBonus("Item", Skill));
            return Math.Max(0, AddedItemBonus - OwnItemBonus);
        }

        private int GetSkillModifier(string Skill)
        {
            if (SpellUser.DicProficiencyLevelByName.ContainsKey(Skill))
            {
                if (IsAttack)
                {
                    return SpellUser.Combat.GetSkillAttackModifier(Skill);
                }

                return SpellUser.Combat.GetSkillCheckModifier(Skill);
            }

            int StatusPenalty = Math.Max(SpellUser.Combat.StatusPenalty(Skill), SpellUser.Combat.StatusPenalty(SkillAttribute.ToString()));
            return SpellUser.GetAttributeModifier(SkillAttribute) + SpellUser.Combat.GetUntrainedBonus(Skill) + SpellUser.ActiveSpells.GetSkillBonus(Skill) - StatusPenalty;
        }

        private int GetManeuverBonus(PlayerCharacter Creature)
        {
            int Bonus = AthleticsManeuverRules.GetAthleticsModifier(SpellUser, null, ManeuverName);
            if (RolledSkill != "Athletics")
            {
                Bonus = Math.Max(Bonus, GetSkillModifier(RolledSkill));
            }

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

            if (IsAttack)
            {
                Penalty += AthleticsManeuverRules.GetMultipleAttackPenalty(SpellUser, null);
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
            if (RolledSkill.Length > 0 && !IsForPatient())
            {
                DifficultyClass += Creature.ActiveSpells.GetBonus("Circumstance", RollNames.GetSkillDefense(RolledSkill));
            }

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
            if (IsForPatient() && !Difficulty.IsOwnDefense())
            {
                return Difficulty.GetDC(Creature);
            }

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
