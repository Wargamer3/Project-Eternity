using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The opponent can not see where the character is: it is hidden from it or undetected by it.
    public sealed class CharacterHiddenFromOpponentRequirement : LifeSimRequirement
    {
        public CharacterHiddenFromOpponentRequirement()
            : this(null)
        {
        }

        public CharacterHiddenFromOpponentRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Hidden From Opponent", Params)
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
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            if (Opponent == null)
            {
                return false;
            }

            Skirmish Fight = Params.BattleContext.Self.Combat.CombatEncounter.Fight;
            return EncounterAwareness.GetDetectionState(Fight, Opponent, Params.BattleContext.Self) != EncounterAwareness.DetectionStates.Observed;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterHiddenFromOpponentRequirement NewRequirement = new CharacterHiddenFromOpponentRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
