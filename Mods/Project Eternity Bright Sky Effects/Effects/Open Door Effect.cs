using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The doors of one key open without it. Goes with the Door requirement.
    /// </summary>
    public sealed class OpenDoorEffect : WeaponPowerEffect
    {
        public const string Name = "Dark Cloud Open Door";
        private const string DefaultKeyName = "Bone Key";
        private const string DefaultMessage = "You can hear an ominous voice laughing: Rattle me bones!";

        private string _KeyName;
        private string _Message;

        public OpenDoorEffect()
            : this(null)
        {
        }

        public OpenDoorEffect(WeaponPowerParams Params)
            : base(Name, Params)
        {
            _KeyName = DefaultKeyName;
            _Message = DefaultMessage;
        }

        protected override void Load(BinaryReader BR)
        {
            _KeyName = BR.ReadString();
            _Message = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_KeyName);
            BW.Write(_Message);
        }

        protected override string DoExecuteEffect()
        {
            if (Params.GlobalContext.KeyName == _KeyName)
            {
                Params.GlobalContext.IsDoorOpened = true;
                Params.GlobalContext.Message = _Message;
            }

            return null;
        }

        protected override BaseEffect DoCopy()
        {
            OpenDoorEffect NewEffect = new OpenDoorEffect(Params);
            NewEffect._KeyName = _KeyName;
            NewEffect._Message = _Message;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            OpenDoorEffect CopiedEffect = (OpenDoorEffect)Copy;
            _KeyName = CopiedEffect._KeyName;
            _Message = CopiedEffect._Message;
        }

        #region Properties

        [Category("Door"),
        Description("The key's name in Content/Bright Sky/Items."),
        DefaultValue(DefaultKeyName)]
        public string KeyName
        {
            get
            {
                return _KeyName;
            }
            set
            {
                _KeyName = value;
            }
        }

        [Category("Door"),
        Description("What the player is told."),
        DefaultValue(DefaultMessage)]
        public string Message
        {
            get
            {
                return _Message;
            }
            set
            {
                _Message = value;
            }
        }

        #endregion
    }
}
