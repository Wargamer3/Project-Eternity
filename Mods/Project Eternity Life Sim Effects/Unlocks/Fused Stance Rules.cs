using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the Fuse Stance feat needs to know about the stances of a character.
    public static class FusedStanceRules
    {
        // The stances the character knows that are not themselves fused. The character knows a stance once it received its capability.
        public static List<CharacterCapability> GetKnownStances(PlayerCharacter StanceUser)
        {
            List<CharacterCapability> ListStance = new List<CharacterCapability>();
            foreach (CharacterCapability EncounterCapability in StanceUser.GetEncounterCapabilities())
            {
                CombatStance KnownStance = StanceUser.Combat.GetKnownStance(EncounterCapability);
                if (!string.IsNullOrEmpty(EncounterCapability.RelativePath) && KnownStance != null && KnownStance.ListComponent == null)
                {
                    ListStance.Add(EncounterCapability);
                }
            }

            return ListStance;
        }

        public static CharacterCapability GetStance(List<CharacterCapability> ListStance, string StancePath)
        {
            foreach (CharacterCapability KnownStance in ListStance)
            {
                if (string.Equals(KnownStance.RelativePath, StancePath, StringComparison.OrdinalIgnoreCase))
                {
                    return KnownStance;
                }
            }

            return null;
        }

        public static bool CanCombine(PlayerCharacter StanceUser, CharacterCapability FirstCapability, CharacterCapability SecondCapability)
        {
            if (string.Equals(FirstCapability.RelativePath, SecondCapability.RelativePath, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            CombatStance FirstStance = StanceUser.Combat.GetKnownStance(FirstCapability);
            CombatStance SecondStance = StanceUser.Combat.GetKnownStance(SecondCapability);
            if (FirstStance.StanceSpell != null && SecondStance.StanceSpell != null
                && !string.Equals(FirstStance.StanceSpell.GetSourceName(), SecondStance.StanceSpell.GetSourceName(), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!FirstStance.RestrictsStrikes || !SecondStance.RestrictsStrikes)
            {
                return true;
            }

            Weapon FirstAttack = FirstStance.Attack;
            Weapon SecondAttack = SecondStance.Attack;
            if (FirstAttack == null || SecondAttack == null)
            {
                return false;
            }

            return FirstAttack == SecondAttack
                || (!string.IsNullOrEmpty(FirstAttack.RelativePath) && string.Equals(FirstAttack.RelativePath, SecondAttack.RelativePath, StringComparison.OrdinalIgnoreCase));
        }

        public static bool CanCombineTwoKnownStances(PlayerCharacter StanceUser)
        {
            List<CharacterCapability> ListKnownStance = GetKnownStances(StanceUser);
            for (int F = 0; F < ListKnownStance.Count; F++)
            {
                for (int S = F + 1; S < ListKnownStance.Count; S++)
                {
                    if (CanCombine(StanceUser, ListKnownStance[F], ListKnownStance[S]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
