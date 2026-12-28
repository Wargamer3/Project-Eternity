using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the 5-foot squares of a spell's zone are cleared, one by one: with an Interact action, by an attack or an area that deals enough of a type of damage, or
    // once a creature the spell can affect moves into them.
    public sealed class SpellZoneSquareRules
    {
        public readonly bool ClearedByInteract;
        public readonly bool ClearedOnceEntered;
        // Only a creature moving on the ground moves into the squares, as a layer of flames.
        public readonly bool OnGroundOnly;
        // A creature that moves into one of the squares clears all those of the area it is in, as a pod that bursts.
        public bool ClearsWholeArea;
        // The AC of a square against an attack that deals clearing damage.
        public readonly int ArmorClass;
        // The least damage of each type that clears a square.
        private readonly Dictionary<string, int> DicClearingDamageByType;

        // ClearingDamage: the least damage of each type that clears a square, as Slashing=5|Fire=1. Empty when damage doesn't clear the squares.
        public SpellZoneSquareRules(bool ClearedByInteract, bool ClearedOnceEntered, bool OnGroundOnly, int ArmorClass, string ClearingDamage)
        {
            this.ClearedByInteract = ClearedByInteract;
            this.ClearedOnceEntered = ClearedOnceEntered;
            this.OnGroundOnly = OnGroundOnly;
            this.ArmorClass = ArmorClass;
            DicClearingDamageByType = new Dictionary<string, int>();
            foreach (string DamageText in ClearingDamage.Split('|'))
            {
                string[] ArrayPart = DamageText.Split('=');
                int LeastDamage;
                if (ArrayPart.Length == 2 && int.TryParse(ArrayPart[1], out LeastDamage))
                {
                    DicClearingDamageByType[ArrayPart[0]] = LeastDamage;
                }
            }
        }

        public bool IsClearedByDamage()
        {
            return DicClearingDamageByType.Count > 0;
        }

        // True when the damage of a single attack or effect is enough to clear a square.
        public bool IsClearedBy(Dictionary<string, int> DicDamageByType)
        {
            foreach (KeyValuePair<string, int> LeastDamage in DicClearingDamageByType)
            {
                int Damage;
                if (DicDamageByType.TryGetValue(LeastDamage.Key, out Damage) && Damage >= LeastDamage.Value)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
