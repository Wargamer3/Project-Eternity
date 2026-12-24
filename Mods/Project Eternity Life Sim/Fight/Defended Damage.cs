using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage of one type a hit deals, as the defenses of the creature it hurts change it (HitDefenses).
    public sealed class DefendedDamage
    {
        public readonly string Type;
        // The type whose immunity and resistance of the creature count against it, its own or another one it also is (FightRoll.GetWeakestDefenseType).
        public readonly string DefenseType;
        // What the weapon or the spell is made of, as silver, and the kind of the weapon.
        public readonly List<string> ListMaterial;
        // The materials, and what the whole hit is (StrikeRoll.GetDamageTraits).
        public readonly List<string> ListTrait;
        public readonly int ResistanceBypass;
        // The part of it that is precision damage.
        public int PrecisionDamage;
        // What is left of it.
        public int Amount;
        // The highest resistance that counts against it, and its name.
        public int Resistance;
        public string ResistanceName;

        public DefendedDamage(string Type, string DefenseType, int Amount, int PrecisionDamage, List<string> ListMaterial, List<string> ListHitTrait, int ResistanceBypass)
        {
            this.Type = Type;
            this.DefenseType = DefenseType;
            this.Amount = Amount;
            this.PrecisionDamage = PrecisionDamage;
            this.ListMaterial = ListMaterial;
            this.ResistanceBypass = ResistanceBypass;
            ListTrait = new List<string>(ListMaterial);
            ListTrait.AddRange(ListHitTrait);
            ResistanceName = string.Empty;
        }

        public void RaiseResistance(string RaisedName, int RaisedAmount)
        {
            if (RaisedAmount > Resistance)
            {
                Resistance = RaisedAmount;
                ResistanceName = RaisedName;
            }
        }

        // How much more of the damage a resistance of the amount would prevent.
        public int GetAddedProtection(int AddedResistance)
        {
            return Math.Min(Amount, Math.Max(Resistance, AddedResistance)) - Math.Min(Amount, Resistance);
        }
    }
}
