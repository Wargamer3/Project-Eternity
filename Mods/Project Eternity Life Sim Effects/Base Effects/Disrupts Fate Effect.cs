using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The fortune or the misfortune that is about to change a roll doesn't: the first roll stands. Runs at the Fate Twisted moment.
    public sealed class DisruptsFateEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Disrupts Fate";

        private int _CircumstanceBonus = 0;

        public DisruptsFateEffect()
            : base(Name, false)
        {
        }

        public DisruptsFateEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CircumstanceBonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CircumstanceBonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            FateTwist Twist = Params.SpellCastContext.Trigger.Twist;
            Twist.IsDisrupted = true;
            Twist.CircumstanceBonus = Math.Max(Twist.CircumstanceBonus, _CircumstanceBonus);
            return "Disrupts fate";
        }

        protected override BaseEffect DoCopy()
        {
            DisruptsFateEffect NewEffect = new DisruptsFateEffect(Params);
            NewEffect._CircumstanceBonus = _CircumstanceBonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DisruptsFateEffect CopyEffect = (DisruptsFateEffect)Copy;
            _CircumstanceBonus = CopyEffect._CircumstanceBonus;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The circumstance bonus the roll also gains. 0 for none.")]
        [DefaultValue(0)]
        public int CircumstanceBonus
        {
            get
            {
                return _CircumstanceBonus;
            }

            set
            {
                _CircumstanceBonus = value;
            }
        }

        #endregion
    }
}
