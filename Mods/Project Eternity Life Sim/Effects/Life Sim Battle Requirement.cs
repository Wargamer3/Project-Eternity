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
        public const string TookDamageRequirementName = "Life Sim Took Damage";
        public const string DealtDamageRequirementName = "Life Sim Dealt Damage";
        public const string BeforeSaveRequirementName = "Life Sim Before Save";
        public const string SaveResultRequirementName = "Life Sim Save Result";
        public const string CastsSpellRequirementName = "Life Sim Casts A Spell";
        public const string AllyReactionBenefitRequirementName = "Life Sim Ally Reaction Benefit";
        public const string WouldBeReducedToZeroHitPointsRequirementName = "Life Sim Would Be Reduced To Zero Hit Points";
        public const string ReducedToZeroHitPointsRequirementName = "Life Sim Reduced To Zero Hit Points";
        public const string WouldDieRequirementName = "Life Sim Would Die";
        public const string DiesRequirementName = "Life Sim Dies";
        public const string LandsFromFallRequirementName = "Life Sim Lands From A Fall";
        public const string GainsConditionRequirementName = "Life Sim Gains Condition";
        public const string CheckResultRequirementName = "Life Sim Check Result";
        public const string BarrierStruckRequirementName = "Life Sim Barrier Struck";
        public const string BarrierUserTurnStartRequirementName = "Life Sim Barrier User Turn Start";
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
        public const string SpellCreatureReachedRequirementName = "Life Sim Spell Creature Reached";
        public const string SpellSustainRequirementName = "Life Sim Spell Sustain";
        public const string SpellZoneEnterRequirementName = "Life Sim Spell Zone Enter";
        public const string SpellZoneLeaveRequirementName = "Life Sim Spell Zone Leave";
        public const string SpellZoneSquareEnterRequirementName = "Life Sim Spell Zone Square Enter";
        public const string SpellZoneMoveStartRequirementName = "Life Sim Spell Zone Move Start";
        public const string SpellZoneMovedRequirementName = "Life Sim Spell Zone Moved";
        public const string SpellUserTurnEndRequirementName = "Life Sim Spell User Turn End";
        public const string SpellEndRequirementName = "Life Sim Spell End";
        public const string SpellZoneTurnStartRequirementName = "Life Sim Spell Zone Turn Start";
        public const string SpellZoneTurnEndRequirementName = "Life Sim Spell Zone Turn End";
        public const string SpellTargetTurnStartRequirementName = "Life Sim Spell Target Turn Start";
        public const string SpellTargetTurnEndRequirementName = "Life Sim Spell Target Turn End";
        public const string SpellTargetDealtDamageRequirementName = "Life Sim Spell Target Dealt Damage";
        public const string SpellUserDealtDamageRequirementName = "Life Sim Spell User Dealt Damage";
        public const string SpellUserCastsSpellRequirementName = "Life Sim Spell User Casts Spell";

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
