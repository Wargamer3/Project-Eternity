using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each creature the spell reaches Seeks at once, without an action, everything around it. Runs at the Spell Cast and Spell Sustain moments.
    public sealed class SpellSeeksEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Seeks";

        private int _Feet = 30;

        public SpellSeeksEffect()
            : base(Name, false)
        {
        }

        public SpellSeeksEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Feet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellSeekFollowUp(_Feet));
            return "Seeks within " + _Feet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSeeksEffect NewEffect = new SpellSeeksEffect(Params);
            NewEffect._Feet = _Feet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSeeksEffect CopyEffect = (SpellSeeksEffect)Copy;
            _Feet = CopyEffect._Feet;
        }

        #region Properties

        [Category("Effects")]
        [Description("How far it looks, in feet.")]
        [DefaultValue(30)]
        public int Feet
        {
            get
            {
                return _Feet;
            }

            set
            {
                _Feet = value;
            }
        }

        #endregion
    }
}
