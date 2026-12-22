using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A resistance a spell gives a creature for a turn, which ends at the start or the end of a creature's turn, as fire eaten until the end of the turn in progress,
    // or a hide that holds until its bearer's next turn. A Strike of the excepted material ignores it, as adamantine through a thick hide.
    public sealed class TimedResistance
    {
        // The damage types it counts against, separated by |, as Fire or Physical (DamageTypeGroups).
        public readonly string DamageTypes;
        public readonly int Amount;
        // The material that ignores it. Empty for none.
        public readonly string ExceptMaterial;
        public readonly PlayerCharacter EndTurnCreature;
        public readonly bool EndsAtTurnStart;

        public TimedResistance(string DamageTypes, int Amount, string ExceptMaterial, PlayerCharacter EndTurnCreature, bool EndsAtTurnStart)
        {
            this.DamageTypes = DamageTypes;
            this.Amount = Amount;
            this.ExceptMaterial = ExceptMaterial;
            this.EndTurnCreature = EndTurnCreature;
            this.EndsAtTurnStart = EndsAtTurnStart;
        }

        // The resistance against the damage type, or 0 when it doesn't count against it or the damage has the excepted material.
        public int GetResistance(string DamageType, List<string> ListStrikeMaterial)
        {
            if (!DamageTypeGroups.CoversAny(DamageTypes, DamageType))
            {
                return 0;
            }

            if (ExceptMaterial.Length > 0 && ListStrikeMaterial != null)
            {
                foreach (string StrikeMaterial in ListStrikeMaterial)
                {
                    if (string.Equals(StrikeMaterial, ExceptMaterial, StringComparison.OrdinalIgnoreCase))
                    {
                        return 0;
                    }
                }
            }

            return Amount;
        }
    }
}
