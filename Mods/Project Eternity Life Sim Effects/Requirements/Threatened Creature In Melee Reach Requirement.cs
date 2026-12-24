using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of a reaction to an attack or to damage, valid when the creature the attack targets or the effect would damage stands within the melee reach of the
    // character.
    public sealed class ThreatenedCreatureInMeleeReachRequirement : LifeSimRequirement
    {
        public ThreatenedCreatureInMeleeReachRequirement()
            : this(null)
        {
        }

        public ThreatenedCreatureInMeleeReachRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Threatened Creature In Melee Reach", Params)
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
            PlayerCharacter ThreatenedCreature = Params.BattleContext.ThreatenedCreature;
            return CombatFrame.Distance(Self, ThreatenedCreature) <= OverworldEncounter.GetMeleeReachUnits(Self, ThreatenedCreature, null);
        }

        public override BaseSkillRequirement Copy()
        {
            ThreatenedCreatureInMeleeReachRequirement NewRequirement = new ThreatenedCreatureInMeleeReachRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
