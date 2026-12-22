using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell can be cast at a section of a spell's barrier, whose Hardness it lowers until the barrier is gone, as one that loosens the bonds of stone
    // (BarrierSpellCast). Added at the Spell Cast moment.
    public sealed class SpellWeakensBarrierSectionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Weakens Barrier Section";

        private int _HardnessReduction = 5;
        private int _HardnessReductionPerHeighten = 0;
        private string _Look = "Stone";

        public SpellWeakensBarrierSectionEffect()
            : base(Name, false)
        {
        }

        public SpellWeakensBarrierSectionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HardnessReduction = BR.ReadInt32();
            _HardnessReductionPerHeighten = BR.ReadInt32();
            _Look = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HardnessReduction);
            BW.Write(_HardnessReductionPerHeighten);
            BW.Write(_Look);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.CanTargetBarrierSection = true;
            SpellCastContext.SectionLook = _Look;
            SpellCastContext.SectionHardnessReduction = _HardnessReduction + _HardnessReductionPerHeighten * SpellCastContext.HeightenSteps;

            return "Weakens a barrier section";
        }

        protected override BaseEffect DoCopy()
        {
            SpellWeakensBarrierSectionEffect NewEffect = new SpellWeakensBarrierSectionEffect(Params);

            NewEffect._HardnessReduction = _HardnessReduction;
            NewEffect._HardnessReductionPerHeighten = _HardnessReductionPerHeighten;
            NewEffect._Look = _Look;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellWeakensBarrierSectionEffect CopyEffect = (SpellWeakensBarrierSectionEffect)Copy;

            _HardnessReduction = CopyEffect._HardnessReduction;
            _HardnessReductionPerHeighten = CopyEffect._HardnessReductionPerHeighten;
            _Look = CopyEffect._Look;
        }

        #region Properties

        [Category("Barrier")]
        [Description("How much Hardness the section loses.")]
        [DefaultValue(5)]
        public int HardnessReduction
        {
            get
            {
                return _HardnessReduction;
            }
            set
            {
                _HardnessReduction = value;
            }
        }

        [Category("Barrier")]
        [Description("Added to it for each heightening step of the spell.")]
        [DefaultValue(0)]
        public int HardnessReductionPerHeighten
        {
            get
            {
                return _HardnessReductionPerHeighten;
            }
            set
            {
                _HardnessReductionPerHeighten = value;
            }
        }

        [Category("Barrier")]
        [Description("The only look of the barriers it can weaken, as Stone. Empty for any barrier.")]
        [DefaultValue("Stone")]
        public string Look
        {
            get
            {
                return _Look;
            }
            set
            {
                _Look = value;
            }
        }

        #endregion
    }
}
