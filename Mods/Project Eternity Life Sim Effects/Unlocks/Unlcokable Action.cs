using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class UnlcokableAction : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Character Capability";

        private string _ActionPath = "";

        public UnlcokableAction()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            Params.Owner.GrantCapability(_ActionPath);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ActionPath);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlcokableAction();
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlcokableAction { _ActionPath = BR.ReadString() };
        }

        #region Properties

        [Category("Capability")]
        [Description("Path relative to Life Sim/Capabilities, without the file extension.")]
        [DefaultValue("")]
        public string ActionPath
        {
            get
            {
                return _ActionPath;
            }

            set
            {
                _ActionPath = value;
            }
        }

        #endregion
    }
}
