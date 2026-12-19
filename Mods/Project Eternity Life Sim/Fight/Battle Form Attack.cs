using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One unarmed attack of a battle form, such as a bear's jaws: its damage dice and type, its traits such as agile, its reach, and the damage it adds,
    // such as persistent poison. The form gives its attack modifier and damage bonus.
    public sealed class BattleFormAttack
    {
        public readonly string Name;
        public readonly string DamageDice;
        public readonly string DamageType;
        public readonly List<string> ListTraitPath;
        public readonly int ReachFeet;
        public readonly List<DamagePacket> ListExtraDamage;

        public BattleFormAttack(string Name, string DamageDice, string DamageType, List<string> ListTraitPath, int ReachFeet)
        {
            this.Name = Name;
            this.DamageDice = DamageDice;
            this.DamageType = DamageType;
            this.ListTraitPath = ListTraitPath;
            this.ReachFeet = ReachFeet;
            ListExtraDamage = new List<DamagePacket>();
        }
    }
}
