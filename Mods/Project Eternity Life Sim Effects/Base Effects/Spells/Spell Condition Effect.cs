using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell gives its target a condition, by the degree of its save or of the spell attack. Added at the Spell Cast moment.
    public sealed class SpellConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Condition";

        private string _ConditionName = "Slowed";
        private int _Value = 1;
        private string _When = "Failure";
        private string _Status = "";
        private string _Circumstance = "";
        private int _CircumstanceValue = 0;
        private int _Actions = 0;
        private bool _LosesReaction = false;
        private bool _PreventsActions = false;
        private string _Flag = "";
        private int _Speed = 0;
        private string _Clock = "SourceStart";
        private int _Rounds = 1;
        private bool _EndsOnDamage = false;
        private bool _EscapeAgainstSpellDC = false;
        private int _SpellFloor = 0;
        private int _InteractionsToEnd = 0;
        private string _LastsWithCondition = "";
        private bool _NoHostileActionsAgainstSource = false;
        private bool _PenaltiesAgainstSourceOnly = false;
        private string _RecoverySave = "";
        private bool _RecoveryReducesRounds = false;
        private bool _RecoveryAtSpellUserTurnStart = false;
        private string _StatusPenaltyTraitPaths = "";
        private bool _FloorNeedsSight = false;
        private string _InteractionCheck = "";
        private string _QuickenedActions = "";

        public SpellConditionEffect()
            : base(Name, false)
        {
        }

        public SpellConditionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _Value = BR.ReadInt32();
            _When = BR.ReadString();
            _Status = BR.ReadString();
            _Circumstance = BR.ReadString();
            _CircumstanceValue = BR.ReadInt32();
            _Actions = BR.ReadInt32();
            _LosesReaction = BR.ReadBoolean();
            _PreventsActions = BR.ReadBoolean();
            _Flag = BR.ReadString();
            _Speed = BR.ReadInt32();
            _Clock = BR.ReadString();
            _Rounds = BR.ReadInt32();
            _EndsOnDamage = BR.ReadBoolean();
            _EscapeAgainstSpellDC = BR.ReadBoolean();
            _SpellFloor = BR.ReadInt32();
            _InteractionsToEnd = BR.ReadInt32();
            _LastsWithCondition = BR.ReadString();
            _NoHostileActionsAgainstSource = BR.ReadBoolean();
            _PenaltiesAgainstSourceOnly = BR.ReadBoolean();
            _RecoverySave = BR.ReadString();
            _RecoveryReducesRounds = BR.ReadBoolean();
            _RecoveryAtSpellUserTurnStart = BR.ReadBoolean();
            _StatusPenaltyTraitPaths = BR.ReadString();
            _FloorNeedsSight = BR.ReadBoolean();
            _InteractionCheck = BR.ReadString();
            _QuickenedActions = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_Value);
            BW.Write(_When);
            BW.Write(_Status);
            BW.Write(_Circumstance);
            BW.Write(_CircumstanceValue);
            BW.Write(_Actions);
            BW.Write(_LosesReaction);
            BW.Write(_PreventsActions);
            BW.Write(_Flag);
            BW.Write(_Speed);
            BW.Write(_Clock);
            BW.Write(_Rounds);
            BW.Write(_EndsOnDamage);
            BW.Write(_EscapeAgainstSpellDC);
            BW.Write(_SpellFloor);
            BW.Write(_InteractionsToEnd);
            BW.Write(_LastsWithCondition);
            BW.Write(_NoHostileActionsAgainstSource);
            BW.Write(_PenaltiesAgainstSourceOnly);
            BW.Write(_RecoverySave);
            BW.Write(_RecoveryReducesRounds);
            BW.Write(_RecoveryAtSpellUserTurnStart);
            BW.Write(_StatusPenaltyTraitPaths);
            BW.Write(_FloorNeedsSight);
            BW.Write(_InteractionCheck);
            BW.Write(_QuickenedActions);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            RollCondition SpellCondition = new RollCondition();
            SpellCondition.Name = _ConditionName;
            SpellCondition.Value = _Value;
            SpellCondition.When = _When;
            SpellCondition.Status = _Status;
            SpellCondition.Circumstance = _Circumstance;
            SpellCondition.CircumstanceValue = _CircumstanceValue;
            SpellCondition.Actions = _Actions;
            SpellCondition.LosesReaction = _LosesReaction;
            SpellCondition.PreventsActions = _PreventsActions;
            SpellCondition.Flag = _Flag;
            SpellCondition.Speed = _Speed;
            SpellCondition.Clock = _Clock;
            SpellCondition.Rounds = GetCountedRounds(_Clock, _Rounds, SpellCastContext.LastingSpell.SpellUser);
            SpellCondition.EndsOnDamage = _EndsOnDamage;
            SpellCondition.InteractionsToEnd = _InteractionsToEnd;
            SpellCondition.LastsWithCondition = _LastsWithCondition;
            SpellCondition.NoHostileActionsAgainstSource = _NoHostileActionsAgainstSource;
            SpellCondition.PenaltiesAgainstSourceOnly = _PenaltiesAgainstSourceOnly;
            SpellCondition.StatusPenaltyTraitPaths = _StatusPenaltyTraitPaths;
            SpellCondition.SourceDifficulty = SpellCastContext.DifficultyClass;
            SpellCondition.InteractionCheck = _InteractionCheck;
            SpellCondition.QuickenedActions = _QuickenedActions;
            // A reaction spell cast against an attack gives conditions whose penalty to the Same Attack counts for that attack's weapon, spell or ability.
            // The cast is checked before its trigger is known, as whether its user can cast it.
            if (SpellCastContext.Trigger != null)
            {
                SpellCondition.AttackSource = SpellCastContext.Trigger.AttackSource;
            }
            if (_RecoverySave.Length > 0)
            {
                SpellCondition.RecoverySave = _RecoverySave;
                SpellCondition.RecoveryDifficulty = SpellCastContext.DifficultyClass;
                SpellCondition.RecoveryReducesRounds = _RecoveryReducesRounds;
                SpellCondition.RecoveryAtSourceTurnStart = _RecoveryAtSpellUserTurnStart;
                if (SpellCastContext.Outcome.HasIncapacitation)
                {
                    SpellCondition.RecoveryIncapacitationRank = SpellCastContext.Outcome.IncapacitationRank;
                }
            }
            if (_EscapeAgainstSpellDC)
            {
                SpellCondition.EscapeDifficulty = SpellCastContext.DifficultyClass;
            }

            SpellCondition.OriginSpell = SpellCastContext.LastingSpell;
            if (_Clock == "Spell" || _SpellFloor > 0)
            {
                SpellCondition.Floor = _SpellFloor;
                SpellCondition.FloorNeedsSourceSight = _FloorNeedsSight;
                SpellCondition.SourceSpell = SpellCastContext.LastingSpell;
                SpellCastContext.LastingSpell.HoldsConditions = true;
            }

            SpellCastContext.ListCondition.Add(SpellCondition);
            return _ConditionName;
        }

        // The rounds of a duration until the end of a turn of the spell user count the turn the spell is cast in: one cast outside of it has one fewer to wait for.
        public static int GetCountedRounds(string Clock, int Rounds, PlayerCharacter SpellUser)
        {
            if (Clock != "SourceEnd" || SpellUser.Combat.CombatEncounter == null || SpellUser.Combat.CombatEncounter.Fight.Acting == SpellUser)
            {
                return Rounds;
            }

            return Math.Max(1, Rounds - 1);
        }

        protected override BaseEffect DoCopy()
        {
            SpellConditionEffect NewEffect = new SpellConditionEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._Value = _Value;
            NewEffect._When = _When;
            NewEffect._Status = _Status;
            NewEffect._Circumstance = _Circumstance;
            NewEffect._CircumstanceValue = _CircumstanceValue;
            NewEffect._Actions = _Actions;
            NewEffect._LosesReaction = _LosesReaction;
            NewEffect._PreventsActions = _PreventsActions;
            NewEffect._Flag = _Flag;
            NewEffect._Speed = _Speed;
            NewEffect._Clock = _Clock;
            NewEffect._Rounds = _Rounds;
            NewEffect._EndsOnDamage = _EndsOnDamage;
            NewEffect._EscapeAgainstSpellDC = _EscapeAgainstSpellDC;
            NewEffect._SpellFloor = _SpellFloor;
            NewEffect._InteractionsToEnd = _InteractionsToEnd;
            NewEffect._LastsWithCondition = _LastsWithCondition;
            NewEffect._NoHostileActionsAgainstSource = _NoHostileActionsAgainstSource;
            NewEffect._PenaltiesAgainstSourceOnly = _PenaltiesAgainstSourceOnly;
            NewEffect._RecoverySave = _RecoverySave;
            NewEffect._RecoveryReducesRounds = _RecoveryReducesRounds;
            NewEffect._RecoveryAtSpellUserTurnStart = _RecoveryAtSpellUserTurnStart;
            NewEffect._StatusPenaltyTraitPaths = _StatusPenaltyTraitPaths;
            NewEffect._FloorNeedsSight = _FloorNeedsSight;
            NewEffect._InteractionCheck = _InteractionCheck;
            NewEffect._QuickenedActions = _QuickenedActions;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellConditionEffect CopyEffect = (SpellConditionEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _Value = CopyEffect._Value;
            _When = CopyEffect._When;
            _Status = CopyEffect._Status;
            _Circumstance = CopyEffect._Circumstance;
            _CircumstanceValue = CopyEffect._CircumstanceValue;
            _Actions = CopyEffect._Actions;
            _LosesReaction = CopyEffect._LosesReaction;
            _PreventsActions = CopyEffect._PreventsActions;
            _Flag = CopyEffect._Flag;
            _Speed = CopyEffect._Speed;
            _Clock = CopyEffect._Clock;
            _Rounds = CopyEffect._Rounds;
            _EndsOnDamage = CopyEffect._EndsOnDamage;
            _EscapeAgainstSpellDC = CopyEffect._EscapeAgainstSpellDC;
            _SpellFloor = CopyEffect._SpellFloor;
            _InteractionsToEnd = CopyEffect._InteractionsToEnd;
            _LastsWithCondition = CopyEffect._LastsWithCondition;
            _NoHostileActionsAgainstSource = CopyEffect._NoHostileActionsAgainstSource;
            _PenaltiesAgainstSourceOnly = CopyEffect._PenaltiesAgainstSourceOnly;
            _RecoverySave = CopyEffect._RecoverySave;
            _RecoveryReducesRounds = CopyEffect._RecoveryReducesRounds;
            _RecoveryAtSpellUserTurnStart = CopyEffect._RecoveryAtSpellUserTurnStart;
            _StatusPenaltyTraitPaths = CopyEffect._StatusPenaltyTraitPaths;
            _FloorNeedsSight = CopyEffect._FloorNeedsSight;
            _InteractionCheck = CopyEffect._InteractionCheck;
            _QuickenedActions = CopyEffect._QuickenedActions;
        }

        #region Properties

        [Category("Condition")]
        [Description("Name of the condition.")]
        [DefaultValue("Slowed")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }
            set
            {
                _ConditionName = value;
            }
        }

        [Category("Condition")]
        [Description("Value of the condition.")]
        [DefaultValue(1)]
        public int Value
        {
            get
            {
                return _Value;
            }
            set
            {
                _Value = value;
            }
        }

        [Category("Condition")]
        [Description("Save degree: Critical, Success, FailureOnly, Failure (both failures) or CriticalFailure. Spell attack: Hit or Critical. Always: any degree. MoveStopped or MoveStoppedBySolid: the spell's forced movement stops short.")]
        [DefaultValue("Failure")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        [Category("Penalties")]
        [Description("Comma-separated rolls that take the value as a status penalty. Attack, AC, Fortitude, Reflex, Will, Spell, STR, DEX, CON, INT, WIS, CHA. "
            + "Same Attack: the attacks with the weapon, spell or ability of the attack that triggered the reaction spell.")]
        [DefaultValue("")]
        public string Status
        {
            get
            {
                return _Status;
            }
            set
            {
                _Status = value;
            }
        }

        [Category("Penalties")]
        [Description("Comma-separated rolls that take CircumstanceValue as a circumstance penalty.")]
        [DefaultValue("")]
        public string Circumstance
        {
            get
            {
                return _Circumstance;
            }
            set
            {
                _Circumstance = value;
            }
        }

        [Category("Penalties")]
        [Description("Circumstance penalty to the rolls of Circumstance.")]
        [DefaultValue(0)]
        public int CircumstanceValue
        {
            get
            {
                return _CircumstanceValue;
            }
            set
            {
                _CircumstanceValue = value;
            }
        }

        [Category("Actions")]
        [Description("Actions the condition takes from each of the target's turns, as slowed or stunned do.")]
        [DefaultValue(0)]
        public int Actions
        {
            get
            {
                return _Actions;
            }
            set
            {
                _Actions = value;
            }
        }

        [Category("Actions")]
        [Description("The target cannot use reactions while it has the condition.")]
        [DefaultValue(false)]
        public bool LosesReaction
        {
            get
            {
                return _LosesReaction;
            }
            set
            {
                _LosesReaction = value;
            }
        }

        [Category("Actions")]
        [Description("The target cannot act while it has the condition.")]
        [DefaultValue(false)]
        public bool PreventsActions
        {
            get
            {
                return _PreventsActions;
            }
            set
            {
                _PreventsActions = value;
            }
        }

        [Category("State")]
        [Description("State the condition puts the target in, such as Immobilized.")]
        [DefaultValue("")]
        public string Flag
        {
            get
            {
                return _Flag;
            }
            set
            {
                _Flag = value;
            }
        }

        [Category("State")]
        [Description("Penalty to the target's Speeds, in feet.")]
        [DefaultValue(0)]
        public int Speed
        {
            get
            {
                return _Speed;
            }
            set
            {
                _Speed = value;
            }
        }

        [Category("Duration")]
        [Description("SourceStart/SourceEnd: spell user's turns. Start/End: target's turns (End lowers the value). Spell: until the spell ends. Persistent: while its persistent damage lasts. Attack: until the target's next attack roll. Attacked: until the next attack against the target is resolved. ActionRecovery. Empty: target's turn ends, or its own clock with 0 rounds.")]
        [DefaultValue("SourceStart")]
        public string Clock
        {
            get
            {
                return _Clock;
            }
            set
            {
                _Clock = value;
            }
        }

        [Category("Duration")]
        [Description("Rounds the condition lasts. 0 lasts until it is removed.")]
        [DefaultValue(1)]
        public int Rounds
        {
            get
            {
                return _Rounds;
            }
            set
            {
                _Rounds = value;
            }
        }

        [Category("Duration")]
        [Description("The condition ends when the target takes damage.")]
        [DefaultValue(false)]
        public bool EndsOnDamage
        {
            get
            {
                return _EndsOnDamage;
            }
            set
            {
                _EndsOnDamage = value;
            }
        }

        [Category("Duration")]
        [Description("The target can end the condition by Escaping against the spell DC.")]
        [DefaultValue(false)]
        public bool EscapeAgainstSpellDC
        {
            get
            {
                return _EscapeAgainstSpellDC;
            }
            set
            {
                _EscapeAgainstSpellDC = value;
            }
        }

        [Category("Duration")]
        [Description("Lowest value the condition keeps while the spell lasts, such as a sickened value that can't be reduced below 1. 0 for none.")]
        [DefaultValue(0)]
        public int SpellFloor
        {
            get
            {
                return _SpellFloor;
            }
            set
            {
                _SpellFloor = value;
            }
        }

        [Category("Duration")]
        [Description("How many Interact actions end the condition, as rubbing its eyes ends a spell's blindness. 0 when no action ends it.")]
        [DefaultValue(0)]
        public int InteractionsToEnd
        {
            get
            {
                return _InteractionsToEnd;
            }
            set
            {
                _InteractionsToEnd = value;
            }
        }

        [Category("Duration")]
        [Description("The name of a condition the target must keep for this one to last, as slowed for as long as it's sickened. Empty for none.")]
        [DefaultValue("")]
        public string LastsWithCondition
        {
            get
            {
                return _LastsWithCondition;
            }
            set
            {
                _LastsWithCondition = value;
            }
        }

        [Category("Spell User")]
        [Description("True when the target can't use hostile actions against the spell user.")]
        [DefaultValue(false)]
        public bool NoHostileActionsAgainstSource
        {
            get
            {
                return _NoHostileActionsAgainstSource;
            }
            set
            {
                _NoHostileActionsAgainstSource = value;
            }
        }

        [Category("Spell User")]
        [Description("True when the condition's penalties count only for the target's rolls against the spell user, such as its attack rolls against you.")]
        [DefaultValue(false)]
        public bool PenaltiesAgainstSourceOnly
        {
            get
            {
                return _PenaltiesAgainstSourceOnly;
            }
            set
            {
                _PenaltiesAgainstSourceOnly = value;
            }
        }

        [Category("Duration")]
        [Description("The save the target attempts against the spell DC at the end of each of its turns to end the condition, as Will against confusion. Empty for none.")]
        [DefaultValue("")]
        public string RecoverySave
        {
            get
            {
                return _RecoverySave;
            }
            set
            {
                _RecoverySave = value;
            }
        }

        [Category("Duration")]
        [Description("True when a success at the recovery save takes a round off the condition and a critical success ends it, as paralyzed for 4 rounds.")]
        [DefaultValue(false)]
        public bool RecoveryReducesRounds
        {
            get
            {
                return _RecoveryReducesRounds;
            }
            set
            {
                _RecoveryReducesRounds = value;
            }
        }

        [Category("Duration")]
        [Description("True when the target attempts the recovery save at the start of each of the spell user's turns instead of at the end of its own, as a hex.")]
        [DefaultValue(false)]
        public bool RecoveryAtSpellUserTurnStart
        {
            get
            {
                return _RecoveryAtSpellUserTurnStart;
            }
            set
            {
                _RecoveryAtSpellUserTurnStart = value;
            }
        }

        [Category("Duration")]
        [Description("True when the SpellFloor holds only while the spell user sees the target, as an envious gaze.")]
        [DefaultValue(false)]
        public bool FloorNeedsSight
        {
            get
            {
                return _FloorNeedsSight;
            }
            set
            {
                _FloorNeedsSight = value;
            }
        }

        [Category("Penalties")]
        [Description("The trait paths, separated by |, of the effects the status penalty counts against, such as Emotion for a penalty to saves against your emotion effects. Empty for any effect.")]
        [DefaultValue("")]
        public string StatusPenaltyTraitPaths
        {
            get
            {
                return _StatusPenaltyTraitPaths;
            }
            set
            {
                _StatusPenaltyTraitPaths = value;
            }
        }

        [Category("Duration")]
        [Description("The check against the spell DC that each Interact action at ending the condition needs, Athletics or Acrobatics, or a save, as Fortitude. Empty for none. The flag InteractionOncePerRound allows one such action per round.")]
        [DefaultValue("")]
        public string InteractionCheck
        {
            get
            {
                return _InteractionCheck;
            }
            set
            {
                _InteractionCheck = value;
            }
        }

        [Category("Actions")]
        [Description("For quickened: the actions its extra action can be used for, separated by |: Strike, Stride, or the path of a capability such as Encounter Actions/Step. Empty for none.")]
        [DefaultValue("")]
        public string QuickenedActions
        {
            get
            {
                return _QuickenedActions;
            }
            set
            {
                _QuickenedActions = value;
            }
        }

        #endregion
    }
}
