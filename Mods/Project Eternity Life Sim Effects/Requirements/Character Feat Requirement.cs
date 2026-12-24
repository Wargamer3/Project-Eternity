using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has the feat, as one of the orders of a druid that shapes what its spell offers.
    public sealed class CharacterFeatRequirement : LifeSimRequirement
    {
        private string _FeatPath = "";
        private bool _Excluded = false;

        public CharacterFeatRequirement()
            : this(null)
        {
        }

        public CharacterFeatRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Feat", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _FeatPath = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_FeatPath);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.HasFeat(_FeatPath) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterFeatRequirement NewRequirement = new CharacterFeatRequirement(Params);
            NewRequirement._FeatPath = _FeatPath;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterFeatRequirement CopyRequirement = (CharacterFeatRequirement)Copy;
            _FeatPath = CopyRequirement._FeatPath;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Feat")]
        [Description("Path of the feat under Life Sim/Feats, without the extension.")]
        [DefaultValue("")]
        public string FeatPath
        {
            get
            {
                return _FeatPath;
            }
            set
            {
                _FeatPath = value;
            }
        }

        [Category("Feat")]
        [Description("Valid when the character does not have the feat instead.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }
            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
