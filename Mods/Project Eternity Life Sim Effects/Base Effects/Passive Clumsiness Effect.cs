using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character is always clumsy, as one whose body is too big for it. The worst clumsiness counts.
    public sealed class PassiveClumsinessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Clumsiness";

        private int _Value = 1;

        public PassiveClumsinessEffect()
            : base(Name, false)
        {
        }

        public PassiveClumsinessEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Value = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Value);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.PassiveClumsiness = Math.Max(Combat.PassiveClumsiness, _Value);
            return "Clumsy " + _Value;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveClumsinessEffect NewEffect = new PassiveClumsinessEffect(Params);
            NewEffect._Value = _Value;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveClumsinessEffect CopyEffect = (PassiveClumsinessEffect)Copy;
            _Value = CopyEffect._Value;
        }

        #region Properties

        [Category("Condition")]
        [Description("The value of the clumsiness.")]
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

        #endregion
    }
}
