using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The way a lightning takes through its targets: to the one its user looks at, then from each to the nearest one left.
    public static class SpellChain
    {
        public static List<PlayerCharacter> GetOrder(PlayerCharacter SpellUser, List<PlayerCharacter> ListTarget)
        {
            List<PlayerCharacter> ListLeft = new List<PlayerCharacter>(ListTarget);
            List<PlayerCharacter> ListOrdered = new List<PlayerCharacter>();
            while (ListLeft.Count > 0)
            {
                PlayerCharacter NextTarget = ListLeft[0];
                foreach (PlayerCharacter LeftTarget in ListLeft)
                {
                    if (GetCost(SpellUser, ListOrdered, LeftTarget) < GetCost(SpellUser, ListOrdered, NextTarget))
                    {
                        NextTarget = LeftTarget;
                    }
                }

                ListLeft.Remove(NextTarget);
                ListOrdered.Add(NextTarget);
            }

            return ListOrdered;
        }

        // How little it would go to the target now, the lowest cost first.
        private static float GetCost(PlayerCharacter SpellUser, List<PlayerCharacter> ListOrdered, PlayerCharacter Target)
        {
            if (ListOrdered.Count > 0)
            {
                return CombatFrame.Distance(ListOrdered[ListOrdered.Count - 1], Target);
            }

            return Math.Abs(MathHelper.WrapAngle(ActionArc.GetYawTo(SpellUser, Target) - ThirdPersonRig.YawOf(SpellUser.RotationMatrix)));
        }
    }
}
