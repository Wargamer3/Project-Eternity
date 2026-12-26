using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The wounded value of the character falls.
    public sealed class LowersWoundedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Lowers Wounded";

        private int _Amount = 1;

        public LowersWoundedEffect()
            : base(Name, false)
        {
        }

        public LowersWoundedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Amount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Amount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.Wounded = Math.Max(0, Combat.Wounded - _Amount);
            return "Wounded " + Combat.Wounded;
        }

        protected override BaseEffect DoCopy()
        {
            LowersWoundedEffect NewEffect = new LowersWoundedEffect(Params);
            NewEffect._Amount = _Amount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            LowersWoundedEffect CopyEffect = (LowersWoundedEffect)Copy;
            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Wounded")]
        [Description("How much the wounded value falls.")]
        [DefaultValue(1)]
        public int Amount
        {
            get
            {
                return _Amount;
            }

            set
            {
                _Amount = value;
            }
        }

        #endregion
    }
}
