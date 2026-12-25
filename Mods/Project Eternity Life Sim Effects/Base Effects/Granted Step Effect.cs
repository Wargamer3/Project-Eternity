using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can Step at once, for free.
    public sealed class GrantedStepEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Granted Step";

        private int _MinimumSpeedFeet = 0;
        private int _DistanceFeet = 5;

        public GrantedStepEffect()
            : base(Name, false)
        {
        }

        public GrantedStepEffect(LifeSimCharacterParams Params)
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

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Stepper = Params.BattleContext.Self;
            GrantedMoveRules StepRules = new GrantedMoveRules();
            StepRules.AllowedMoves = GrantedMoveRules.Moves.Step;
            StepRules.Step = new StepDistance(_MinimumSpeedFeet, _DistanceFeet);
            List<GrantedMove> ListMove = new List<GrantedMove>();
            ListMove.Add(new GrantedMove(Stepper, null, "Step", StepRules));
            Params.BattleContext.Fight.StartSequence(new EncounterGrantedMoves(Stepper.Combat.CombatEncounter, ListMove), Stepper);
            return "Step offered";
        }

        protected override BaseEffect DoCopy()
        {
            GrantedStepEffect NewEffect = new GrantedStepEffect(Params);
            NewEffect._MinimumSpeedFeet = _MinimumSpeedFeet;
            NewEffect._DistanceFeet = _DistanceFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            GrantedStepEffect CopyEffect = (GrantedStepEffect)Copy;
            _MinimumSpeedFeet = CopyEffect._MinimumSpeedFeet;
            _DistanceFeet = CopyEffect._DistanceFeet;
        }

        #region Properties

        [Category("Step")]
        [Description("The lowest Speed a creature Steps with.")]
        [DefaultValue(0)]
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
        [Description("How far it Steps.")]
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
