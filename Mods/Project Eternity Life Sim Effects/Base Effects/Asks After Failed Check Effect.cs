using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When the check against a creature the character is rolling again still fails, it learns from it: it can use a capability on the creature for free, as a question about
    // it. Runs at the Own Roll Fails moment.
    public sealed class AsksAfterFailedCheckEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Asks After Failed Check";

        private string _CapabilityPath = "";

        public AsksAfterFailedCheckEffect()
            : base(Name, false)
        {
        }

        public AsksAfterFailedCheckEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CapabilityPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CapabilityPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat OwnCombat = Params.BattleContext.Self.Combat;
            OwnCombat.AsksAfterFailedCheck = true;
            OwnCombat.AskingCapabilityPath = _CapabilityPath;
            return "Learns from a failure";
        }

        // The AI rolls again whenever it can.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            AsksAfterFailedCheckEffect NewEffect = new AsksAfterFailedCheckEffect(Params);
            NewEffect._CapabilityPath = _CapabilityPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            AsksAfterFailedCheckEffect CopyEffect = (AsksAfterFailedCheckEffect)Copy;
            _CapabilityPath = CopyEffect._CapabilityPath;
        }

        #region Properties

        [Category("Capability")]
        [Description("Path under Life Sim/Capabilities, without the extension.")]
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

        #endregion
    }
}
