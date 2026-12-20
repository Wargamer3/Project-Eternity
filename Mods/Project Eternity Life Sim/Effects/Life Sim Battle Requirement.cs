using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class LifeSimRequirement : BaseSkillRequirement
    {
        public const string BeforeStrikeRollRequirementName = "Life Sim Before Strike Roll";
        public const string BeforeStrikeDamageRequirementName = "Life Sim Before Strike Damage";
        public const string RefreshPassiveBonusesRequirementName = "Life Sim Refresh Passive Bonuses";
        public const string AfterStrikeHitRequirementName = "Life Sim After Strike Hit";
        public const string AfterStrikeReceivedRequirementName = "Life Sim After Strike Received";
        public const string AfterStanceUseRequirementName = "Life Sim After Stance Use";
        public const string AfterStrikePairRequirementName = "Life Sim After Strike Pair";
        public const string DefensiveRollRequirementName = "Life Sim Defensive Roll";
        public const string BeforeTargetedByAttackRequirementName = "Life Sim Before Targeted By Attack";
        public const string TargetedAttackWouldHitRequirementName = "Life Sim Targeted Attack Would Hit";
        public const string AfterTargetedAttackMissedRequirementName = "Life Sim After Targeted Attack Missed";
        public const string AfterTargetedAttackRollRequirementName = "Life Sim After Targeted Attack Roll";
        public const string TargetedAttackHitRequirementName = "Life Sim Targeted Attack Hit";
        public const string WouldTakeDamageRequirementName = "Life Sim Would Take Damage";
        public const string OpponentMovementRequirementName = "Life Sim Opponent Movement";
        public const string AfterMovementReactionStrikeRequirementName = "Life Sim After Movement Reaction Strike";
        public const string TurnEndRequirementName = "Life Sim Turn End";
        public const string BeforeAreaDamageRequirementName = "Life Sim Before Area Damage";
        public const string BeforeShovePushRequirementName = "Life Sim Before Shove Push";
        public const string AfterShovePushRequirementName = "Life Sim After Shove Push";
        public const string OpponentMovesAwayRequirementName = "Life Sim Opponent Moves Away";
        public const string OpponentEntersSpaceRequirementName = "Life Sim Opponent Enters Space";
        public const string ApplyWeaponPropertiesRequirementName = "Life Sim Apply Weapon Properties";
        public const string ArenaAuraPulseRequirementName = "Life Sim Arena Aura Pulse";
        public const string SpellCastCheckRequirementName = "Life Sim Spell Cast Check";
        public const string SpellTargetCheckRequirementName = "Life Sim Spell Target Check";
        public const string SpellCastRequirementName = "Life Sim Spell Cast";
        public const string SpellSustainRequirementName = "Life Sim Spell Sustain";
        public const string SpellZoneEnterRequirementName = "Life Sim Spell Zone Enter";
        public const string SpellZoneLeaveRequirementName = "Life Sim Spell Zone Leave";
        public const string SpellEndRequirementName = "Life Sim Spell End";
        public const string SpellZoneTurnStartRequirementName = "Life Sim Spell Zone Turn Start";
        public const string SpellZoneTurnEndRequirementName = "Life Sim Spell Zone Turn End";
        public const string SpellTargetTurnStartRequirementName = "Life Sim Spell Target Turn Start";
        public const string SpellTargetTurnEndRequirementName = "Life Sim Spell Target Turn End";

        protected readonly LifeSimCharacterParams Params;

        protected LifeSimRequirement(string EffectTypeName, LifeSimCharacterParams Params)
            : base(EffectTypeName)
        {
            this.Params = Params;
        }

        public override bool CanActivatePassive()
        {
            return false;
        }
    }
}
