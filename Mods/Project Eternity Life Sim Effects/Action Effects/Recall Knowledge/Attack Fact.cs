using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the attacks of a creature deal and how far they reach.
    public static class AttackFact
    {
        public static bool HasAnswer(PlayerCharacter Creature)
        {
            return CreatureAttack.GetAttacks(Creature).Count > 0;
        }

        public static string GetAnswer(PlayerCharacter Creature)
        {
            List<string> ListDescription = new List<string>();
            foreach (CreatureAttack KnownAttack in CreatureAttack.GetAttacks(Creature))
            {
                AddDescription(ListDescription, KnownAttack.Describe(KnownAttack.DamageType));
            }

            return DescribeAttacks(ListDescription);
        }

        // One of its attacks deals a type of damage none of them does.
        public static string GetFalseAnswer(PlayerCharacter Creature)
        {
            List<CreatureAttack> ListAttack = CreatureAttack.GetAttacks(Creature);
            List<string> ListDamageType = new List<string>();
            foreach (CreatureAttack KnownAttack in ListAttack)
            {
                ListDamageType.Add(KnownAttack.DamageType);
            }

            List<string> ListFalseType = DamageTypeGroups.GetOtherTypes(ListDamageType);
            string FalseType = ListFalseType[RandomHelper.Next(ListFalseType.Count)];
            int MistakenAttackIndex = RandomHelper.Next(ListAttack.Count);
            List<string> ListDescription = new List<string>();
            for (int A = 0; A < ListAttack.Count; A++)
            {
                string TaughtType = ListAttack[A].DamageType;
                if (A == MistakenAttackIndex)
                {
                    TaughtType = FalseType;
                }

                AddDescription(ListDescription, ListAttack[A].Describe(TaughtType));
            }

            return DescribeAttacks(ListDescription);
        }

        private static void AddDescription(List<string> ListDescription, string Description)
        {
            if (!ListDescription.Contains(Description))
            {
                ListDescription.Add(Description);
            }
        }

        private static string DescribeAttacks(List<string> ListDescription)
        {
            return "It deals " + CreatureFacts.JoinWords(ListDescription) + ".";
        }
    }
}
