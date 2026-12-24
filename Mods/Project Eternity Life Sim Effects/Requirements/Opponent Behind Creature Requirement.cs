using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when a creature between the character and its opponent gives it lesser cover.
    public sealed class OpponentBehindCreatureRequirement : LifeSimRequirement
    {
        public OpponentBehindCreatureRequirement()
            : this(null)
        {
        }

        public OpponentBehindCreatureRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Behind Creature", Params)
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
            OverworldEncounter Encounter = Params.BattleContext.Self.Combat.CombatEncounter;
            return Encounter != null && Params.BattleContext.Opponent != null && Encounter.Fight.HasCoveringCreature(Params.BattleContext.Self, Params.BattleContext.Opponent);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentBehindCreatureRequirement NewRequirement = new OpponentBehindCreatureRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
