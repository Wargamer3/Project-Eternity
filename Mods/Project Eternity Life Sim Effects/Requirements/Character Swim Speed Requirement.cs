using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid for a character that has a swim Speed.
    public sealed class CharacterSwimSpeedRequirement : LifeSimRequirement
    {
        public CharacterSwimSpeedRequirement()
            : this(null)
        {
        }

        public CharacterSwimSpeedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Swim Speed", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.Combat.SwimSpeedFeet > 0;
        }

        public override BaseSkillRequirement Copy()
        {
            return new CharacterSwimSpeedRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
