using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// How the defenses of a creature change the damage of one hit: its immunities, then its weaknesses, then its resistances. Each weakness adds to the hit once, however
    /// many types of its damage it counts for. Only the highest resistance counts against each type, and a resistance to more than one type, as to physical or to all
    /// damage, counts against a single type of the hit: the one it prevents the most of.
    /// </summary>
    public sealed class HitDefenses
    {
        // What a whole hit can be that a creature ignores it for.
        private static readonly string[] ArrayHitImmunity = { DamageTypeGroups.AreaDamage, DamageTypeGroups.NonlethalAttacks, DamageTypeGroups.NonmagicalAttacks };

        private readonly PlayerCharacter Target;
        // What the hit is besides the types of its damage (StrikeRoll.GetDamageTraits).
        private readonly List<string> ListHitTrait;
        private readonly List<DefendedDamage> ListDamage;
        private readonly List<DamageResistance> ListResistance;
        // How much of each resistance the whole hit ignores.
        public int IgnoredResistance;
        // The weaknesses the hit triggers whatever its damage is, with what each adds (StrikeRoll.DicWeaknessDamageByName).
        private readonly Dictionary<string, int> DicTriggeredDamageByWeakness;
        // The defenses that counted, by name, with what each weakness added and each resistance prevented.
        private readonly List<string> ListCountedImmunity;
        private readonly Dictionary<string, int> DicAddedDamageByWeakness;
        private readonly Dictionary<string, int> DicPreventedDamageByResistance;

        public HitDefenses(PlayerCharacter Target, List<string> ListHitTrait)
        {
            this.Target = Target;
            this.ListHitTrait = ListHitTrait;
            ListDamage = new List<DefendedDamage>();
            ListResistance = Target.Combat.GetResistances();
            ListCountedImmunity = new List<string>();
            DicTriggeredDamageByWeakness = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            DicAddedDamageByWeakness = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            DicPreventedDamageByResistance = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }

        // A resistance the creature has against this hit alone, as from a reaction, to each of the types separated by |.
        public void AddResistance(string DamageTypes, int Amount)
        {
            foreach (string DamageType in DamageTypes.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                ListResistance.Add(new DamageResistance(DamageType, Amount, string.Empty, false));
            }
        }

        public void TriggerWeaknesses(Dictionary<string, int> DicWeaknessDamageByName)
        {
            foreach (KeyValuePair<string, int> TriggeredWeakness in DicWeaknessDamageByName)
            {
                DicTriggeredDamageByWeakness[TriggeredWeakness.Key] = TriggeredWeakness.Value;
            }
        }

        // The creature is immune to a part of the hit, which its damage was left without.
        public void CountImmunity(string ImmunityName)
        {
            if (!ListCountedImmunity.Contains(ImmunityName))
            {
                ListCountedImmunity.Add(ImmunityName);
            }
        }

        public void AddDamage(string Type, string DefenseType, int Amount, int PrecisionDamage, List<string> ListMaterial, int ResistanceBypass)
        {
            ListDamage.Add(new DefendedDamage(Type, DefenseType, Amount, PrecisionDamage, ListMaterial, ListHitTrait, ResistanceBypass));
        }

        // Counts the defenses once every damage of the hit was added.
        public void Apply()
        {
            foreach (DefendedDamage HurtingDamage in ListDamage)
            {
                ApplyImmunity(HurtingDamage);
                if (HurtingDamage.Amount > 0)
                {
                    AddWeaknesses(HurtingDamage);
                }
            }

            AddTriggeredWeaknesses();
            ApplyResistances();
        }

        public int GetTotalDamage()
        {
            int TotalDamage = 0;
            foreach (DefendedDamage TakenDamage in ListDamage)
            {
                TotalDamage += TakenDamage.Amount;
            }

            return TotalDamage;
        }

        // What is left of the damage of the type.
        public int GetDamage(string Type)
        {
            foreach (DefendedDamage TakenDamage in ListDamage)
            {
                if (string.Equals(TakenDamage.Type, Type, StringComparison.OrdinalIgnoreCase))
                {
                    return TakenDamage.Amount;
                }
            }

            return 0;
        }

        // A hit combined with earlier ones only tells what its defenses changed since those.
        public void RemoveCounted(HitDefenses EarlierDefenses)
        {
            foreach (string EarlierImmunity in EarlierDefenses.ListCountedImmunity)
            {
                ListCountedImmunity.Remove(EarlierImmunity);
            }

            RemoveAmounts(DicAddedDamageByWeakness, EarlierDefenses.DicAddedDamageByWeakness);
            RemoveAmounts(DicPreventedDamageByResistance, EarlierDefenses.DicPreventedDamageByResistance);
        }

        // What the defenses changed, for the log, as Skeleton: resistance to cold -5, immune to poison. Null when none counted.
        public CombatLogLine CreateLogLine()
        {
            CombatLogLine DefenseLine = new CombatLogLine().AddCombatant(Target).AddText(": ");
            int StartingPartCount = DefenseLine.ListPart.Count;
            foreach (KeyValuePair<string, int> CountedWeakness in DicAddedDamageByWeakness)
            {
                StartDefense(DefenseLine, StartingPartCount);
                DefenseLine.AddCondition("weakness to " + DamageTypeGroups.GetShownName(CountedWeakness.Key)).AddText(" +").AddNumber(CountedWeakness.Value);
            }

            foreach (KeyValuePair<string, int> CountedResistance in DicPreventedDamageByResistance)
            {
                StartDefense(DefenseLine, StartingPartCount);
                DefenseLine.AddCondition("resistance to " + DamageTypeGroups.GetShownName(CountedResistance.Key)).AddText(" -").AddNumber(CountedResistance.Value);
            }

            foreach (string CountedImmunity in ListCountedImmunity)
            {
                StartDefense(DefenseLine, StartingPartCount);
                DefenseLine.AddCondition("immune to " + DamageTypeGroups.GetShownName(CountedImmunity));
            }

            if (DefenseLine.ListPart.Count == StartingPartCount)
            {
                return null;
            }

            return DefenseLine.AddText(".");
        }

        private static void StartDefense(CombatLogLine DefenseLine, int StartingPartCount)
        {
            if (DefenseLine.ListPart.Count > StartingPartCount)
            {
                DefenseLine.AddText(", ");
            }
        }

        private static void RemoveAmounts(Dictionary<string, int> DicAmountByName, Dictionary<string, int> DicEarlierAmountByName)
        {
            foreach (KeyValuePair<string, int> EarlierAmount in DicEarlierAmountByName)
            {
                if (!DicAmountByName.ContainsKey(EarlierAmount.Key))
                {
                    continue;
                }

                DicAmountByName[EarlierAmount.Key] -= EarlierAmount.Value;
                if (DicAmountByName[EarlierAmount.Key] <= 0)
                {
                    DicAmountByName.Remove(EarlierAmount.Key);
                }
            }
        }

        private void ApplyImmunity(DefendedDamage HurtingDamage)
        {
            if (HurtingDamage.Amount <= 0)
            {
                return;
            }

            string ImmunityName = GetImmunityName(HurtingDamage);
            if (ImmunityName.Length > 0)
            {
                CountImmunity(ImmunityName);
                HurtingDamage.Amount = 0;
                return;
            }

            if (HurtingDamage.PrecisionDamage > 0 && Target.Combat.IsImmune(DamageTypeGroups.Precision))
            {
                CountImmunity(DamageTypeGroups.Precision);
                HurtingDamage.Amount = Math.Max(0, HurtingDamage.Amount - HurtingDamage.PrecisionDamage);
                HurtingDamage.PrecisionDamage = 0;
            }

            // The roll of the hit already left its damage undoubled (StrikeRoll.DoublesDamage).
            if (DamageTypeGroups.HasTrait(ListHitTrait, DamageTypeGroups.CriticalHits) && Target.Combat.IsImmune(DamageTypeGroups.CriticalHits))
            {
                CountImmunity(DamageTypeGroups.CriticalHits);
            }
        }

        // The immunity that has the creature ignore the damage. Empty for none.
        private string GetImmunityName(DefendedDamage HurtingDamage)
        {
            List<string> ListIgnorableName = new List<string>();
            ListIgnorableName.Add(HurtingDamage.DefenseType);
            ListIgnorableName.AddRange(DamageTypeGroups.GetGroups(HurtingDamage.DefenseType));
            ListIgnorableName.AddRange(HurtingDamage.ListMaterial);
            foreach (string HitImmunity in ArrayHitImmunity)
            {
                if (DamageTypeGroups.HasTrait(ListHitTrait, HitImmunity))
                {
                    ListIgnorableName.Add(HitImmunity);
                }
            }

            foreach (string IgnorableName in ListIgnorableName)
            {
                if (Target.Combat.IsImmune(IgnorableName))
                {
                    return IgnorableName;
                }
            }

            return string.Empty;
        }

        private void AddWeaknesses(DefendedDamage HurtingDamage)
        {
            AddWeakness(HurtingDamage, HurtingDamage.Type);
            foreach (string GroupName in DamageTypeGroups.GetGroups(HurtingDamage.Type))
            {
                AddWeakness(HurtingDamage, GroupName);
            }

            foreach (string DamageTrait in HurtingDamage.ListTrait)
            {
                AddWeakness(HurtingDamage, DamageTrait);
            }

            if (HurtingDamage.PrecisionDamage > 0)
            {
                AddWeakness(HurtingDamage, DamageTypeGroups.Precision);
            }
        }

        private void AddWeakness(DefendedDamage HurtingDamage, string WeaknessName)
        {
            int Weakness = Target.Combat.Weakness(WeaknessName);
            if (Weakness > 0 && !DicAddedDamageByWeakness.ContainsKey(WeaknessName))
            {
                DicAddedDamageByWeakness.Add(WeaknessName, Weakness);
                HurtingDamage.Amount += Weakness;
            }
        }

        // They add to the first damage that hurts the creature. One the damage of the hit triggered already counts once.
        private void AddTriggeredWeaknesses()
        {
            foreach (DefendedDamage HurtingDamage in ListDamage)
            {
                if (HurtingDamage.Amount <= 0)
                {
                    continue;
                }

                foreach (KeyValuePair<string, int> TriggeredWeakness in DicTriggeredDamageByWeakness)
                {
                    if (!DicAddedDamageByWeakness.ContainsKey(TriggeredWeakness.Key))
                    {
                        DicAddedDamageByWeakness.Add(TriggeredWeakness.Key, TriggeredWeakness.Value);
                        HurtingDamage.Amount += TriggeredWeakness.Value;
                    }
                }

                return;
            }
        }

        private void ApplyResistances()
        {
            int ResistancePenalty = Target.ActiveSpells.GetPenalty("Untyped", CharacterActiveSpells.ResistancesRoll) + IgnoredResistance;
            int PrecisionResistance = Target.Combat.Resistance(DamageTypeGroups.Precision);
            foreach (DefendedDamage HurtingDamage in ListDamage)
            {
                int CountedResistance = LowerResistance(Math.Min(HurtingDamage.PrecisionDamage, PrecisionResistance), HurtingDamage, ResistancePenalty);
                HurtingDamage.RaiseResistance(DamageTypeGroups.Precision, CountedResistance);
            }

            List<DamageResistance> ListSharedResistance = new List<DamageResistance>();
            foreach (DamageResistance ActiveResistance in ListResistance)
            {
                if (!DamageTypeGroups.IsDamageType(ActiveResistance.DamageType))
                {
                    ListSharedResistance.Add(ActiveResistance);
                    continue;
                }

                foreach (DefendedDamage HurtingDamage in ListDamage)
                {
                    HurtingDamage.RaiseResistance(ActiveResistance.DamageType, GetResistance(ActiveResistance, HurtingDamage, ResistancePenalty));
                }
            }

            ShareResistances(ListSharedResistance, ResistancePenalty);
            foreach (DefendedDamage HurtingDamage in ListDamage)
            {
                int PreventedDamage = Math.Min(HurtingDamage.Amount, HurtingDamage.Resistance);
                if (PreventedDamage > 0)
                {
                    HurtingDamage.Amount -= PreventedDamage;
                    FightRoll.AddDamage(DicPreventedDamageByResistance, HurtingDamage.ResistanceName, PreventedDamage);
                }
            }
        }

        // Each resistance to more than one type goes to the type of the damage it prevents the most of, the one that prevents the most first.
        private void ShareResistances(List<DamageResistance> ListSharedResistance, int ResistancePenalty)
        {
            while (ListSharedResistance.Count > 0)
            {
                DamageResistance BestResistance = null;
                DefendedDamage BestDamage = null;
                int MostPrevented = 0;
                foreach (DamageResistance SharedResistance in ListSharedResistance)
                {
                    foreach (DefendedDamage HurtingDamage in ListDamage)
                    {
                        int PreventedDamage = HurtingDamage.GetAddedProtection(GetResistance(SharedResistance, HurtingDamage, ResistancePenalty));
                        if (PreventedDamage > MostPrevented)
                        {
                            BestResistance = SharedResistance;
                            BestDamage = HurtingDamage;
                            MostPrevented = PreventedDamage;
                        }
                    }
                }

                if (BestResistance == null)
                {
                    return;
                }

                BestDamage.RaiseResistance(BestResistance.DamageType, GetResistance(BestResistance, BestDamage, ResistancePenalty));
                ListSharedResistance.Remove(BestResistance);
            }
        }

        private static int GetResistance(DamageResistance ActiveResistance, DefendedDamage HurtingDamage, int ResistancePenalty)
        {
            return LowerResistance(ActiveResistance.GetAmount(HurtingDamage.DefenseType, HurtingDamage.ListTrait), HurtingDamage, ResistancePenalty);
        }

        // What is left of a resistance once the spells on the creature lowered it and the damage ignored its part.
        private static int LowerResistance(int Resistance, DefendedDamage HurtingDamage, int ResistancePenalty)
        {
            return Math.Max(0, Math.Max(0, Resistance - ResistancePenalty) - HurtingDamage.ResistanceBypass);
        }
    }
}
