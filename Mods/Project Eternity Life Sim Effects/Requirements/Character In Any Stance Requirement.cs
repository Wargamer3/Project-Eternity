using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character is in a stance, whichever it is.
    public sealed class CharacterInAnyStanceRequirement : LifeSimRequirement
    {
        public CharacterInAnyStanceRequirement()
            : this(null)
        {
        }

        public CharacterInAnyStanceRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character In Any Stance", Params)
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
            return Params.BattleContext.Self.Combat.GetActiveStance() != null;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterInAnyStanceRequirement NewRequirement = new CharacterInAnyStanceRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
