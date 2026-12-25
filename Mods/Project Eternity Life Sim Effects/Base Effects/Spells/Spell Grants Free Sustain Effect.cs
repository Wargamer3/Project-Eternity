using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user can then Sustain one of its spells without spending an action this turn, as with a burst of laughter. Runs at the Spell Cast moment.
    public sealed class SpellGrantsFreeSustainEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Grants Free Sustain";

        private int _Count = 1;

        public SpellGrantsFreeSustainEffect()
            : base(Name, false)
        {
        }

        public SpellGrantsFreeSustainEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Count = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Count);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.GrantedFreeSustains = _Count;
            return "Free Sustain";
        }

        protected override BaseEffect DoCopy()
        {
            SpellGrantsFreeSustainEffect NewEffect = new SpellGrantsFreeSustainEffect(Params);
            NewEffect._Count = _Count;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellGrantsFreeSustainEffect CopyEffect = (SpellGrantsFreeSustainEffect)Copy;
            _Count = CopyEffect._Count;
        }

        #region Properties

        [Category("Sustain")]
        [Description("How many times it can.")]
        [DefaultValue(1)]
        public int Count
        {
            get
            {
                return _Count;
            }

            set
            {
                _Count = value;
            }
        }

        #endregion
    }
}
