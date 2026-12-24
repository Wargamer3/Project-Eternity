using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Damage of one type that one Strike deals, with the materials of its weapon and the resistance it ignores.
    public class StrikeDamagePortion
    {
        public readonly int StrikeIndex;
        public readonly string Type;
        // The type whose immunity and resistance of the target count against it (FightRoll.GetWeakestDefenseType).
        public readonly string DefenseType;
        public readonly int Amount;
        // The part of it that is precision damage.
        public readonly int PrecisionDamage;
        // What the weapon is made of and its kind (StrikeRoll.GetMaterials). Empty for damage that isn't the weapon's own.
        public readonly List<string> ListStrikeMaterial;
        public readonly int ResistanceBypass;

        public StrikeDamagePortion(int StrikeIndex, string Type, string DefenseType, int Amount, int PrecisionDamage, List<string> ListStrikeMaterial, int ResistanceBypass)
        {
            this.StrikeIndex = StrikeIndex;
            this.Type = Type;
            this.DefenseType = DefenseType;
            this.Amount = Amount;
            this.PrecisionDamage = PrecisionDamage;
            this.ListStrikeMaterial = ListStrikeMaterial;
            this.ResistanceBypass = ResistanceBypass;
        }
    }
}
