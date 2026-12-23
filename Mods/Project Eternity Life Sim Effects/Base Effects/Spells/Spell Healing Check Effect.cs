using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, the healing of the creatures it affects depends on their save, or on a counteract check of the spell against the healing.
    public sealed class SpellHealingCheckEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Healing Check";

        private string _TraitPaths = "";
        private string _SavingThrow = "";

        public SpellHealingCheckEffect()
            : base(Name, false)
        {
        }

        public SpellHealingCheckEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
            _SavingThrow = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
            BW.Write(_SavingThrow);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.ListHealingCheck.Add(new ActiveSpellHealingCheck(_TraitPaths, _SavingThrow));
            return "Healing checked with " + _SavingThrow;
        }

        protected override BaseEffect DoCopy()
        {
            SpellHealingCheckEffect NewEffect = new SpellHealingCheckEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            NewEffect._SavingThrow = _SavingThrow;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHealingCheckEffect CopyEffect = (SpellHealingCheckEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
            _SavingThrow = CopyEffect._SavingThrow;
        }

        #region Properties

        [Category("Healing")]
        [Description("The paths of the traits, separated by |, of the healing it counts for, as vitality. Empty for any.")]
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

        [Category("Check")]
        [Description("Fortitude, Reflex or Will: half the Hit Points on a failure, none on a critical failure. Empty for a counteract check, which prevents the healing.")]
        [DefaultValue("")]
        public string SavingThrow
        {
            get
            {
                return _SavingThrow;
            }
            set
            {
                _SavingThrow = value;
            }
        }

        #endregion
    }
}
