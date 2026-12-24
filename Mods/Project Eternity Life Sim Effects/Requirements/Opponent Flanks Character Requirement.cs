using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent flanks the character with one of its allies.
    public sealed class OpponentFlanksCharacterRequirement : LifeSimRequirement
    {
        public OpponentFlanksCharacterRequirement()
            : this(null)
        {
        }

        public OpponentFlanksCharacterRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Flanks Character", Params)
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
            return Self.Combat.CombatEncounter != null && Self.Combat.CombatEncounter.Fight.IsFlanked(Self, Params.BattleContext.Opponent);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentFlanksCharacterRequirement NewRequirement = new OpponentFlanksCharacterRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
