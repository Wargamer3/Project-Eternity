namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One way to Strike the turn menu offers: the basic Strike, an attack of a battle form or a stance, or the weapon in hand, and whether it strikes to kill
    // with a weapon that usually knocks out. StanceWeapon is the attack of a stance or a battle form, null for the others.
    public sealed class EncounterStrikeVariant
    {
        public readonly EncounterOption Option;
        public readonly Weapon StanceWeapon;

        public EncounterStrikeVariant(EncounterOption Option, Weapon StanceWeapon)
        {
            this.Option = Option;
            this.StanceWeapon = StanceWeapon;
        }

        public Weapon GetWeapon(PlayerCharacter Character)
        {
            if (Option == EncounterOption.StanceStrike || Option == EncounterOption.LethalStanceStrike)
            {
                return StanceWeapon;
            }

            if (Option == EncounterOption.EquippedStrike || Option == EncounterOption.LethalEquippedStrike)
            {
                return Character.Combat.CurrentWeapon();
            }

            return OverworldEncounter.GetEncounterStrikeWeapon(Character);
        }

        public bool IsLethal()
        {
            return Option == EncounterOption.LethalStrike || Option == EncounterOption.LethalStanceStrike || Option == EncounterOption.LethalEquippedStrike;
        }

        // The name of the Strike in the turn menu.
        public string GetName(PlayerCharacter Character)
        {
            switch (Option)
            {
                case EncounterOption.StanceStrike:
                    return StanceWeapon.Name + " Strike";

                case EncounterOption.LethalStanceStrike:
                    return "Lethal " + StanceWeapon.Name + " Strike";

                case EncounterOption.EquippedStrike:
                    return "Equipped Weapon Strike";

                case EncounterOption.LethalEquippedStrike:
                    return "Lethal Equipped Weapon Strike";
            }

            string AttackName = string.Empty;
            CombatStance Stance = Character.Combat.GetActiveStance();
            if (Stance != null && Stance.GetStrikeWeapon(Character) != null)
            {
                AttackName = Stance.GetStrikeWeapon(Character).Name + " ";
            }

            if (Option == EncounterOption.LethalStrike)
            {
                return "Lethal " + AttackName + "Strike";
            }

            return AttackName + "Strike";
        }
    }
}
