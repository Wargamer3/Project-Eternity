using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The save against the spell is harder or easier. With a requirement on the opponent, as one wearing metal, it counts for that creature: at the Spell Cast moment for a
    // spell with one target, and at the Spell Creature Reached moment for one that reaches several.
    public sealed class SpellSaveChangeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Save Change";

        private int _CircumstancePenalty = 0;
        private int _StatusPenalty = 0;
        private int _DegreeChange = 0;

        public SpellSaveChangeEffect()
            : base(Name, false)
        {
        }

        public SpellSaveChangeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CircumstancePenalty = BR.ReadInt32();
            _StatusPenalty = BR.ReadInt32();
            _DegreeChange = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CircumstancePenalty);
            BW.Write(_StatusPenalty);
            BW.Write(_DegreeChange);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellOutcomeRules Outcome = Params.SpellCastContext.Outcome;
            Outcome.SaveCircumstancePenalty = Math.Max(Outcome.SaveCircumstancePenalty, _CircumstancePenalty);
            Outcome.SaveStatusPenalty = Math.Max(Outcome.SaveStatusPenalty, _StatusPenalty);
            Outcome.SaveDegreeChange += _DegreeChange;
            return "Save penalties " + _CircumstancePenalty + " and " + _StatusPenalty + ", degree " + _DegreeChange;
        }

        protected override BaseEffect DoCopy()
        {
            SpellSaveChangeEffect NewEffect = new SpellSaveChangeEffect(Params);
            NewEffect._CircumstancePenalty = _CircumstancePenalty;
            NewEffect._StatusPenalty = _StatusPenalty;
            NewEffect._DegreeChange = _DegreeChange;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSaveChangeEffect CopyEffect = (SpellSaveChangeEffect)Copy;
            _CircumstancePenalty = CopyEffect._CircumstancePenalty;
            _StatusPenalty = CopyEffect._StatusPenalty;
            _DegreeChange = CopyEffect._DegreeChange;
        }

        #region Properties

        [Category("Save")]
        [Description("The circumstance penalty to the save, as a positive number.")]
        [DefaultValue(0)]
        public int CircumstancePenalty
        {
            get
            {
                return _CircumstancePenalty;
            }
            set
            {
                _CircumstancePenalty = value;
            }
        }

        [Category("Save")]
        [Description("The status penalty to the save, as a positive number.")]
        [DefaultValue(0)]
        public int StatusPenalty
        {
            get
            {
                return _StatusPenalty;
            }
            set
            {
                _StatusPenalty = value;
            }
        }

        [Category("Save")]
        [Description("How many degrees the result of the save goes up, or down when negative. For every creature: it needs the Spell Cast moment.")]
        [DefaultValue(0)]
        public int DegreeChange
        {
            get
            {
                return _DegreeChange;
            }
            set
            {
                _DegreeChange = value;
            }
        }

        #endregion
    }
}
