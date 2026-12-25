using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures with one of the traits understand the character as if they shared a language, as animals the friend of a forest talks to. Runs at the Refresh Passive
    // Bonuses moment.
    public sealed class PassiveLanguageWithCreaturesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Language With Creatures";

        private string _TraitPaths = "";

        public PassiveLanguageWithCreaturesEffect()
            : base(Name, false)
        {
        }

        public PassiveLanguageWithCreaturesEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.ListUnderstandingTraitPath.AddRange(_TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            return "Speaks with creatures";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveLanguageWithCreaturesEffect NewEffect = new PassiveLanguageWithCreaturesEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveLanguageWithCreaturesEffect CopyEffect = (PassiveLanguageWithCreaturesEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Language")]
        [Description("Paths of the traits under Life Sim/Traits, separated by |, such as the Animal trait.")]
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
