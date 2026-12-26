using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The feat slots of a trait group also offer the feats of another trait, as those of the ancestry that raised the character. The character doesn't gain the trait.
    public sealed class UnlockableFeatSlotTrait : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Feat Slot Trait";

        private string _TraitGroup = "Ancestry";
        private string _TraitPath = "";

        public UnlockableFeatSlotTrait()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            if (string.IsNullOrEmpty(_TraitPath))
            {
                Params.Owner.OpenFeatSlots(_TraitGroup, Params.UnlockingFeatSubject);
            }
            else
            {
                Params.Owner.OpenFeatSlots(_TraitGroup, _TraitPath);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_TraitGroup);
            BW.Write(_TraitPath);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableFeatSlotTrait NewUnlockable = new UnlockableFeatSlotTrait();
            NewUnlockable._TraitGroup = _TraitGroup;
            NewUnlockable._TraitPath = _TraitPath;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableFeatSlotTrait NewUnlockable = new UnlockableFeatSlotTrait();
            NewUnlockable._TraitGroup = BR.ReadString();
            NewUnlockable._TraitPath = BR.ReadString();
            return NewUnlockable;
        }

        #region Properties

        [Category("Feat Slot Trait")]
        [Description("The trait group of the slots, such as Ancestry.")]
        [DefaultValue("Ancestry")]
        public string TraitGroup
        {
            get
            {
                return _TraitGroup;
            }

            set
            {
                _TraitGroup = value;
            }
        }

        [Category("Feat Slot Trait")]
        [Description("Path of the trait under Life Sim/Traits, without the extension. Empty for the subject of the feat that has this unlockable.")]
        [DefaultValue("")]
        public string TraitPath
        {
            get
            {
                return _TraitPath;
            }

            set
            {
                _TraitPath = value;
            }
        }

        #endregion
    }
}
