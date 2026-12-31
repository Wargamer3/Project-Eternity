using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An attachment is given. Goes with the Monster Defeated requirement.
    /// </summary>
    public sealed class GiveAttachmentEffect : WeaponPowerEffect
    {
        public const string Name = "Dark Cloud Give Attachment";
        private const string DefaultAttachmentName = "Synth Sphere";
        private const string DefaultMessage = "The Star Breaker sent you a shooting star!";

        private string _AttachmentName;
        private string _Message;

        public GiveAttachmentEffect()
            : this(null)
        {
        }

        public GiveAttachmentEffect(WeaponPowerParams Params)
            : base(Name, Params)
        {
            _AttachmentName = DefaultAttachmentName;
            _Message = DefaultMessage;
        }

        protected override void Load(BinaryReader BR)
        {
            _AttachmentName = BR.ReadString();
            _Message = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AttachmentName);
            BW.Write(_Message);
        }

        protected override string DoExecuteEffect()
        {
            Params.GlobalContext.ListGivenAttachmentName.Add(_AttachmentName);
            Params.GlobalContext.Message = _Message;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            GiveAttachmentEffect NewEffect = new GiveAttachmentEffect(Params);
            NewEffect._AttachmentName = _AttachmentName;
            NewEffect._Message = _Message;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            GiveAttachmentEffect CopiedEffect = (GiveAttachmentEffect)Copy;
            _AttachmentName = CopiedEffect._AttachmentName;
            _Message = CopiedEffect._Message;
        }

        #region Properties

        [Category("Gift"),
        Description("The name of the attachment."),
        DefaultValue(DefaultAttachmentName)]
        public string AttachmentName
        {
            get
            {
                return _AttachmentName;
            }
            set
            {
                _AttachmentName = value;
            }
        }

        [Category("Gift"),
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
