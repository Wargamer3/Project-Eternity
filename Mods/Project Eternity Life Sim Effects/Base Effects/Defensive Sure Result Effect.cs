using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The failed check of the character isn't rolled again: its result becomes a number plus its proficiency bonus alone, without any other bonus or penalty. Goes with Life Sim Own Roll Fails.
    public sealed class DefensiveSureResultEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Defensive Sure Result";

        private int _Number = 12;

        public DefensiveSureResultEffect()
            : base(Name, false)
        {
        }

        public DefensiveSureResultEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Number = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Number);
        }

        public override bool CanActivate()
        {
            return true;
        }

        // Life Sim Check Would Succeed keeps it for a check it changes.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.DefensiveRollContext.SureNatural = _Number;
            return "Sure result";
        }

        protected override BaseEffect DoCopy()
        {
            DefensiveSureResultEffect NewEffect = new DefensiveSureResultEffect(Params);
            NewEffect._Number = _Number;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DefensiveSureResultEffect CopyEffect = (DefensiveSureResultEffect)Copy;
            _Number = CopyEffect._Number;
        }

        #region Properties

        [Category("Reroll")]
        [Description("The number that stands for the roll.")]
        [DefaultValue(12)]
        public int Number
        {
            get
            {
                return _Number;
            }

            set
            {
                _Number = value;
            }
        }

        #endregion
    }
}
