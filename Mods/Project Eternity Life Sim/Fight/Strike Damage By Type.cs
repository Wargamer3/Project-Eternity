using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage that one Strike, or Strikes whose damage is combined, deal to one target, combined by type before the target's defenses count (HitDefenses).
    // What a type keeps goes back to the Strikes that dealt it, the later ones first, up to what each dealt.
    public class StrikeDamageByType
    {
        private readonly Dictionary<string, List<StrikeDamagePortion>> DicPortionsByType;
        // What the Strikes are besides the types of their damage (StrikeRoll.GetDamageTraits).
        private readonly List<string> ListDamageTrait;
        // What the target ignored a whole Strike for, as a nonlethal one.
        private readonly List<string> ListIgnoredStrikeName;
        // The weaknesses the Strikes trigger by themselves (StrikeRoll.DicWeaknessDamageByName).
        private readonly Dictionary<string, int> DicWeaknessDamageByName;

        public StrikeDamageByType()
        {
            DicPortionsByType = new Dictionary<string, List<StrikeDamagePortion>>(StringComparer.OrdinalIgnoreCase);
            ListDamageTrait = new List<string>();
            ListIgnoredStrikeName = new List<string>();
            DicWeaknessDamageByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }

        // Damage that isn't the weapon's own, as the fire of a rune.
        public void Add(int StrikeIndex, string Type, int Amount, int ResistanceBypass)
        {
            Add(StrikeIndex, Type, Type, Amount, 0, new List<string>(), ResistanceBypass);
        }

        // DefenseType is the type whose immunity and resistance of the target count against the damage.
        public void Add(int StrikeIndex, string Type, string DefenseType, int Amount, int PrecisionDamage, List<string> ListStrikeMaterial, int ResistanceBypass)
        {
            if (!DicPortionsByType.ContainsKey(Type))
            {
                DicPortionsByType.Add(Type, new List<StrikeDamagePortion>());
            }

            DicPortionsByType[Type].Add(new StrikeDamagePortion(StrikeIndex, Type, DefenseType, Amount, PrecisionDamage, ListStrikeMaterial, ResistanceBypass));
        }

        public void AddDamageTraits(List<string> ListStrikeTrait)
        {
            AddMissingNames(ListDamageTrait, ListStrikeTrait);
        }

        // A weakness several of the Strikes trigger counts once, for its most.
        public void AddWeaknesses(Dictionary<string, int> DicStrikeWeaknessDamageByName)
        {
            foreach (KeyValuePair<string, int> TriggeredWeakness in DicStrikeWeaknessDamageByName)
            {
                int TriggeredAmount;
                DicWeaknessDamageByName.TryGetValue(TriggeredWeakness.Key, out TriggeredAmount);
                DicWeaknessDamageByName[TriggeredWeakness.Key] = Math.Max(TriggeredAmount, TriggeredWeakness.Value);
            }
        }

        // The target takes nothing from a Strike it is immune to.
        public void IgnoreStrike(string ImmunityName)
        {
            ListIgnoredStrikeName.Add(ImmunityName);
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
            HitDefenses Defenses = CreateDefenses(Target, Reactions);
            Reactions.RecordDefenses(Target, Defenses);
            int[] ArrayDamage = new int[StrikeCount];
            foreach (List<StrikeDamagePortion> ListTypePortion in DicPortionsByType.Values)
            {
                StrikeDamagePortion FirstPortion = ListTypePortion[0];
                int RemainingDamage = Defenses.GetDamage(FirstPortion.Type);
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

            return ArrayDamage;
        }

        // What a Strike deals when its damage is combined with that of earlier hits, already taken: what they deal together against the target's defenses, less what those dealt.
        public int GetAddedDamage(PlayerCharacter Target, StrikeDamageByType EarlierDamage, DamageReactions Reactions)
        {
            HitDefenses EarlierDefenses = EarlierDamage.CreateDefenses(Target, new DamageReactions());
            HitDefenses CombinedDefenses = Combine(EarlierDamage).CreateDefenses(Target, Reactions);
            foreach (List<StrikeDamagePortion> ListTypePortion in DicPortionsByType.Values)
            {
                string Type = ListTypePortion[0].Type;
                int AddedTypeDamage = Math.Max(0, CombinedDefenses.GetDamage(Type) - EarlierDefenses.GetDamage(Type));
                Reactions.RecordResistedDamage(Target, Type, GetTotalAmount(ListTypePortion), AddedTypeDamage);
            }

            CombinedDefenses.RemoveCounted(EarlierDefenses);
            Reactions.RecordDefenses(Target, CombinedDefenses);
            return Math.Max(0, CombinedDefenses.GetTotalDamage() - EarlierDefenses.GetTotalDamage());
        }

        // The damage of these Strikes and of the earlier ones, together.
        private StrikeDamageByType Combine(StrikeDamageByType EarlierDamage)
        {
            StrikeDamageByType CombinedDamage = new StrikeDamageByType();
            CombinedDamage.AddAll(this);
            CombinedDamage.AddAll(EarlierDamage);
            return CombinedDamage;
        }

        private void AddAll(StrikeDamageByType AddedDamage)
        {
            foreach (KeyValuePair<string, List<StrikeDamagePortion>> AddedPortions in AddedDamage.DicPortionsByType)
            {
                if (!DicPortionsByType.ContainsKey(AddedPortions.Key))
                {
                    DicPortionsByType.Add(AddedPortions.Key, new List<StrikeDamagePortion>());
                }

                DicPortionsByType[AddedPortions.Key].AddRange(AddedPortions.Value);
            }

            AddDamageTraits(AddedDamage.ListDamageTrait);
            AddWeaknesses(AddedDamage.DicWeaknessDamageByName);
            ListIgnoredStrikeName.AddRange(AddedDamage.ListIgnoredStrikeName);
        }

        // How the defenses of the target, and the reactions to the damage, change it.
        private HitDefenses CreateDefenses(PlayerCharacter Target, DamageReactions Reactions)
        {
            HitDefenses Defenses = new HitDefenses(Target, GetHitTraits());
            Reactions.AddResistances(Target, Defenses);
            Defenses.TriggerWeaknesses(DicWeaknessDamageByName);
            foreach (string IgnoredStrikeName in ListIgnoredStrikeName)
            {
                Defenses.CountImmunity(IgnoredStrikeName);
            }

            foreach (List<StrikeDamagePortion> ListTypePortion in DicPortionsByType.Values)
            {
                StrikeDamagePortion FirstPortion = ListTypePortion[0];
                int PrecisionDamage = 0;
                List<string> ListTypeMaterial = new List<string>();
                foreach (StrikeDamagePortion TypePortion in ListTypePortion)
                {
                    PrecisionDamage += TypePortion.PrecisionDamage;
                    AddMissingNames(ListTypeMaterial, TypePortion.ListStrikeMaterial);
                }

                Defenses.AddDamage(FirstPortion.Type, FirstPortion.DefenseType, GetTotalAmount(ListTypePortion), PrecisionDamage, ListTypeMaterial, FirstPortion.ResistanceBypass);
            }

            Defenses.Apply();
            return Defenses;
        }

        // The combined Strikes are magical once one of them is.
        private List<string> GetHitTraits()
        {
            List<string> ListHitTrait = new List<string>(ListDamageTrait);
            if (DamageTypeGroups.HasTrait(ListHitTrait, DamageTypeGroups.Magical))
            {
                ListHitTrait.Remove(DamageTypeGroups.NonmagicalAttacks);
            }

            return ListHitTrait;
        }

        private static void AddMissingNames(List<string> ListName, List<string> ListAddedName)
        {
            foreach (string AddedName in ListAddedName)
            {
                if (!DamageTypeGroups.HasTrait(ListName, AddedName))
                {
                    ListName.Add(AddedName);
                }
            }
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
