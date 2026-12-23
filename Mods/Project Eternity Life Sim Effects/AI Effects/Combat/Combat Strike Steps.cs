using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class CombatStrikeStep : CombatTurnStep
    {
        private readonly PlayerCharacter Target;
        private readonly Weapon StrikeWeapon;
        private readonly bool ThrowsWeapon;

        public CombatStrikeStep(PlayerCharacter Owner, OverworldEncounter Encounter, PlayerCharacter Target, Weapon StrikeWeapon)
            : this(Owner, Encounter, Target, StrikeWeapon, false)
        {
        }

        public CombatStrikeStep(PlayerCharacter Owner, OverworldEncounter Encounter, PlayerCharacter Target, Weapon StrikeWeapon, bool ThrowsWeapon)
            : base("Strike", Owner, Encounter)
        {
            this.Target = Target;
            this.StrikeWeapon = StrikeWeapon;
            this.ThrowsWeapon = ThrowsWeapon;
        }

        protected override bool UseTurnAction()
        {
            string DamageType = StrikeChoiceAI.GetAIBestDamageType(Owner, StrikeWeapon, PracticeMath.GetVersatileTypes(Owner, StrikeWeapon), Target);
            return Encounter.StrikeWithWeapon(Owner, Target, StrikeWeapon, new StrikeChoice(false, DamageType, ThrowsWeapon, false));
        }

        protected override AutomatedAction Copy()
        {
            return new CombatStrikeStep(Owner, Encounter, Target, StrikeWeapon, ThrowsWeapon);
        }
    }

    /// <summary>
    /// Makes both attacks of a capability's strike pair against the same target, with the attack the owner has when the step runs.
    /// </summary>
    public sealed class CombatStrikePairStep : CombatTurnStep
    {
        private readonly PlayerCharacter Target;
        private readonly CharacterCapability StrikePairCapability;
        private readonly UnarmedStrikePair BasePair;

        public CombatStrikePairStep(PlayerCharacter Owner, OverworldEncounter Encounter, PlayerCharacter Target, CharacterCapability StrikePairCapability, UnarmedStrikePair BasePair)
            : base("StrikePair", Owner, Encounter)
        {
            this.Target = Target;
            this.StrikePairCapability = StrikePairCapability;
            this.BasePair = BasePair;
        }

        protected override bool UseTurnAction()
        {
            UnarmedStrikePair StrikePair = OverworldEncounter.GetStrikePair(Owner, BasePair, false);

            return Encounter.UseStrikePair(Owner, StrikePairCapability, StrikePair, Target, Target, false, false);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatStrikePairStep(Owner, Encounter, Target, StrikePairCapability, BasePair);
        }
    }

    public sealed class CombatStanceStep : CombatTurnStep
    {
        private readonly CharacterCapability StanceCapability;

        public CombatStanceStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability StanceCapability)
            : base("EnterStance", Owner, Encounter)
        {
            this.StanceCapability = StanceCapability;
        }

        protected override bool UseTurnAction()
        {
            return Encounter.UseStance(Owner, StanceCapability);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatStanceStep(Owner, Encounter, StanceCapability);
        }
    }

    public sealed class CombatAreaStrikeStep : CombatTurnStep
    {
        private readonly CharacterCapability AreaStrikeCapability;
        private readonly StanceAreaStrike AreaStrike;
        private readonly AreaStrikeShapes AreaShape;
        private readonly Vector3 AimPosition;

        public CombatAreaStrikeStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability AreaStrikeCapability, StanceAreaStrike AreaStrike,
            AreaStrikeShapes AreaShape, Vector3 AimPosition)
            : base("AreaStrike", Owner, Encounter)
        {
            this.AreaStrikeCapability = AreaStrikeCapability;
            this.AreaStrike = AreaStrike;
            this.AreaShape = AreaShape;
            this.AimPosition = AimPosition;
        }

        protected override bool UseTurnAction()
        {
            return AreaStrike.Use(Owner, AreaStrikeCapability, AreaShape, AimPosition, false);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatAreaStrikeStep(Owner, Encounter, AreaStrikeCapability, AreaStrike, AreaShape, AimPosition);
        }
    }

    public sealed class CombatThrownStrikeStep : CombatTurnStep
    {
        private readonly CharacterCapability ThrowCapability;
        private readonly ReturningThrowStance ThrowStance;
        private readonly Weapon ThrownWeapon;
        private readonly PlayerCharacter Target;

        public CombatThrownStrikeStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability ThrowCapability, ReturningThrowStance ThrowStance,
            Weapon ThrownWeapon, PlayerCharacter Target)
            : base("ThrownStrike", Owner, Encounter)
        {
            this.ThrowCapability = ThrowCapability;
            this.ThrowStance = ThrowStance;
            this.ThrownWeapon = ThrownWeapon;
            this.Target = Target;
        }

        protected override bool UseTurnAction()
        {
            return Encounter.UseThrownStrike(Owner, ThrowCapability, ThrowStance, ThrownWeapon, Target, false);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatThrownStrikeStep(Owner, Encounter, ThrowCapability, ThrowStance, ThrownWeapon, Target);
        }
    }

    /// <summary>
    /// One Strike with the unarmed attack of the owner, for the cost of the capability.
    /// </summary>
    public sealed class CombatUnarmedStrikeStep : CombatTurnStep
    {
        private readonly CharacterCapability StrikeCapability;
        private readonly Weapon UnarmedAttack;
        private readonly PlayerCharacter Target;

        public CombatUnarmedStrikeStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability StrikeCapability, Weapon UnarmedAttack, PlayerCharacter Target)
            : base("UnarmedStrike", Owner, Encounter)
        {
            this.StrikeCapability = StrikeCapability;
            this.UnarmedAttack = UnarmedAttack;
            this.Target = Target;
        }

        protected override bool UseTurnAction()
        {
            return Encounter.UseUnarmedStrike(Owner, StrikeCapability, UnarmedAttack, Target, false);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatUnarmedStrikeStep(Owner, Encounter, StrikeCapability, UnarmedAttack, Target);
        }
    }

    /// <summary>
    /// One Strike that delivers a spell, with the extra damage type chosen for it.
    /// </summary>
    public sealed class CombatSpellStrikeStep : CombatTurnStep
    {
        private readonly CharacterCapability SpellCapability;
        private readonly CastableSpell StrikeSpell;
        private readonly Weapon StrikeAttack;
        private readonly int ActionCost;
        private readonly PlayerCharacter Target;
        private readonly string DamageType;

        public CombatSpellStrikeStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability SpellCapability, CastableSpell StrikeSpell, Weapon StrikeAttack,
            int ActionCost, PlayerCharacter Target, string DamageType)
            : base("SpellStrike", Owner, Encounter)
        {
            this.SpellCapability = SpellCapability;
            this.StrikeSpell = StrikeSpell;
            this.StrikeAttack = StrikeAttack;
            this.ActionCost = ActionCost;
            this.Target = Target;
            this.DamageType = DamageType;
        }

        protected override bool UseTurnAction()
        {
            return Encounter.UseSpellStrike(Owner, SpellCapability, StrikeSpell, StrikeAttack, ActionCost, Target, false, DamageType);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatSpellStrikeStep(Owner, Encounter, SpellCapability, StrikeSpell, StrikeAttack, ActionCost, Target, DamageType);
        }
    }

    /// <summary>
    /// Both Strikes of a pair that delivers a spell against the same target, each with the same extra damage type.
    /// </summary>
    public sealed class CombatSpellStrikePairStep : CombatTurnStep
    {
        private readonly CharacterCapability SpellCapability;
        private readonly CastableSpell StrikeSpell;
        private readonly UnarmedStrikePair StrikePair;
        private readonly int ActionCost;
        private readonly string StrikePairPath;
        private readonly PlayerCharacter Target;
        private readonly string DamageType;

        public CombatSpellStrikePairStep(PlayerCharacter Owner, OverworldEncounter Encounter, CharacterCapability SpellCapability, CastableSpell StrikeSpell, UnarmedStrikePair StrikePair,
            int ActionCost, string StrikePairPath, PlayerCharacter Target, string DamageType)
            : base("SpellStrikePair", Owner, Encounter)
        {
            this.SpellCapability = SpellCapability;
            this.StrikeSpell = StrikeSpell;
            this.StrikePair = StrikePair;
            this.ActionCost = ActionCost;
            this.StrikePairPath = StrikePairPath;
            this.Target = Target;
            this.DamageType = DamageType;
        }

        protected override bool UseTurnAction()
        {
            return Encounter.UseSpellStrikePair(Owner, SpellCapability, StrikeSpell, StrikePair, ActionCost, StrikePairPath, Target, Target, false, false, DamageType, DamageType);
        }

        protected override AutomatedAction Copy()
        {
            return new CombatSpellStrikePairStep(Owner, Encounter, SpellCapability, StrikeSpell, StrikePair, ActionCost, StrikePairPath, Target, DamageType);
        }
    }
}
