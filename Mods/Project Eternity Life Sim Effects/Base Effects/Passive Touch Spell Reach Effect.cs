using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character touches from farther away with its spells with a range of touch, as with a long tongue.
    public sealed class PassiveTouchSpellReachEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Touch Spell Reach";

        private int _BonusFeet = 5;

        public PassiveTouchSpellReachEffect()
            : base(Name, false)
        {
        }

        public PassiveTouchSpellReachEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BonusFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_BonusFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.TouchSpellReachFeet = Math.Max(Combat.TouchSpellReachFeet, _BonusFeet);
            return "Touches at +" + _BonusFeet;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveTouchSpellReachEffect NewEffect = new PassiveTouchSpellReachEffect(Params);
            NewEffect._BonusFeet = _BonusFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveTouchSpellReachEffect CopyEffect = (PassiveTouchSpellReachEffect)Copy;
            _BonusFeet = CopyEffect._BonusFeet;
        }

        #region Properties

        [Category("Reach")]
        [Description("How much farther than its reach, in feet.")]
        [DefaultValue(5)]
        public int BonusFeet
        {
            get
            {
                return _BonusFeet;
            }

            set
            {
                _BonusFeet = value;
            }
        }

        #endregion
    }
}
