using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while no foe of the character that stands observes it, as once it slipped out of sight.
    public sealed class CharacterUnnoticedRequirement : LifeSimRequirement
    {
        public CharacterUnnoticedRequirement()
            : this(null)
        {
        }

        public CharacterUnnoticedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Unnoticed", Params)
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
            Skirmish Fight = Params.BattleContext.Fight;
            foreach (PlayerCharacter Observer in Fight.Bodies)
            {
                if (Observer.CurrentHP > 0 && Fight.Relations.IsHostile(Observer, Character) && EncounterAwareness.GetDetectionState(Fight, Observer, Character) == EncounterAwareness.DetectionStates.Observed)
                {
                    return false;
                }
            }

            return true;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterUnnoticedRequirement NewRequirement = new CharacterUnnoticedRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
