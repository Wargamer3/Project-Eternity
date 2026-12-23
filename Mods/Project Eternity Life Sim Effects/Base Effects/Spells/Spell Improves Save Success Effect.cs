using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, a success of the creatures it affects against an effect with one of the traits is a critical success.
    public sealed class SpellImprovesSaveSuccessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Improves Save Success";

        private string _TraitPaths = "";

        public SpellImprovesSaveSuccessEffect()
            : base(Name, false)
        {
        }

        public SpellImprovesSaveSuccessEffect(LifeSimCharacterParams Params)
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
            foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                Params.SpellCastContext.LastingSpell.ListImprovedSaveTraitPath.Add(TraitPath);
            }

            return "Successes improved against " + _TraitPaths;
        }

        protected override BaseEffect DoCopy()
        {
            SpellImprovesSaveSuccessEffect NewEffect = new SpellImprovesSaveSuccessEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellImprovesSaveSuccessEffect CopyEffect = (SpellImprovesSaveSuccessEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Save")]
        [Description("The paths of the traits of the effects, separated by |, as Poison and Disease.")]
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
