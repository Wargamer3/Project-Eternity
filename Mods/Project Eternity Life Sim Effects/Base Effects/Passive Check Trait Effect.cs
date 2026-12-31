using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The checks of some actions of the character have one more trait, as threats made with bravado. The requirement Check Has Trait and the bonuses to rolls of that trait
    // read it. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveCheckTraitEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Check Trait";

        private string _ActionNames = "";
        private string _TraitPath = "";

        public PassiveCheckTraitEffect()
            : base(Name, false)
        {
        }

        public PassiveCheckTraitEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionNames = BR.ReadString();
            _TraitPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionNames);
            BW.Write(_TraitPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.CheckTraits.Add(_ActionNames, _TraitPath);
            return "Added check trait";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveCheckTraitEffect NewEffect = new PassiveCheckTraitEffect(Params);
            NewEffect._ActionNames = _ActionNames;
            NewEffect._TraitPath = _TraitPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveCheckTraitEffect CopyEffect = (PassiveCheckTraitEffect)Copy;
            _ActionNames = CopyEffect._ActionNames;
            _TraitPath = CopyEffect._TraitPath;
        }

        #region Properties

        [Category("Check")]
        [Description("The names of the actions, separated by |, as Demoralize or Feint|Create a Diversion.")]
        [DefaultValue("")]
        public string ActionNames
        {
            get
            {
                return _ActionNames;
            }

            set
            {
                _ActionNames = value;
            }
        }

        [Category("Check")]
        [Description("The path of the added trait under Life Sim/Traits.")]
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
