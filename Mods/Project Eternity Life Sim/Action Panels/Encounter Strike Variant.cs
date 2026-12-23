namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One way to Strike the turn menu offers: the attack it uses, and what the character decides for the Strike. NamedAttack is an attack of a battle form, a stance or the
    // character's body, or the weapon in its other hand, null for the other sources.
    public sealed class EncounterStrikeVariant
    {
        public enum StrikeSources { Basic, Equipped, Named }

        public readonly StrikeSources Source;
        public readonly Weapon NamedAttack;
        public readonly StrikeChoice Choice;

        public EncounterStrikeVariant(StrikeSources Source, Weapon NamedAttack, StrikeChoice Choice)
        {
            this.Source = Source;
            this.NamedAttack = NamedAttack;
            this.Choice = Choice;
        }

        public Weapon GetWeapon(PlayerCharacter Character)
        {
            switch (Source)
            {
                case StrikeSources.Named:
                    return NamedAttack;

                case StrikeSources.Equipped:
                    return Character.Combat.CurrentWeapon();

                default:
                    return OverworldEncounter.GetEncounterStrikeWeapon(Character);
            }
        }

        public bool Strike(OverworldEncounter Encounter, PlayerCharacter Character, PlayerCharacter Target)
        {
            switch (Source)
            {
                case StrikeSources.Named:
                    return Encounter.UseNamedStrike(Character, Target, NamedAttack, Choice);

                case StrikeSources.Equipped:
                    return Encounter.UseEquippedStrike(Character, Target, Choice);

                default:
                    return Encounter.TryStrike(Character, Target, Choice);
            }
        }

        // What the Strike does, for the bottom of the turn menu.
        public string GetDescription(PlayerCharacter Character)
        {
            if (Choice.ThrowsWeapon)
            {
                return "Throw the weapon at a creature. It leaves your hand and falls beside the target: pick it up to use it again.";
            }

            if (Choice.FiresAllBarrels)
            {
                return "Fire every barrel at once for a larger damage die. Each barrel is then reloaded by itself.";
            }

            if (Choice.UseLethalDamage)
            {
                return "Strike to kill with a weapon that usually knocks out instead. The attack takes a circumstance penalty.";
            }

            if (Choice.DamageType.Length > 0)
            {
                return "Strike with another side of the weapon: the damage is " + Choice.DamageType.ToLowerInvariant() + " instead of " + GetWeapon(Character).DamageType.ToLowerInvariant() + ".";
            }

            switch (Source)
            {
                case StrikeSources.Named:
                    return GetNamedAttackDescription(Character);

                case StrikeSources.Equipped:
                    return "Strike with the weapon in your hands instead of the attack your stance gives.";

                default:
                    return "Attack a creature within reach. Clicking an enemy does the same.";
            }
        }

        private string GetNamedAttackDescription(PlayerCharacter Character)
        {
            if (Character.BattleForm.HasForm())
            {
                return "Strike with an attack of the form you took.";
            }

            if (Character.UnarmedAttacks.IsSpellAttack(NamedAttack))
            {
                return "Strike with an attack one of your spells gives you.";
            }

            if (Character.UnarmedAttacks.GetWeapons().Contains(NamedAttack))
            {
                return "Strike with an attack of your own body instead of the weapon you hold.";
            }

            if (Character.Combat.IsHoldingWeapon(NamedAttack))
            {
                return "Strike with the weapon in your other hand.";
            }

            return "Strike with an attack your stance gives.";
        }

        // The name of the Strike in the turn menu.
        public string GetName(PlayerCharacter Character)
        {
            string Name = GetAttackName(Character) + "Strike";
            if (Choice.ThrowsWeapon)
            {
                Name = "Throw " + GetWeapon(Character).Name;
            }

            if (Choice.FiresAllBarrels)
            {
                Name += " With All Barrels";
            }

            if (Choice.UseLethalDamage)
            {
                Name = "Lethal " + Name;
            }

            if (Choice.DamageType.Length > 0)
            {
                Name += " (" + Choice.DamageType + ")";
            }

            return Name;
        }

        // The name of the attack before the word Strike, empty for the basic Strike with the weapon in hand.
        private string GetAttackName(PlayerCharacter Character)
        {
            switch (Source)
            {
                case StrikeSources.Named:
                    return NamedAttack.Name + " ";

                case StrikeSources.Equipped:
                    return "Equipped Weapon ";
            }

            CombatStance Stance = Character.Combat.GetActiveStance();
            if (Stance != null && Stance.GetStrikeWeapon(Character) != null)
            {
                return Stance.GetStrikeWeapon(Character).Name + " ";
            }

            return string.Empty;
        }
    }
}
