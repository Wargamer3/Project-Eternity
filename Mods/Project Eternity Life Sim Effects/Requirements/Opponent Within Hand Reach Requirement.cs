using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is within the reach of the empty hand of the character, whatever the reach of the weapon it wields.
    public sealed class OpponentWithinHandReachRequirement : LifeSimRequirement
    {
        public OpponentWithinHandReachRequirement()
            : this(null)
        {
        }

        public OpponentWithinHandReachRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Within Hand Reach", Params)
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
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            return Opponent != null && CombatFrame.Distance(Self, Opponent) <= OverworldEncounter.GetMeleeReachUnits(Self, Opponent, null);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentWithinHandReachRequirement NewRequirement = new OpponentWithinHandReachRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
