using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The attachment found comes twice, a gem only now and then. Goes with the Attachment Found requirement.
    /// </summary>
    public sealed class CopyAttachmentEffect : WeaponPowerEffect
    {
        public const string Name = "Dark Cloud Copy Attachment";
        private const int DefaultGemChance = 50;
        private const string DefaultMessage = "The 7th Heaven has blessed you with a gift!";

        private int _GemChance;
        private string _Message;

        public CopyAttachmentEffect()
            : this(null)
        {
        }

        public CopyAttachmentEffect(WeaponPowerParams Params)
            : base(Name, Params)
        {
            _GemChance = DefaultGemChance;
            _Message = DefaultMessage;
        }

        protected override void Load(BinaryReader BR)
        {
            _GemChance = BR.ReadInt32();
            _Message = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_GemChance);
            BW.Write(_Message);
        }

        protected override string DoExecuteEffect()
        {
            WeaponPowerContext Context = Params.GlobalContext;
            if (Context.FoundAttachment.Category == Attachment.AttachmentCategories.Gem && Context.PowerRandom.Next(100) >= _GemChance)
            {
                return null;
            }

            ++Context.CopyCount;
            Context.Message = _Message;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            CopyAttachmentEffect NewEffect = new CopyAttachmentEffect(Params);
            NewEffect._GemChance = _GemChance;
            NewEffect._Message = _Message;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            CopyAttachmentEffect CopiedEffect = (CopyAttachmentEffect)Copy;
            _GemChance = CopiedEffect._GemChance;
            _Message = CopiedEffect._Message;
        }

        #region Properties

        [Category("Gift"),
        Description("The chance for a gem, out of 100."),
        DefaultValue(DefaultGemChance)]
        public int GemChance
        {
            get
            {
                return _GemChance;
            }
            set
            {
                _GemChance = value;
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
