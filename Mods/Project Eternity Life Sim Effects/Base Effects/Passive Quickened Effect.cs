using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character is quickened: its extra action is limited to a Stride or to the listed capabilities.
    public sealed class PassiveQuickenedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Quickened";

        private bool _AllowsStride;
        private string _CapabilityPaths = "";

        public PassiveQuickenedEffect()
            : base(Name, false)
        {
        }

        public PassiveQuickenedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AllowsStride = BR.ReadBoolean();
            _CapabilityPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AllowsStride);
            BW.Write(_CapabilityPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.GrantQuickenedActions(_AllowsStride, _CapabilityPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));

            return "Quickened";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveQuickenedEffect NewEffect = new PassiveQuickenedEffect(Params);

            NewEffect._AllowsStride = _AllowsStride;
            NewEffect._CapabilityPaths = _CapabilityPaths;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveQuickenedEffect CopyEffect = (PassiveQuickenedEffect)Copy;

            _AllowsStride = CopyEffect._AllowsStride;
            _CapabilityPaths = CopyEffect._CapabilityPaths;
        }

        #region Properties

        [Category("Quickened")]
        [Description("Allows spending the extra encounter action on Stride.")]
        [DefaultValue(false)]
        public bool AllowsStride
        {
            get
            {
                return _AllowsStride;
            }
            set
            {
                _AllowsStride = value;
            }
        }

        [Category("Quickened")]
        [Description("Capability paths that can use the extra action, separated by |. Each path is relative to Life Sim/Capabilities and has no extension.")]
        [DefaultValue("")]
        public string CapabilityPaths
        {
            get
            {
                return _CapabilityPaths;
            }
            set
            {
                _CapabilityPaths = value;
            }
        }

        #endregion
    }
}
