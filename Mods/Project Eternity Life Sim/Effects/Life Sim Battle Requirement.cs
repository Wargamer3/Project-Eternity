using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class LifeSimRequirement : BaseSkillRequirement
    {
        public const string RollsInitiativeRequirementName = "Life Sim Rolls Initiative";
        public const string BeforeInitiativeRequirementName = "Life Sim Before Initiative";
        public const string LeavesHidingRequirementName = "Life Sim Leaves Hiding";
        public const string GainsCoverRequirementName = "Life Sim Gains Cover";
        public const string MadeCheckRequirementName = "Life Sim Made A Check";
        public const string ShapesSpellRequirementName = "Life Sim Shapes Spell";
        public const string SustainsSpellRequirementName = "Life Sim Sustains Spell";
        public const string StartsTurnRequirementName = "Life Sim Starts Turn";
        public const string EndsTurnRequirementName = "Life Sim Ends Turn";
        public const string AllySeeksRequirementName = "Life Sim Ally Seeks";
        public const string BeforeStrikeRollRequirementName = "Life Sim Before Strike Roll";
        public const string BeforeStrikeDamageRequirementName = "Life Sim Before Strike Damage";
        public const string RefreshPassiveBonusesRequirementName = "Life Sim Refresh Passive Bonuses";
        public const string AfterStrikeHitRequirementName = "Life Sim After Strike Hit";
        public const string AfterStrikeMissedRequirementName = "Life Sim After Strike Missed";
        public const string StrikeHitReactionRequirementName = "Life Sim Strike Hit Reaction";
        public const string AfterStrikeReceivedRequirementName = "Life Sim After Strike Received";
        public const string AfterStanceUseRequirementName = "Life Sim After Stance Use";
        public const string BeforeStrikePairRequirementName = "Life Sim Before Strike Pair";
        public const string AfterStrikePairRequirementName = "Life Sim After Strike Pair";
        public const string MadeStrikePairRequirementName = "Life Sim Made Strike Pair";
        public const string DefensiveRollRequirementName = "Life Sim Defensive Roll";
        public const string UsesAnActionRequirementName = "Life Sim Uses An Action";
        public const string TargetedByHostileActionRequirementName = "Life Sim Targeted By Hostile Action";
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
        public const string LandedUnharmedRequirementName = "Life Sim Landed Unharmed";
        public const string GainsConditionRequirementName = "Life Sim Gains Condition";
        public const string OwnRollFailsRequirementName = "Life Sim Own Roll Fails";
        public const string AllyRollFailsRequirementName = "Life Sim Ally Roll Fails";
        public const string FateTwistedRequirementName = "Life Sim Fate Twisted";
        public const string BeforeRecoveryCheckRequirementName = "Life Sim Before Recovery Check";
        public const string GrowsRequirementName = "Life Sim Grows";
        public const string AllyTransformsRequirementName = "Life Sim Ally Transforms";
        public const string OwnItemBreaksRequirementName = "Life Sim Own Item Breaks";
        public const string SeekFailsRequirementName = "Life Sim Seek Fails";
        public const string SeekFindsRequirementName = "Life Sim Seek Finds";
        public const string WouldBeMovedRequirementName = "Life Sim Would Be Moved";
        public const string CompletesLastActionRequirementName = "Life Sim Completes Last Action";
        public const string CastsOwnSpellRequirementName = "Life Sim Casts Own Spell";
        public const string CheckResultRequirementName = "Life Sim Check Result";
        public const string RegainsConsciousnessRequirementName = "Life Sim Regains Consciousness";
        public const string TouchedRequirementName = "Life Sim Touched";
        public const string GrabbedRequirementName = "Life Sim Grabbed";
        public const string EscapesRequirementName = "Life Sim Escapes";
        public const string BarrierStruckRequirementName = "Life Sim Barrier Struck";
        public const string BarrierSectionDestroyedRequirementName = "Life Sim Barrier Section Destroyed";
        public const string BarrierUserTurnStartRequirementName = "Life Sim Barrier User Turn Start";
        public const string OpponentMovementRequirementName = "Life Sim Opponent Movement";
        public const string OpponentMovedRequirementName = "Life Sim Opponent Moved";
        public const string FinishedMoveRequirementName = "Life Sim Finished A Move";
        public const string OpponentOpeningRequirementName = "Life Sim Opponent Opening";
        public const string AfterMovementReactionStrikeRequirementName = "Life Sim After Movement Reaction Strike";
        public const string TurnEndRequirementName = "Life Sim Turn End";
        public const string BeforeAreaDamageRequirementName = "Life Sim Before Area Damage";
        public const string BeforeShovePushRequirementName = "Life Sim Before Shove Push";
        public const string AfterShovePushRequirementName = "Life Sim After Shove Push";
        public const string AfterManeuverSuccessRequirementName = "Life Sim After Maneuver Success";
        public const string AfterRecallKnowledgeRequirementName = "Life Sim After Recall Knowledge";
        public const string AfterFeintRequirementName = "Life Sim After Feint";
        public const string OpponentManeuverRequirementName = "Life Sim Opponent Maneuver";
        public const string AfterSneakRequirementName = "Life Sim After Sneak";
        public const string OpponentMovesAwayRequirementName = "Life Sim Opponent Moves Away";
        public const string OpponentEntersSpaceRequirementName = "Life Sim Opponent Enters Space";
        public const string ApplyWeaponPropertiesRequirementName = "Life Sim Apply Weapon Properties";
        public const string ChoosesCastGestureRequirementName = "Life Sim Chooses Cast Gesture";
        public const string ChoosesManeuverGestureRequirementName = "Life Sim Chooses Maneuver Gesture";
        public const string ArenaAuraPulseRequirementName = "Life Sim Arena Aura Pulse";
        public const string SpellCastCheckRequirementName = "Life Sim Spell Cast Check";
        public const string SpellTargetCheckRequirementName = "Life Sim Spell Target Check";
        public const string SpellCastRequirementName = "Life Sim Spell Cast";
        public const string SpellCreatureReachedRequirementName = "Life Sim Spell Creature Reached";
        public const string SpellSustainRequirementName = "Life Sim Spell Sustain";
        public const string SpellZoneEnterRequirementName = "Life Sim Spell Zone Enter";
        public const string SpellZoneLeaveRequirementName = "Life Sim Spell Zone Leave";
        public const string SpellZoneSquareEnterRequirementName = "Life Sim Spell Zone Square Enter";
        public const string SpellSpaceCrossedRequirementName = "Life Sim Spell Space Crossed";
        public const string SpellUserPassesCreatureRequirementName = "Life Sim Spell User Passes Creature";
        public const string SpellZoneMoveStartRequirementName = "Life Sim Spell Zone Move Start";
        public const string SpellZoneStrikeStartRequirementName = "Life Sim Spell Zone Strike Start";
        public const string SpellZoneCastStartRequirementName = "Life Sim Spell Zone Cast Start";
        public const string SpellZoneMovedRequirementName = "Life Sim Spell Zone Moved";
        public const string SpellUserTurnEndRequirementName = "Life Sim Spell User Turn End";
        public const string SpellUserTurnStartRequirementName = "Life Sim Spell User Turn Start";
        public const string SpellEndRequirementName = "Life Sim Spell End";
        public const string SpellGuardDestroyedRequirementName = "Life Sim Spell Guard Destroyed";
        public const string SpellStopsAttackRequirementName = "Life Sim Spell Stops Attack";
        public const string SpellConditionWorkedOffRequirementName = "Life Sim Spell Condition Worked Off";
        public const string SpellDismissRequirementName = "Life Sim Spell Dismiss";
        public const string SpellZoneTurnStartRequirementName = "Life Sim Spell Zone Turn Start";
        public const string SpellZoneTurnEndRequirementName = "Life Sim Spell Zone Turn End";
        public const string SpellTargetTurnStartRequirementName = "Life Sim Spell Target Turn Start";
        public const string SpellTargetTurnEndRequirementName = "Life Sim Spell Target Turn End";
        public const string SpellTargetDealtDamageRequirementName = "Life Sim Spell Target Dealt Damage";
        public const string SpellTargetStrikeDamageRequirementName = "Life Sim Spell Target Strike Damage";
        public const string SpellDismissedOnHitRequirementName = "Life Sim Spell Dismissed On Hit";
        public const string SpellUserDealtDamageRequirementName = "Life Sim Spell User Dealt Damage";
        public const string SpellUserCastsSpellRequirementName = "Life Sim Spell User Casts Spell";
        public const string ActsWithoutReactionRequirementName = "Life Sim Acts Without Reaction";
        public const string SpellUserReactsRequirementName = "Life Sim Spell User Reacts";

        protected readonly LifeSimCharacterParams Params;

        protected LifeSimRequirement(string EffectTypeName, LifeSimCharacterParams Params)
            : base(EffectTypeName)
        {
            this.Params = Params;
        }

        // True when one of the skill's activations has the requirement, such as the moment it acts at.
        public static bool HasRequirement(BaseAutomaticSkill Skill, string RequirementName)
        {
            foreach (BaseSkillActivation ActiveActivation in Skill.CurrentSkillLevel.ListActivation)
            {
                foreach (BaseSkillRequirement ActiveRequirement in ActiveActivation.ListRequirement)
                {
                    if (ActiveRequirement.SkillRequirementName == RequirementName)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public override bool CanActivatePassive()
        {
            return false;
        }
    }
}
