using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character can Stride where it is: it stands on the ground, isn't prone and nothing holds it in place.
    public sealed class CharacterCanStrideRequirement : LifeSimRequirement
    {
        public CharacterCanStrideRequirement()
            : this(null)
        {
        }

        public CharacterCanStrideRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Can Stride", Params)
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
            PlayerCharacter Character = Params.BattleContext.Self;
            return Character.Combat.CombatEncounter != null && Character.Combat.CombatEncounter.CanStride(Character);
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterCanStrideRequirement NewRequirement = new CharacterCanStrideRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
