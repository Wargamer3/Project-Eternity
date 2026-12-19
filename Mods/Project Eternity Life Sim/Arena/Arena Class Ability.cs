using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An active ability of an arena class: the capability it uses and how long the wearer waits before using it again. The
    // first ability of a class is on the first ability key, the second on the second.
    public sealed class ArenaClassAbility
    {
        private string _CapabilityPath;
        private float _CooldownSeconds;

        public ArenaClassAbility()
        {
            _CapabilityPath = string.Empty;
            _CooldownSeconds = 5f;
        }

        public ArenaClassAbility(BinaryReader BR)
        {
            _CapabilityPath = BR.ReadString();
            _CooldownSeconds = BR.ReadSingle();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_CapabilityPath);
            BW.Write(_CooldownSeconds);
        }

        public override string ToString()
        {
            return _CapabilityPath;
        }

        #region Properties

        [CategoryAttribute("Ability"),
        DescriptionAttribute("The capability the ability uses, relative to Content/Life Sim/Capabilities without its extension."),
        DefaultValueAttribute("")]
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

        [CategoryAttribute("Ability"),
        DescriptionAttribute("Seconds the wearer waits after using the ability before using it again."),
        DefaultValueAttribute(5f)]
        public float CooldownSeconds
        {
            get
            {
                return _CooldownSeconds;
            }
            set
            {
                _CooldownSeconds = value;
            }
        }

        #endregion
    }
}
