using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when a companion of the character's own, of the class given, is in the fight and conscious, as the familiar a witch's hex gives wings.
    public sealed class CharacterCompanionInFightRequirement : LifeSimRequirement
    {
        private string _CompanionClassPath = "";

        public CharacterCompanionInFightRequirement()
            : this(null)
        {
        }

        public CharacterCompanionInFightRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Companion In Fight", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CompanionClassPath = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_CompanionClassPath);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            foreach (PlayerCharacter Body in Params.BattleContext.Fight.Bodies)
            {
                if (Body.Combat.Owner == Self && Body.CurrentHP > 0 && (_CompanionClassPath.Length == 0 || Body.Class.RelativePath == _CompanionClassPath))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterCompanionInFightRequirement NewRequirement = new CharacterCompanionInFightRequirement(Params);

            NewRequirement._CompanionClassPath = _CompanionClassPath;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterCompanionInFightRequirement CopyRequirement = (CharacterCompanionInFightRequirement)Copy;

            _CompanionClassPath = CopyRequirement._CompanionClassPath;
        }

        #region Properties

        [Category("Companion")]
        [Description("The class of the companion, such as the familiar class. Empty for any companion.")]
        [DefaultValue("")]
        public string CompanionClassPath
        {
            get
            {
                return _CompanionClassPath;
            }
            set
            {
                _CompanionClassPath = value;
            }
        }

        #endregion
    }
}
