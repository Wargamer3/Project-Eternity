using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character is in the stance.
    public sealed class CharacterInStanceRequirement : LifeSimRequirement
    {
        private string _StancePath = "";

        public CharacterInStanceRequirement()
            : this(null)
        {
        }

        public CharacterInStanceRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character In Stance", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _StancePath = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_StancePath);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.Combat.IsInStance(_StancePath);
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterInStanceRequirement NewRequirement = new CharacterInStanceRequirement(Params);

            NewRequirement._StancePath = _StancePath;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterInStanceRequirement CopyRequirement = (CharacterInStanceRequirement)Copy;

            _StancePath = CopyRequirement._StancePath;
        }

        #region Properties

        [Category("Character")]
        [Description("Capability path of the stance the character must be in.")]
        [DefaultValue("")]
        public string StancePath
        {
            get
            {
                return _StancePath;
            }
            set
            {
                _StancePath = value;
            }
        }

        #endregion
    }
}
