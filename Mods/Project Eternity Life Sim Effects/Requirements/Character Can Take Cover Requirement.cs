using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character is prone, beside a wall or already has cover from a foe: it can take cover.
    public sealed class CharacterCanTakeCoverRequirement : LifeSimRequirement
    {
        public CharacterCanTakeCoverRequirement()
            : this(null)
        {
        }

        public CharacterCanTakeCoverRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Can Take Cover", Params)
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
            return Character.Combat.CombatEncounter != null && TakenCover.CanTake(Character.Combat.CombatEncounter.Fight, Character);
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterCanTakeCoverRequirement NewRequirement = new CharacterCanTakeCoverRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
