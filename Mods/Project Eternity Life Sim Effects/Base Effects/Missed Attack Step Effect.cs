using System.Collections.Generic;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the attack against the character has missed, it Steps, as a spell that lets it Step away from the attacker. The player chooses where;
    // the AI steps away from the attacker. Used at the After Targeted Attack Missed moment.
    public sealed class MissedAttackStepEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Missed Attack Step";

        private int _MinimumSpeedFeet = 10;
        private int _DistanceFeet = 5;

        public MissedAttackStepEffect()
            : base(Name, false)
        {
        }

        public MissedAttackStepEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumSpeedFeet = BR.ReadInt32();
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MinimumSpeedFeet);
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Self.Combat.CombatEncounter != null;
        }

        // The AI always uses it.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Stepper = Params.BattleContext.Self;
            LifeSimTargetedAttackContext TargetedAttackContext = Params.TargetedAttackContext;
            GrantedMoveRules StepRules = new GrantedMoveRules();
            StepRules.AllowedMoves = GrantedMoveRules.Moves.Step;
            StepRules.Step = new StepDistance(_MinimumSpeedFeet, _DistanceFeet);
            List<GrantedMove> ListMove = new List<GrantedMove>();
            ListMove.Add(new GrantedMove(Stepper, Params.BattleContext.Opponent, TargetedAttackContext.UsedReaction.Name, StepRules));
            TargetedAttackContext.ReactionSequence = new EncounterGrantedMoves(Stepper.Combat.CombatEncounter, ListMove);
            return "Step offered";
        }

        protected override BaseEffect DoCopy()
        {
            MissedAttackStepEffect NewEffect = new MissedAttackStepEffect(Params);

            NewEffect._MinimumSpeedFeet = _MinimumSpeedFeet;
            NewEffect._DistanceFeet = _DistanceFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            MissedAttackStepEffect CopyEffect = (MissedAttackStepEffect)Copy;

            _MinimumSpeedFeet = CopyEffect._MinimumSpeedFeet;
            _DistanceFeet = CopyEffect._DistanceFeet;
        }

        #region Properties

        [Category("Step")]
        [Description("Minimum land Speed in feet needed to Step.")]
        [DefaultValue(10)]
        public int MinimumSpeedFeet
        {
            get
            {
                return _MinimumSpeedFeet;
            }
            set
            {
                _MinimumSpeedFeet = value;
            }
        }

        [Category("Step")]
        [Description("Maximum Step distance in feet.")]
        [DefaultValue(5)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }
            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
