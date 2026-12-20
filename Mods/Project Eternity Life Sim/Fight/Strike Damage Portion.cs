using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Damage of one type that one Strike deals, with the materials of its weapon and the resistance it ignores.
    public class StrikeDamagePortion
    {
        public readonly int StrikeIndex;
        public readonly string Type;
        public readonly int Amount;
        public readonly List<string> ListStrikeMaterial;
        public readonly int ResistanceBypass;

        public StrikeDamagePortion(int StrikeIndex, string Type, int Amount, List<string> ListStrikeMaterial, int ResistanceBypass)
        {
            this.StrikeIndex = StrikeIndex;
            this.Type = Type;
            this.Amount = Amount;
            this.ListStrikeMaterial = ListStrikeMaterial;
            this.ResistanceBypass = ResistanceBypass;
        }
    }
}
