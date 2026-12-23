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
                int TypeDamage = 0;
                foreach (StrikeDamagePortion TypePortion in ListTypePortion)
                {
                    TypeDamage += TypePortion.Amount;
                }

                DicDamageByType.Add(ListTypePortion[0].Type, TypeDamage);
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
                int TypeDamage = 0;
                List<string> ListTypeMaterial = new List<string>();
                foreach (StrikeDamagePortion TypePortion in ListTypePortion)
                {
                    TypeDamage += TypePortion.Amount;
                    if (TypePortion.ListStrikeMaterial != null)
                    {
                        foreach (string StrikeMaterial in TypePortion.ListStrikeMaterial)
                        {
                            if (!ListTypeMaterial.Contains(StrikeMaterial))
                            {
                                ListTypeMaterial.Add(StrikeMaterial);
                            }
                        }
                    }
                }

                int StrikeResistance = Math.Max(GetResistance(FirstPortion.Type), Reactions.GetResistance(Target, FirstPortion.Type));
                int RemainingDamage = FightRoll.ApplyResistance(Target, FirstPortion.Type, FirstPortion.DefenseType, TypeDamage, ListTypeMaterial, StrikeResistance,
                    FirstPortion.ResistanceBypass);

                Reactions.RecordResistedDamage(Target, FirstPortion.Type, TypeDamage, RemainingDamage);
                for (int P = ListTypePortion.Count - 1; P > 0; P--)
                {
                    StrikeDamagePortion LaterPortion = ListTypePortion[P];
                    int PortionDamage = Math.Min(LaterPortion.Amount, RemainingDamage);
                    ArrayDamage[LaterPortion.StrikeIndex] += PortionDamage;
                    RemainingDamage -= PortionDamage;
                }

                ArrayDamage[FirstPortion.StrikeIndex] += RemainingDamage;
            }

            return ArrayDamage;
        }
    }
}
