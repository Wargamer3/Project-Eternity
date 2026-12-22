using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the turn of the spell user starts while its barrier stands: the spell acts on the creature its user chooses among those it is aware of standing
    // in a zone along the barrier (Spell Barrier Zone), the opponent, as the limbs of a wall of bones that strike a creature beside it. An attack it makes ignores
    // the cover of the barrier itself (EncounterBarrierUserTurnStart).
    public sealed class BarrierUserTurnStartRequirement : LifeSimRequirement
    {
        public BarrierUserTurnStartRequirement()
            : this(null)
        {
        }

        public BarrierUserTurnStartRequirement(LifeSimCharacterParams Params)
            : base(BarrierUserTurnStartRequirementName, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            BarrierUserTurnStartRequirement NewRequirement = new BarrierUserTurnStartRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
