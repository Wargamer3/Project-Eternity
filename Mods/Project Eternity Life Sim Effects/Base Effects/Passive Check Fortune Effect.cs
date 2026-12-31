using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character rolls twice the checks that have a trait (Passive Check Trait) and keeps the better roll, a fortune effect. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveCheckFortuneEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Check Fortune";

        private string _TraitPath = "";

        public PassiveCheckFortuneEffect()
            : base(Name, false)
        {
        }

        public PassiveCheckFortuneEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListCheckFortuneTraitPath.Add(_TraitPath);
            return "Rolls twice";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveCheckFortuneEffect NewEffect = new PassiveCheckFortuneEffect(Params);
            NewEffect._TraitPath = _TraitPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveCheckFortuneEffect CopyEffect = (PassiveCheckFortuneEffect)Copy;
            _TraitPath = CopyEffect._TraitPath;
        }

        #region Properties

        [Category("Check")]
        [Description("The path of the trait under Life Sim/Traits.")]
        [DefaultValue("")]
        public string TraitPath
        {
            get
            {
                return _TraitPath;
            }

            set
            {
                _TraitPath = value;
            }
        }

        #endregion
    }
}
