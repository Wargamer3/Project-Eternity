using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a creature is weak to, resists and is immune to.
    public static class DefenseFact
    {
        public static bool HasAnswer(PlayerCharacter Creature)
        {
            return GetWeaknesses(Creature).Count > 0 || GetResistances(Creature).Count > 0 || GetImmunities(Creature).Count > 0;
        }

        public static string GetAnswer(PlayerCharacter Creature)
        {
            List<string> ListResistance = new List<string>();
            foreach (TypedDefense KnownResistance in GetResistances(Creature))
            {
                ListResistance.Add(DamageTypeGroups.GetShownName(KnownResistance.Type) + GetExceptionText(KnownResistance));
            }

            return Describe(GetNames(GetWeaknesses(Creature)), ListResistance, GetNames(GetImmunities(Creature)));
        }

        // It resists what it is weak to and is weak to what it resists. A creature that is only immune to something seems weak to a type of damage it isn't weak to.
        public static string GetFalseAnswer(PlayerCharacter Creature)
        {
            List<string> ListBelievedWeakness = GetNames(GetResistances(Creature));
            List<string> ListBelievedResistance = GetNames(GetWeaknesses(Creature));
            if (ListBelievedWeakness.Count == 0 && ListBelievedResistance.Count == 0)
            {
                List<string> ListImmuneType = new List<string>();
                foreach (TypedDefense KnownImmunity in GetImmunities(Creature))
                {
                    ListImmuneType.Add(KnownImmunity.Type);
                }

                List<string> ListFalseType = DamageTypeGroups.GetOtherTypes(ListImmuneType);
                ListBelievedWeakness.Add(DamageTypeGroups.GetShownName(ListFalseType[RandomHelper.Next(ListFalseType.Count)]));
            }

            return Describe(ListBelievedWeakness, ListBelievedResistance, GetNames(GetImmunities(Creature)));
        }

        private static string Describe(List<string> ListWeakness, List<string> ListResistance, List<string> ListImmunity)
        {
            List<string> ListPart = new List<string>();
            if (ListWeakness.Count > 0)
            {
                ListPart.Add("is weak to " + CreatureFacts.JoinWords(ListWeakness));
            }

            if (ListResistance.Count > 0)
            {
                ListPart.Add("resists " + CreatureFacts.JoinWords(ListResistance));
            }

            if (ListImmunity.Count > 0)
            {
                ListPart.Add("is immune to " + CreatureFacts.JoinWords(ListImmunity));
            }

            return "It " + string.Join("; it ", ListPart) + ".";
        }

        // What gets through the resistance: " except force and magical silver" for Force|Magical+Silver.
        private static string GetExceptionText(TypedDefense KnownResistance)
        {
            if (KnownResistance.ResistanceExceptions.Length == 0)
            {
                return string.Empty;
            }

            List<string> ListException = new List<string>();
            foreach (string ExceptedDamage in KnownResistance.ResistanceExceptions.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                ListException.Add(ExceptedDamage.Replace('+', ' ').ToLowerInvariant());
            }

            return " except " + CreatureFacts.JoinWords(ListException);
        }

        private static List<string> GetNames(List<TypedDefense> ListDefense)
        {
            List<string> ListName = new List<string>();
            foreach (TypedDefense KnownDefense in ListDefense)
            {
                ListName.Add(DamageTypeGroups.GetShownName(KnownDefense.Type));
            }

            return ListName;
        }

        private static List<TypedDefense> GetWeaknesses(PlayerCharacter Creature)
        {
            List<TypedDefense> ListWeakness = new List<TypedDefense>();
            foreach (TypedDefense KnownDefense in Creature.Combat.Defenses)
            {
                if (KnownDefense.Weakness > 0)
                {
                    ListWeakness.Add(KnownDefense);
                }
            }

            return ListWeakness;
        }

        private static List<TypedDefense> GetResistances(PlayerCharacter Creature)
        {
            List<TypedDefense> ListResistance = new List<TypedDefense>();
            foreach (TypedDefense KnownDefense in Creature.Combat.Defenses)
            {
                if (KnownDefense.Resistance > 0)
                {
                    ListResistance.Add(KnownDefense);
                }
            }

            return ListResistance;
        }

        private static List<TypedDefense> GetImmunities(PlayerCharacter Creature)
        {
            List<TypedDefense> ListImmunity = new List<TypedDefense>();
            foreach (TypedDefense KnownDefense in Creature.Combat.Defenses)
            {
                if (KnownDefense.Immune)
                {
                    ListImmunity.Add(KnownDefense);
                }
            }

            return ListImmunity;
        }
    }
}
