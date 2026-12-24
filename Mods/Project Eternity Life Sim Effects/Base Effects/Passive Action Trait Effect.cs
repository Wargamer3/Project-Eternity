using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An action of the character has one more trait, as the rage trait that lets it be used in a rage. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveActionTraitEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Action Trait";

        private string _CapabilityPath = "";
        private string _TraitPath = "";

        public PassiveActionTraitEffect()
            : base(Name, false)
        {
        }

        public PassiveActionTraitEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CapabilityPath = BR.ReadString();
            _TraitPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CapabilityPath);
            BW.Write(_TraitPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.AddedActionTraits.Add(_CapabilityPath, _TraitPath);
            return "Added action trait";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveActionTraitEffect NewEffect = new PassiveActionTraitEffect(Params);
            NewEffect._CapabilityPath = _CapabilityPath;
            NewEffect._TraitPath = _TraitPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveActionTraitEffect CopyEffect = (PassiveActionTraitEffect)Copy;
            _CapabilityPath = CopyEffect._CapabilityPath;
            _TraitPath = CopyEffect._TraitPath;
        }

        #region Properties

        [Category("Action")]
        [Description("The path of the capability under Life Sim/Capabilities.")]
        [DefaultValue("")]
        public string CapabilityPath
        {
            get
            {
                return _CapabilityPath;
            }
            set
            {
                _CapabilityPath = value;
            }
        }

        [Category("Action")]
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
