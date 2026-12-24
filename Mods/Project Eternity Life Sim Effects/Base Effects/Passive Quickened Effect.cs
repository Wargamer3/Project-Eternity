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
        private bool _AllowsStrike = false;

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
            _AllowsStrike = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AllowsStride);
            BW.Write(_CapabilityPaths);
            BW.Write(_AllowsStrike);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.GrantQuickenedActions(_AllowsStride, _AllowsStrike, _CapabilityPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));

            return "Quickened";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveQuickenedEffect NewEffect = new PassiveQuickenedEffect(Params);

            NewEffect._AllowsStride = _AllowsStride;
            NewEffect._CapabilityPaths = _CapabilityPaths;
            NewEffect._AllowsStrike = _AllowsStrike;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveQuickenedEffect CopyEffect = (PassiveQuickenedEffect)Copy;

            _AllowsStride = CopyEffect._AllowsStride;
            _CapabilityPaths = CopyEffect._CapabilityPaths;
            _AllowsStrike = CopyEffect._AllowsStrike;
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

        [Category("Quickened")]
        [Description("Allows spending the extra encounter action on a Strike with any weapon or unarmed attack.")]
        [DefaultValue(false)]
        public bool AllowsStrike
        {
            get
            {
                return _AllowsStrike;
            }
            set
            {
                _AllowsStrike = value;
            }
        }

        #endregion
    }
}
