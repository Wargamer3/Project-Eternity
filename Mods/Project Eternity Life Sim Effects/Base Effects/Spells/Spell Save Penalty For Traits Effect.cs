using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Creatures with one of the traits take a circumstance penalty to their save against the spell, as animals, fungi and plants before a patron's growl.
    public sealed class SpellSavePenaltyForTraitsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Save Penalty For Traits";

        private string _TraitPaths = "";
        private int _Amount = 1;

        public SpellSavePenaltyForTraitsEffect()
            : base(Name, false)
        {
        }

        public SpellSavePenaltyForTraitsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
            _Amount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
            BW.Write(_Amount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.SavePenaltyTraitPaths = _TraitPaths;
            Params.SpellCastContext.Outcome.SavePenalty = _Amount;
            return "Save penalty " + _Amount + " for " + _TraitPaths;
        }

        protected override BaseEffect DoCopy()
        {
            SpellSavePenaltyForTraitsEffect NewEffect = new SpellSavePenaltyForTraitsEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            NewEffect._Amount = _Amount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSavePenaltyForTraitsEffect CopyEffect = (SpellSavePenaltyForTraitsEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Save")]
        [Description("The paths of the creature traits, separated by |, whose creatures take the penalty.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }
            set
            {
                _TraitPaths = value;
            }
        }

        [Category("Save")]
        [Description("The circumstance penalty to their save.")]
        [DefaultValue(1)]
        public int Amount
        {
            get
            {
                return _Amount;
            }
            set
            {
                _Amount = value;
            }
        }

        #endregion
    }
}
