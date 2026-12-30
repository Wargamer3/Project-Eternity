using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects sleep as in a better bed while it lasts, which makes the bonus of a good night greater.
    public sealed class SpellDeepensSleepEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Deepens Sleep";

        private int _Comfort = 4;

        public SpellDeepensSleepEffect()
            : base(Name, false)
        {
        }

        public SpellDeepensSleepEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Comfort = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Comfort);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.SleepComfort = Math.Max(LastingSpell.SleepComfort, _Comfort);
            return "Deepens sleep";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDeepensSleepEffect NewEffect = new SpellDeepensSleepEffect(Params);
            NewEffect._Comfort = _Comfort;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDeepensSleepEffect CopyEffect = (SpellDeepensSleepEffect)Copy;
            _Comfort = CopyEffect._Comfort;
        }

        #region Properties

        [Category("Needs")]
        [Description("What it adds to the comfort of the bed. A tent has 4, a king's bed 8.")]
        [DefaultValue(4)]
        public int Comfort
        {
            get
            {
                return _Comfort;
            }

            set
            {
                _Comfort = value;
            }
        }

        #endregion
    }
}
