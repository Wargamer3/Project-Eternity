using System;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Disarm, with a free hand or with a weapon that has the trait for it.
    public sealed class DisarmManeuver : EncounterWeaponAction
    {
        private const int LooseGripPenalty = 2;
        // A creature seldom spends an action to fix its grip.
        private const int LooseGripTurns = 2;
        private readonly string AthleticsProficiency;
        private readonly string DisarmTraitPath;

        public DisarmManeuver(string AthleticsProficiency, string DisarmTraitPath)
            : base(Targets.Held, ManeuverNames.Disarm)
        {
            this.AthleticsProficiency = AthleticsProficiency;
            this.DisarmTraitPath = DisarmTraitPath;
        }

        public override bool CanUse(Skirmish Fight, PlayerCharacter Character)
        {
            if (Character.Combat.IsRestrained())
            {
                return false;
            }

            return Character.Combat.CanUseTrainedAction(AthleticsProficiency) || (Character.Combat.DisarmsWithThievery && IsTrained(Character, "Thievery"));
        }

        private static bool IsTrained(PlayerCharacter Character, string SkillName)
        {
            return Character.DicProficiencyLevelByName.TryGetValue(SkillName, out ProficiencyLink Training) && Training.ProficiencyRank >= Proficiency.ProficiencyRanks.Trained;
        }

        public override bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
        {
            PlayerCharacter Target = Selection.Holder;
            // What an image holds is part of the image.
            if (Target.Combat.IsImage || !AthleticsManeuverRules.IsWithinDisarmSizeLimit(Character, Target))
            {
                return false;
            }

            return GetDisarmWeapon(Character, Target, DisarmTraitPath) != null || (AthleticsManeuverRules.HasManeuverHand(Fight, Character, RollNames.Disarm)
                && CombatFrame.Distance(Character, Target) <= OverworldEncounter.GetMeleeReachUnits(Character, Target, null));
        }

        public override int GetAIWeakening(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
        {
            return GetAIWeakening(Fight, Character, Selection.Holder, Selection.Weapon, GetDisarmWeapon(Character, Selection.Holder, DisarmTraitPath));
        }

        // What a Disarm with the weapon, or with a bare hand when it is null, is worth to the AI: the attacks the holder makes with a loose grip, and the time it loses to pick up
        // what it dropped, when that is the weapon it fights with.
        public static int GetAIWeakening(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Holder, Weapon HeldWeapon, Weapon DisarmWeapon)
        {
            if (HeldWeapon != OverworldEncounter.GetEncounterStrikeWeapon(Holder) || (DisarmWeapon == null && !AthleticsManeuverRules.HasHandForAI(Character)))
            {
                return 0;
            }

            AIDegreeOdds Odds = new AIDegreeOdds();
            int Bonus = AthleticsManeuverRules.GetDisarmModifier(Character, DisarmWeapon);
            string SkillPath = "Athletics";
            if (AthleticsManeuverRules.DisarmsWithThievery(Character, DisarmWeapon))
            {
                Bonus = AthleticsManeuverRules.GetThieveryDisarmModifier(Character, DisarmWeapon);
                SkillPath = "Thievery";
            }

            Bonus += Holder.Combat.GetWeaponGripPenalty(HeldWeapon);
            Odds.AddSkillRoll(Character, SkillPath, Bonus, AthleticsManeuverRules.GetMultipleAttackPenalty(Character, DisarmWeapon), SaveDifficulty.GetDisarmDC(Holder));
            WeakenedCreatureAI DisarmedHolder = new WeakenedCreatureAI(Fight, Character, Holder);
            if (Holder.Combat.GetWeaponGripPenalty(HeldWeapon) < LooseGripPenalty)
            {
                DisarmedHolder.AddModifier(new ActiveSpellModifier("Circumstance", -LooseGripPenalty, RollNames.Attack), LooseGripTurns);
            }

            DisarmedHolder.AddDegree(Odds.GetNaturals(StrikeDegree.Success));
            DisarmedHolder.AddWalkBack();
            DisarmedHolder.AddDegree(Odds.GetNaturals(StrikeDegree.CriticalSuccess));
            int Weakening = DisarmedHolder.GetWorth() - ManeuverWeakeningAI.GetAICriticalFailureCost(Fight, Character, Holder, Odds, "Off-Guard");
            return Math.Max(0, Weakening + Character.Combat.GetAICheckWorth(RollNames.Disarm, Odds));
        }

        public override void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection)
        {
            Weapon DisarmWeapon = GetDisarmWeapon(Character, Selection.Holder, DisarmTraitPath);
            if (DisarmWeapon == null)
            {
                AthleticsManeuverRules.FreeManeuverHand(Character, RollNames.Disarm);
            }

            Disarm(Encounter, Character, Selection.Holder, Selection.Weapon, DisarmWeapon, RandomHelper.Next(20) + 1);
        }

        // The check against the grip of the holder, made as an attack with the weapon, or without one when it is null, and what it does to the weapon held.
        public static void Disarm(OverworldEncounter Encounter, PlayerCharacter Character, PlayerCharacter Holder, Weapon HeldWeapon, Weapon DisarmWeapon, int Natural)
        {
            SpellConjuredWeapon.HurtHandler(Encounter.Fight, Character, HeldWeapon);
            string SkillName = "Athletics";
            int Bonus = AthleticsManeuverRules.GetDisarmModifier(Character, DisarmWeapon);
            bool UsesThievery = AthleticsManeuverRules.DisarmsWithThievery(Character, DisarmWeapon);
            if (UsesThievery)
            {
                SkillName = "Thievery";
                Bonus = AthleticsManeuverRules.GetThieveryDisarmModifier(Character, DisarmWeapon);
            }

            Bonus += Holder.Combat.GetWeaponGripPenalty(HeldWeapon);
            int Penalty = AthleticsManeuverRules.GetMultipleAttackPenalty(Character, DisarmWeapon);
            int DC = SaveDifficulty.GetDisarmDC(Holder);
            StrikeDegree Degree = LifeSimCombatOperations.RollSkillCheckAgainst(Character, Holder, SkillName, Natural, Bonus, Penalty, DC, RollNames.Disarm);
            Character.Combat.CountAttack(Holder);
            Encounter.Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Disarm").AddText(" on ").AddCombatant(Holder).AddText("'s ").AddAction(HeldWeapon.Name).AddText(": ").AddDegree(Degree).AddText("."));
            AthleticsManeuverRules.FinishManeuver(Encounter.Fight, Character, Holder, DisarmWeapon, Degree, RollNames.Disarm);
            ApplyDegree(Encounter, Character, Holder, HeldWeapon, Degree);
            if (UsesThievery && Degree >= StrikeDegree.Success)
            {
                Holder.Combat.GrantStrikeOpening(Character, Character, 1, 1, null);
            }
        }

        // What a Disarm of the degree does to the weapon held, or to the one who tried.
        public static void ApplyDegree(OverworldEncounter Encounter, PlayerCharacter Character, PlayerCharacter Holder, Weapon HeldWeapon, StrikeDegree Degree)
        {
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                Holder.Animation.Stagger();
                string OutcomeText = " keeps hold of ";
                if (Encounter.DropHeldWeapon(Holder, HeldWeapon))
                {
                    OutcomeText = " drops ";
                }

                Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Holder).AddText(OutcomeText).AddAction(HeldWeapon.Name).AddText("."));
            }
            else if (Degree == StrikeDegree.Success)
            {
                Holder.Combat.RaiseWeaponGripPenalty(HeldWeapon, LooseGripPenalty);
                Holder.Animation.Flinch();
            }
            else if (Degree == StrikeDegree.CriticalFailure)
            {
                Character.Combat.TakeCondition(new RollCondition
                {
                    Name = "Off-guard",
                    Flag = "Off-guard",
                    Circumstance = "AC",
                    CircumstanceValue = 2,
                    Clock = "Source",
                }, Character);
            }
        }

        // The weapon a blow can knock from the hands of the creature. One that is worn, as a gauntlet, can't be. Null for none.
        public static Weapon GetLooseWeapon(PlayerCharacter Holder)
        {
            foreach (Weapon HeldWeapon in Holder.Combat.GetHeldWeapons())
            {
                if (Holder.Combat.IsHoldingWeapon(HeldWeapon) && !WeaponGrip.IsWorn(HeldWeapon))
                {
                    return HeldWeapon;
                }
            }

            return null;
        }

        // The held weapon with the trait that reaches the target. Null for a bare hand.
        public static Weapon GetDisarmWeapon(PlayerCharacter Character, PlayerCharacter Target, string DisarmTraitPath)
        {
            return GetDisarmWeapon(Character, Target, DisarmTraitPath, 0);
        }

        // ReachBonusFeet: how much farther than the weapon the Disarm reaches, as a lunge.
        public static Weapon GetDisarmWeapon(PlayerCharacter Character, PlayerCharacter Target, string DisarmTraitPath, int ReachBonusFeet)
        {
            Weapon Equipped = Character.Combat.Weapon;
            if (CanDisarmWith(Character, Target, Equipped, DisarmTraitPath, ReachBonusFeet))
            {
                return Equipped;
            }

            Weapon Offhand = Character.Combat.OtherWeapon;
            if (CanDisarmWith(Character, Target, Offhand, DisarmTraitPath, ReachBonusFeet))
            {
                return Offhand;
            }

            return null;
        }

        private static bool CanDisarmWith(PlayerCharacter Character, PlayerCharacter Target, Weapon Attack, string DisarmTraitPath, int ReachBonusFeet)
        {
            return Attack != null && Attack.WeaponType == Weapon.WeaponTypes.Melee && Attack.HasTraitAsset(DisarmTraitPath)
                && AthleticsManeuverRules.IsWithinReach(Character, Target, Attack, ReachBonusFeet);
        }
    }
}
