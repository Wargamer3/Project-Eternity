using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Those who look on have a harder time to notice what the character steals.
    public sealed class PassiveSubtleTheftEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Subtle Theft";

        private int _Penalty = 2;

        public PassiveSubtleTheftEffect()
            : base(Name, false)
        {
        }

        public PassiveSubtleTheftEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Penalty = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Penalty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            if (_Penalty > Params.BattleContext.Self.TheftTraining.ObserverPenalty)
            {
                Params.BattleContext.Self.TheftTraining.ObserverPenalty = _Penalty;
            }
            
            return "Subtle thefts";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSubtleTheftEffect NewEffect = new PassiveSubtleTheftEffect(Params);
            NewEffect._Penalty = _Penalty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSubtleTheftEffect CopyEffect = (PassiveSubtleTheftEffect)Copy;
            _Penalty = CopyEffect._Penalty;
        }

        #region Properties

        [Category("Theft")]
        [Description("What they lose from their Perception DC when the theft succeeds.")]
        [DefaultValue(2)]
        public int Penalty
        {
            get
            {
                return _Penalty;
            }

            set
            {
                _Penalty = value;
            }
        }

        #endregion
    }
}
