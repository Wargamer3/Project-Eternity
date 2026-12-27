using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature the spell summons must also have one of these traits, as one of wood that is an elemental. Goes before Life Sim Spell Summon, in the same activation.
    public sealed class SpellSummonOtherTraitEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Summon Other Trait";

        private string _TraitPaths = "";

        public SpellSummonOtherTraitEffect()
            : base(Name, false)
        {
        }

        public SpellSummonOtherTraitEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Summon.ListOtherTraitPath.AddRange(_TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            return "Also " + _TraitPaths;
        }

        protected override BaseEffect DoCopy()
        {
            SpellSummonOtherTraitEffect NewEffect = new SpellSummonOtherTraitEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSummonOtherTraitEffect CopyEffect = (SpellSummonOtherTraitEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Summon")]
        [Description("The traits, separated by |, under Life Sim/Traits.")]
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

        #endregion
    }
}
