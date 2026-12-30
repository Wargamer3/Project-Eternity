using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character suffers from an affliction of some types, or from none.
    public sealed class CharacterAfflictionRequirement : LifeSimRequirement
    {
        private string _AfflictionTypes = "Disease|Poison";
        private bool _Excluded = false;

        public CharacterAfflictionRequirement()
            : this(null)
        {
        }

        public CharacterAfflictionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Affliction", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AfflictionTypes = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_AfflictionTypes);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            return (Params.BattleContext.Self.Afflictions.GetAfflictions(_AfflictionTypes).Count > 0) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterAfflictionRequirement NewRequirement = new CharacterAfflictionRequirement(Params);
            NewRequirement._AfflictionTypes = _AfflictionTypes;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterAfflictionRequirement CopyRequirement = (CharacterAfflictionRequirement)Copy;
            _AfflictionTypes = CopyRequirement._AfflictionTypes;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Character")]
        [Description("The types of affliction, separated by |: Curse, Disease or Poison.")]
        [DefaultValue("Disease|Poison")]
        public string AfflictionTypes
        {
            get
            {
                return _AfflictionTypes;
            }

            set
            {
                _AfflictionTypes = value;
            }
        }

        [Category("Character")]
        [Description("True for a character without such an affliction instead.")]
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
