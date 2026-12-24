using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage that one Strike, or Strikes whose damage is combined, deal to one target, combined by type before the target's weaknesses and resistances.
    // Each type is one instance of damage: a weakness or resistance to the type applies once, and resistance to all damage reduces each type separately.
    // What a type keeps goes back to the Strikes that dealt it, the later ones first, up to what each dealt.
    public class StrikeDamageByType
    {
        private readonly Dictionary<string, List<StrikeDamagePortion>> DicPortionsByType;
        // The resistance to the damage of a type the way it was dealt brings, as one to critical hits. The highest resistance to the type counts.
        private readonly Dictionary<string, int> DicResistanceByType;
        // The highest weakness of the target to a trait of the Strikes, and the Strike that has the trait.
        private int TraitWeakness;
        private int TraitWeaknessStrikeIndex;

        public StrikeDamageByType()
        {
            DicPortionsByType = new Dictionary<string, List<StrikeDamagePortion>>(StringComparer.OrdinalIgnoreCase);
            DicResistanceByType = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }

        public void Add(int StrikeIndex, string Type, int Amount, List<string> ListStrikeMaterial, int ResistanceBypass)
        {
            Add(StrikeIndex, Type, Type, Amount, ListStrikeMaterial, ResistanceBypass);
        }

        // DefenseType is the type whose immunity and resistance of the target count against the damage.
        public void Add(int StrikeIndex, string Type, string DefenseType, int Amount, List<string> ListStrikeMaterial, int ResistanceBypass)
        {
            if (!DicPortionsByType.ContainsKey(Type))
            {
                DicPortionsByType.Add(Type, new List<StrikeDamagePortion>());
            }

            DicPortionsByType[Type].Add(new StrikeDamagePortion(StrikeIndex, Type, DefenseType, Amount, ListStrikeMaterial, ResistanceBypass));
        }

        public void RaiseResistance(string Type, int Resistance)
        {
            DicResistanceByType[Type] = Math.Max(Resistance, GetResistance(Type));
        }

        // What the target's weakness to a trait of the Strike, as holy, adds to its damage. Strikes made together count it once, at its highest.
        public void RaiseTraitWeakness(int StrikeIndex, int Weakness)
        {
            if (Weakness > TraitWeakness)
            {
                TraitWeakness = Weakness;
                TraitWeaknessStrikeIndex = StrikeIndex;
            }
        }

        private int GetResistance(string Type)
        {
            if (DicResistanceByType.ContainsKey(Type))
            {
                return DicResistanceByType[Type];
            }

            return 0;
        }

        // The damage of each type, all Strikes together, before the target's defenses.
        public Dictionary<string, int> GetDamageByType()
        {
            Dictionary<string, int> DicDamageByType = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (List<StrikeDamagePortion> ListTypePortion in DicPortionsByType.Values)
            {
                DicDamageByType.Add(ListTypePortion[0].Type, GetTotalAmount(ListTypePortion));
            }

            return DicDamageByType;
        }

        // The damage each Strike deals to the target after its immunities, weaknesses and resistances, by the index the Strike was added with.
        // The reactions to the damage add their resistance against it, and keep what they prevent.
        public int[] GetDamageByStrike(PlayerCharacter Target, int StrikeCount, DamageReactions Reactions)
        {
            int[] ArrayDamage = new int[StrikeCount];
            foreach (List<StrikeDamagePortion> ListTypePortion in DicPortionsByType.Values)
            {
                StrikeDamagePortion FirstPortion = ListTypePortion[0];
                int StrikeResistance = Math.Max(GetResistance(FirstPortion.Type), Reactions.GetResistance(Target, FirstPortion.Type));
                int RemainingDamage = GetRemainingDamage(Target, ListTypePortion, StrikeResistance);
                Reactions.RecordResistedDamage(Target, FirstPortion.Type, GetTotalAmount(ListTypePortion), RemainingDamage);
                for (int P = ListTypePortion.Count - 1; P > 0; P--)
                {
                    StrikeDamagePortion LaterPortion = ListTypePortion[P];
                    int PortionDamage = Math.Min(LaterPortion.Amount, RemainingDamage);
                    ArrayDamage[LaterPortion.StrikeIndex] += PortionDamage;
                    RemainingDamage -= PortionDamage;
                }

                ArrayDamage[FirstPortion.StrikeIndex] += RemainingDamage;
            }

            ArrayDamage[TraitWeaknessStrikeIndex] += TraitWeakness;

            return ArrayDamage;
        }

        // What a Strike deals when its damage is combined with that of earlier hits, already taken: what they deal together against the target's defenses, less what those dealt.
        public int GetAddedDamage(PlayerCharacter Target, StrikeDamageByType EarlierDamage, DamageReactions Reactions)
        {
            int AddedDamage = Math.Max(0, TraitWeakness - EarlierDamage.TraitWeakness);
            foreach (List<StrikeDamagePortion> ListTypePortion in DicPortionsByType.Values)
            {
                string Type = ListTypePortion[0].Type;
                List<StrikeDamagePortion> ListCombinedPortion = new List<StrikeDamagePortion>(ListTypePortion);
                int DealtDamage = 0;
                if (EarlierDamage.DicPortionsByType.ContainsKey(Type))
                {
                    List<StrikeDamagePortion> ListEarlierPortion = EarlierDamage.DicPortionsByType[Type];
                    DealtDamage = GetRemainingDamage(Target, ListEarlierPortion, EarlierDamage.GetResistance(Type));
                    ListCombinedPortion.AddRange(ListEarlierPortion);
                }

                int StrikeResistance = Math.Max(GetResistance(Type), Math.Max(EarlierDamage.GetResistance(Type), Reactions.GetResistance(Target, Type)));
                int RemainingDamage = Math.Max(0, GetRemainingDamage(Target, ListCombinedPortion, StrikeResistance) - DealtDamage);
                Reactions.RecordResistedDamage(Target, Type, GetTotalAmount(ListTypePortion), RemainingDamage);
                AddedDamage += RemainingDamage;
            }

            return AddedDamage;
        }

        // What is left of the damage of one type after the target's immunities, weaknesses and resistances to it.
        private static int GetRemainingDamage(PlayerCharacter Target, List<StrikeDamagePortion> ListTypePortion, int StrikeResistance)
        {
            StrikeDamagePortion FirstPortion = ListTypePortion[0];
            List<string> ListTypeMaterial = new List<string>();
            foreach (StrikeDamagePortion TypePortion in ListTypePortion)
            {
                if (TypePortion.ListStrikeMaterial == null)
                {
                    continue;
                }

                foreach (string StrikeMaterial in TypePortion.ListStrikeMaterial)
                {
                    if (!ListTypeMaterial.Contains(StrikeMaterial))
                    {
                        ListTypeMaterial.Add(StrikeMaterial);
                    }
                }
            }

            return FightRoll.ApplyResistance(Target, FirstPortion.Type, FirstPortion.DefenseType, GetTotalAmount(ListTypePortion), ListTypeMaterial, StrikeResistance,
                FirstPortion.ResistanceBypass);
        }

        private static int GetTotalAmount(List<StrikeDamagePortion> ListTypePortion)
        {
            int TotalAmount = 0;
            foreach (StrikeDamagePortion TypePortion in ListTypePortion)
            {
                TotalAmount += TypePortion.Amount;
            }

            return TotalAmount;
        }
    }
}
