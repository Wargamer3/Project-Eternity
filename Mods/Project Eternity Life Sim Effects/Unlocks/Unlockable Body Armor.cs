using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body of the character is its armor, as plates of coral: it wears it always, and no other.
    public sealed class UnlockableBodyArmor : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Body Armor";

        private string _ArmorPath = "";
        private Armor OfferedArmor;

        public UnlockableBodyArmor()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            if (OfferedArmor == null)
            {
                OfferedArmor = new Armor(_ArmorPath, null, null, null, null, null);
            }

            Params.Owner.Combat.BodyArmor = OfferedArmor;
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ArmorPath);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableBodyArmor NewUnlockable = new UnlockableBodyArmor();
            NewUnlockable._ArmorPath = _ArmorPath;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableBodyArmor NewUnlockable = new UnlockableBodyArmor();
            NewUnlockable._ArmorPath = BR.ReadString();
            return NewUnlockable;
        }

        #region Properties

        [Category("Armor")]
        [Description("Path of the armor relative to Life Sim/Armors, without the file extension.")]
        [DefaultValue("")]
        public string ArmorPath
        {
            get
            {
                return _ArmorPath;
            }

            set
            {
                _ArmorPath = value;
            }
        }

        #endregion
    }
}
