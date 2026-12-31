using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid during the very first turn of the fight, when the character takes it.
    public sealed class CharacterActsFirstRequirement : LifeSimRequirement
    {
        public CharacterActsFirstRequirement()
            : this(null)
        {
        }

        public CharacterActsFirstRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Acts First", Params)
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
            PlayerCharacter Self = Params.BattleContext.Self;
            Skirmish Fight = Params.BattleContext.Fight;
            if (Fight.Acting != Self || !Self.Combat.HasOnlyStartedFirstTurn())
            {
                return false;
            }

            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant != Self && Combatant.Combat.HasStartedTurn())
                {
                    return false;
                }
            }

            return true;
        }

        public override BaseSkillRequirement Copy()
        {
            return new CharacterActsFirstRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
