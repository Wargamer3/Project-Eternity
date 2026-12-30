using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Those a character knows, wherever they are, the closest first.
    public static class SpellAcquaintances
    {
        public static List<PlayerCharacter> GetAcquaintances(PlayerCharacter Character)
        {
            List<PlayerCharacter> ListAcquaintance = new List<PlayerCharacter>();
            foreach (CharacterRelationship Bond in Character.DicRelationshipByCharacter.Values)
            {
                if (Bond.Other.Combat.Dead || Bond.Status == RelationshipStatus.Hated)
                {
                    continue;
                }

                int CloserCount = 0;
                while (CloserCount < ListAcquaintance.Count && Character.RelationshipWith(ListAcquaintance[CloserCount]).Progress >= Bond.Progress)
                {
                    CloserCount++;
                }

                ListAcquaintance.Insert(CloserCount, Bond.Other);
            }

            return ListAcquaintance;
        }

        public static List<string> GetNames(PlayerCharacter Character)
        {
            List<string> ListName = new List<string>();
            foreach (PlayerCharacter Acquaintance in GetAcquaintances(Character))
            {
                SpellItemChoices.AddName(ListName, Acquaintance.Name);
            }

            return ListName;
        }
    }
}
