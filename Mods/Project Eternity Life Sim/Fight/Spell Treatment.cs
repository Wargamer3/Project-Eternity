using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the check of a spell or an action does to the patient it is made for, on each degree, as Treat Wounds. Gathered from the effects of the Spell Cast moment.
    public sealed class SpellTreatment
    {
        public readonly List<TreatmentHarm> ListHarm;
        public readonly List<TreatmentHealing> ListHealing;
        public readonly List<TreatmentConditionRelief> ListConditionRelief;
        public readonly List<TreatmentLastingAction> ListLastingAction;
        // The degree at which the dying value of the patient goes up by 1. Empty for none.
        public string WorsensDyingWhen;
        // The degree at which the patient takes its persistent damage of some types, separated by |, once more. Empty for none.
        public string PersistentHarmWhen;
        public string PersistentHarmTypes;
        // The degree at which the most serious affliction of some types, separated by |, is cured. Empty for none.
        public string CuresWhen;
        public string CuredAfflictionTypes;
        // The Hit Points the treatment costs its user, which nothing reduces, whatever the degree.
        public int UserHitPointCost;

        public SpellTreatment()
        {
            ListHarm = new List<TreatmentHarm>();
            ListHealing = new List<TreatmentHealing>();
            ListConditionRelief = new List<TreatmentConditionRelief>();
            ListLastingAction = new List<TreatmentLastingAction>();
            WorsensDyingWhen = string.Empty;
            PersistentHarmWhen = string.Empty;
            PersistentHarmTypes = string.Empty;
            CuresWhen = string.Empty;
            CuredAfflictionTypes = string.Empty;
        }

        public void Clear()
        {
            ListHarm.Clear();
            ListHealing.Clear();
            ListConditionRelief.Clear();
            ListLastingAction.Clear();
            WorsensDyingWhen = string.Empty;
            PersistentHarmWhen = string.Empty;
            PersistentHarmTypes = string.Empty;
            CuresWhen = string.Empty;
            CuredAfflictionTypes = string.Empty;
            UserHitPointCost = 0;
        }

        public void AddRules(SpellTreatment AddedTreatment)
        {
            ListHarm.AddRange(AddedTreatment.ListHarm);
            ListHealing.AddRange(AddedTreatment.ListHealing);
            ListConditionRelief.AddRange(AddedTreatment.ListConditionRelief);
            ListLastingAction.AddRange(AddedTreatment.ListLastingAction);
            UserHitPointCost = Math.Max(UserHitPointCost, AddedTreatment.UserHitPointCost);
            if (AddedTreatment.WorsensDyingWhen.Length > 0)
            {
                WorsensDyingWhen = AddedTreatment.WorsensDyingWhen;
            }

            if (AddedTreatment.PersistentHarmWhen.Length > 0)
            {
                PersistentHarmWhen = AddedTreatment.PersistentHarmWhen;
                PersistentHarmTypes = AddedTreatment.PersistentHarmTypes;
            }

            if (AddedTreatment.CuresWhen.Length > 0)
            {
                CuresWhen = AddedTreatment.CuresWhen;
                CuredAfflictionTypes = AddedTreatment.CuredAfflictionTypes;
            }
        }

        public bool GivesSomething()
        {
            return ListHealing.Count > 0 || ListConditionRelief.Count > 0 || ListLastingAction.Count > 0 || CuresWhen.Length > 0;
        }

        // ListSpentTreatmentName: the treatments of conditions that helped their one patient already, among those of the same cast.
        public void ApplyTo(ActiveSpell SourceSpell, PlayerCharacter Patient, StrikeDegree Degree, List<string> ListSpentTreatmentName, Skirmish Fight)
        {
            foreach (TreatmentHarm GivenHarm in ListHarm)
            {
                if (FightRoll.ConditionMatches(GivenHarm.When, Degree))
                {
                    Harm(SourceSpell, Patient, GivenHarm, Fight);
                }
            }

            if (PersistentHarmWhen.Length > 0 && FightRoll.ConditionMatches(PersistentHarmWhen, Degree))
            {
                DealPersistentDamage(Patient, Fight);
            }

            if (WorsensDyingWhen.Length > 0 && FightRoll.ConditionMatches(WorsensDyingWhen, Degree))
            {
                WorsenDying(Patient, Fight);
            }

            Heal(SourceSpell, Patient, Degree, Fight);
            RelieveConditions(Patient, Degree, ListSpentTreatmentName, Fight);
            if (CuresWhen.Length > 0 && FightRoll.ConditionMatches(CuresWhen, Degree))
            {
                List<ActiveAffliction> ListCuredAffliction = Patient.Afflictions.GetAfflictions(CuredAfflictionTypes);
                if (ListCuredAffliction.Count > 0)
                {
                    Patient.Afflictions.Counteract(ListCuredAffliction[0], 0d, Fight);
                }
            }

            foreach (TreatmentLastingAction GivenAction in ListLastingAction)
            {
                if (FightRoll.ConditionMatches(GivenAction.When, Degree))
                {
                    LeaveAction(SourceSpell, Patient, GivenAction.ActionPath, Degree.ToString(), Fight);
                }
            }
        }

        // The treatment is paid once, however many patients it has.
        public void Pay(PlayerCharacter SpellUser, Skirmish Fight)
        {
            if (UserHitPointCost > 0)
            {
                int Lost = LifeSimCombatOperations.ApplyHurt(SpellUser, UserHitPointCost);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" loses ").AddNumber(Lost).AddText(" HP to the treatment."));
            }
        }

        // The Hit Points the AI expects it to give back to a patient, by the odds of its check.
        public int GetAIExpectedHealing(AIDegreeOdds Odds)
        {
            int WeightedHealing = 0;
            for (StrikeDegree Degree = StrikeDegree.CriticalFailure; Degree <= StrikeDegree.CriticalSuccess; Degree++)
            {
                int DegreeHealing = 0;
                foreach (TreatmentHealing GivenHealing in ListHealing)
                {
                    if (FightRoll.ConditionMatches(GivenHealing.When, Degree))
                    {
                        DegreeHealing += GivenHealing.HitPoints.GetAverage();
                    }
                }

                foreach (TreatmentHarm GivenHarm in ListHarm)
                {
                    if (FightRoll.ConditionMatches(GivenHarm.When, Degree))
                    {
                        DegreeHealing -= GivenHarm.Damage.GetAverage();
                    }
                }

                WeightedHealing += DegreeHealing * Odds.GetNaturals(Degree);
            }

            return WeightedHealing / AIDegreeOdds.NaturalCount;
        }

        private void RelieveConditions(PlayerCharacter Patient, StrikeDegree Degree, List<string> ListSpentTreatmentName, Skirmish Fight)
        {
            Dictionary<string, ConditionTreatment> DicTreatmentByName = new Dictionary<string, ConditionTreatment>();
            foreach (TreatmentConditionRelief GivenRelief in ListConditionRelief)
            {
                if (!FightRoll.ConditionMatches(GivenRelief.When, Degree) || ListSpentTreatmentName.Contains(GivenRelief.TreatmentName))
                {
                    continue;
                }

                if (!DicTreatmentByName.ContainsKey(GivenRelief.TreatmentName))
                {
                    DicTreatmentByName.Add(GivenRelief.TreatmentName, new ConditionTreatment(GivenRelief.TreatmentName));
                }

                DicTreatmentByName[GivenRelief.TreatmentName].Add(GivenRelief);
            }

            foreach (KeyValuePair<string, ConditionTreatment> GivenTreatment in DicTreatmentByName)
            {
                if (GivenTreatment.Value.ApplyTo(Patient, Fight) && GivenTreatment.Value.HelpsOnePatient)
                {
                    ListSpentTreatmentName.Add(GivenTreatment.Key);
                }
            }
        }

        private static void LeaveAction(ActiveSpell SourceSpell, PlayerCharacter Patient, string ActionPath, string DegreeName, Skirmish Fight)
        {
            CastableSpell LeftAction = new CastableSpell(SourceSpell.SpellUser, new Spell(ActionPath), string.Empty, null, SourceSpell.CastRank, false);
            if (LeftAction.GetReactionCastChoices().Contains(DegreeName))
            {
                LeftAction = LeftAction.CreateWithChoice(DegreeName);
            }

            LeftAction.LastOn(Fight, Patient);
        }

        private static void Harm(ActiveSpell SourceSpell, PlayerCharacter Patient, TreatmentHarm GivenHarm, Skirmish Fight)
        {
            int Damage = GivenHarm.Damage.Roll();
            if (GivenHarm.DamageType.Length > 0)
            {
                Damage = FightRoll.ApplyResistance(Patient, GivenHarm.DamageType, Damage, new StrikeRoll());
            }

            int Taken = FightRoll.Hurt(Patient, Damage, false, SourceSpell.SpellUser);
            string DamageName = " damage.";
            if (GivenHarm.DamageType.Length > 0)
            {
                DamageName = " " + GivenHarm.DamageType.ToLowerInvariant() + DamageName;
            }

            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Patient).AddText(" takes ").AddNumber(Taken).AddText(DamageName));
        }

        private void DealPersistentDamage(PlayerCharacter Patient, Skirmish Fight)
        {
            DamagePacket WorstDamage = FightRoll.GetWorstPersistentDamage(Patient, PersistentHarmTypes);
            if (WorstDamage == null)
            {
                return;
            }

            // Out of an encounter, nothing holds the damage for the reactions to it.
            Skirmish ReactingFight = null;
            if (Patient.Combat.CombatEncounter != null)
            {
                ReactingFight = Fight;
            }

            int Taken = FightRoll.ApplyPersistentDamage(Patient, WorstDamage, FightRoll.RollPersistentDamage(WorstDamage, 0), new DamageReactions(), ReactingFight);
            string DamageName = " persistent " + WorstDamage.Type.ToLowerInvariant() + " damage.";
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Patient).AddText(" takes ").AddNumber(Taken).AddText(DamageName));
        }

        private static void WorsenDying(PlayerCharacter Patient, Skirmish Fight)
        {
            if (Patient.Combat.DyingValue <= 0 || Patient.Combat.Dead)
            {
                return;
            }

            int MaximumDying = FightRoll.GetMaximumDying(Patient);
            Patient.Combat.DyingValue = Math.Min(MaximumDying, Patient.Combat.DyingValue + 1);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Patient).AddText("'s dying condition rises to ").AddNumber(Patient.Combat.DyingValue).AddText("."));
            if (Patient.Combat.DyingValue == MaximumDying)
            {
                Fight.StartDeath(Patient, CreatureDeath.DeathCauses.Dying);
            }
        }

        // What each effect gives on the degree is one healing, as the dice of the check and what a harder one adds.
        private void Heal(ActiveSpell SourceSpell, PlayerCharacter Patient, StrikeDegree Degree, Skirmish Fight)
        {
            int HealAmount = 0;
            bool ClosesWounds = false;
            foreach (TreatmentHealing GivenHealing in ListHealing)
            {
                if (FightRoll.ConditionMatches(GivenHealing.When, Degree))
                {
                    HealAmount += GivenHealing.HitPoints.Roll();
                    ClosesWounds = ClosesWounds || GivenHealing.ClosesWounds;
                }
            }

            if (HealAmount > 0)
            {
                int HitPointsBefore = Patient.CurrentHP;
                Spell HealingSpell = SourceSpell.CastSpell;
                HealAmount += Patient.Combat.GetTreatmentHitPoints(HealingSpell.RelativePath);
                HealingSource Source = new HealingSource(SourceSpell, HealingSpell.ListTraitsRelativePath, SourceSpell.DifficultyClass);
                int RestoredHitPoints = HealingRules.GetRestoredHitPoints(Fight, Patient, HealAmount, Source);
                Fight.Spells.HealCreature(Patient, Patient.Vitality.CountOnce(Patient, SourceSpell, true, RestoredHitPoints), false);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Patient).AddText(" regains ").AddNumber(Patient.CurrentHP - HitPointsBefore).AddText(" HP."));
            }

            if (ClosesWounds && Patient.Combat.Wounded > 0)
            {
                Patient.Combat.Wounded = 0;
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Patient).AddText(" is no longer ").AddCondition("wounded").AddText("."));
            }
        }
    }
}
