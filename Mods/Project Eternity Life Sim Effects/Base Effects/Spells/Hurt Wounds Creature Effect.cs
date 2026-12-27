using System.IO;
using System.ComponentModel;
using System;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The wounded condition of the creature goes up, as that of one a pact kept from falling. Runs at a moment about a hurt.
    public sealed class HurtWoundsCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Hurt Wounds Creature";

        private int _Increase = 1;

        public HurtWoundsCreatureEffect()
            : base(Name, false)
        {
        }

        public HurtWoundsCreatureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Increase = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Increase);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat HurtCombat = Params.SpellCastContext.Trigger.Hurt.Target.Combat;
            HurtCombat.Wounded = Math.Min(3, HurtCombat.Wounded + _Increase);
            return "Wounded " + HurtCombat.Wounded;
        }

        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            HurtWoundsCreatureEffect NewEffect = new HurtWoundsCreatureEffect(Params);
            NewEffect._Increase = _Increase;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            HurtWoundsCreatureEffect CopyEffect = (HurtWoundsCreatureEffect)Copy;
            _Increase = CopyEffect._Increase;
        }

        #region Properties

        [Category("Wounded")]
        [Description("By how much, up to wounded 3.")]
        [DefaultValue(1)]
        public int Increase
        {
            get
            {
                return _Increase;
            }
            set
            {
                _Increase = value;
            }
        }

        #endregion
    }
}
