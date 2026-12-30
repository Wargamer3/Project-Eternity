using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Favors that are hard to ask are less so for the character.
    public sealed class PassiveRequestEasingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Request Easing";

        private int _Reduction = 2;

        public PassiveRequestEasingEffect()
            : base(Name, false)
        {
        }

        public PassiveRequestEasingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Reduction = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Reduction);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.SocialTraining.RequestEasing = Math.Max(Params.BattleContext.Self.SocialTraining.RequestEasing, _Reduction);
            return "Easier requests";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveRequestEasingEffect NewEffect = new PassiveRequestEasingEffect(Params);
            NewEffect._Reduction = _Reduction;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveRequestEasingEffect CopyEffect = (PassiveRequestEasingEffect)Copy;
            _Reduction = CopyEffect._Reduction;
        }

        #region Properties

        [Category("Request")]
        [Description("What is taken from the difficulty of a favor, down to none.")]
        [DefaultValue(2)]
        public int Reduction
        {
            get
            {
                return _Reduction;
            }

            set
            {
                _Reduction = value;
            }
        }

        #endregion
    }
}
