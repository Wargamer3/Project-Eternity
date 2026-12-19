using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Refocusing gives the character more Focus Points back when only amps spent points since its last Refocus, as 2 for a psychic.
    public sealed class PassiveAmpRefocusRecoveryEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Amp Refocus Recovery";

        private int _Points = 2;

        public PassiveAmpRefocusRecoveryEffect()
            : base(Name, false)
        {
        }

        public PassiveAmpRefocusRecoveryEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Points = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Points);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            FocusPool Focus = Params.BattleContext.Self.Combat.Focus;
            Focus.AmpRefocusPoints = Math.Max(Focus.AmpRefocusPoints, _Points);
            return Name;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveAmpRefocusRecoveryEffect NewEffect = new PassiveAmpRefocusRecoveryEffect(Params);
            NewEffect._Points = _Points;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveAmpRefocusRecoveryEffect CopyEffect = (PassiveAmpRefocusRecoveryEffect)Copy;
            _Points = CopyEffect._Points;
        }

        #region Properties

        [Category("Focus")]
        [Description("Focus Points a Refocus gives back when only amps of psi cantrips spent points since the last Refocus, instead of 1.")]
        [DefaultValue(2)]
        public int Points
        {
            get
            {
                return _Points;
            }
            set
            {
                _Points = value;
            }
        }

        #endregion
    }
}
