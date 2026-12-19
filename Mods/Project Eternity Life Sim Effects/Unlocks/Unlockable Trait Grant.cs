using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a trait to the character, such as a class feature that a level requirement holds back until its level.
    public class UnlockableTraitGrant : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Trait Grant";

        private string _TraitPath = "";
        private Trait GrantedTrait;

        public UnlockableTraitGrant()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            if (GrantedTrait == null)
            {
                GrantedTrait = new Trait(_TraitPath);
            }

            Params.Owner.GrantLevelUpTrait(GrantedTrait);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_TraitPath);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableTraitGrant { _TraitPath = _TraitPath };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableTraitGrant { _TraitPath = BR.ReadString() };
        }

        #region Properties

        [Category("Trait Grant")]
        [Description("Trait path relative to Life Sim/Traits, without the file extension.")]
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
                GrantedTrait = null;
            }
        }

        #endregion
    }
}
