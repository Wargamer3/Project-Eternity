using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell's Sustain acts on a creature its user chooses then, with the skills of the Spell Sustain moment, as an attack made again on each later turn,
    // and the spell ends after that many Sustains. 0 for no such limit.
    public sealed class SpellSustainTargetEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Sustain Target";

        private int _MaxSustains = 0;

        public SpellSustainTargetEffect()
            : base(Name, false)
        {
        }

        public SpellSustainTargetEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaxSustains = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MaxSustains);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.SustainChoosesTarget = true;
            LastingSpell.MaxSustains = _MaxSustains;
            return "Sustain at a chosen target";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSustainTargetEffect NewEffect = new SpellSustainTargetEffect(Params);
            NewEffect._MaxSustains = _MaxSustains;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSustainTargetEffect CopyEffect = (SpellSustainTargetEffect)Copy;
            _MaxSustains = CopyEffect._MaxSustains;
        }

        #region Properties

        [Category("Sustain")]
        [Description("How many times the spell can be Sustained before it ends, as 2 for three attacks with the one made when it is cast. 0 for no such limit.")]
        [DefaultValue(0)]
        public int MaxSustains
        {
            get
            {
                return _MaxSustains;
            }
            set
            {
                _MaxSustains = value;
            }
        }

        #endregion
    }
}
