using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character uses a capability as a free action when it is the first action of its turn. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveFreeFirstActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Free First Action";

        private string _CapabilityPath = "";

        public PassiveFreeFirstActionEffect()
            : base(Name, false)
        {
        }

        public PassiveFreeFirstActionEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.MakeFreeAsFirstAction(_CapabilityPath);
            return "Free as the first action";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveFreeFirstActionEffect NewEffect = new PassiveFreeFirstActionEffect(Params);
            NewEffect._CapabilityPath = _CapabilityPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveFreeFirstActionEffect CopyEffect = (PassiveFreeFirstActionEffect)Copy;
            _CapabilityPath = CopyEffect._CapabilityPath;
        }

        #region Properties

        [Category("Action")]
        [Description("Path of the capability under Life Sim/Capabilities, without the extension.")]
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
