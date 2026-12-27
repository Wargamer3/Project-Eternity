using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Casting the spell doesn't have some of its traits, as one cast without a gesture, which gives a foe no opening. Runs at the Spell Cast moment.
    public sealed class SpellCastLosesTraitsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Cast Loses Traits";

        private string _TraitPaths = "";

        public SpellCastLosesTraitsEffect()
            : base(Name, false)
        {
        }

        public SpellCastLosesTraitsEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListLostTraitPath.AddRange(_TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            return "Without " + _TraitPaths;
        }

        protected override BaseEffect DoCopy()
        {
            SpellCastLosesTraitsEffect NewEffect = new SpellCastLosesTraitsEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCastLosesTraitsEffect CopyEffect = (SpellCastLosesTraitsEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Spell")]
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
