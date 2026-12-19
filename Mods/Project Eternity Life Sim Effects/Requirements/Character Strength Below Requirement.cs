using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the Strength modifier of the character is below the value.
    public sealed class CharacterStrengthBelowRequirement : LifeSimRequirement
    {
        private int _Strength = 1;

        public CharacterStrengthBelowRequirement()
            : this(null)
        {
        }

        public CharacterStrengthBelowRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Strength Below", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Strength = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Strength);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.STR < _Strength;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterStrengthBelowRequirement NewRequirement = new CharacterStrengthBelowRequirement(Params);

            NewRequirement._Strength = _Strength;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterStrengthBelowRequirement CopyRequirement = (CharacterStrengthBelowRequirement)Copy;

            _Strength = CopyRequirement._Strength;
        }

        #region Properties

        [Category("Character")]
        [Description("Strength modifier the character must be below.")]
        [DefaultValue(1)]
        public int Strength
        {
            get
            {
                return _Strength;
            }
            set
            {
                _Strength = value;
            }
        }

        #endregion
    }
}
