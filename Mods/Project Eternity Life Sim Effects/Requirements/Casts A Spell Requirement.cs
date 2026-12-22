using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature casts a spell, once its checks passed and its cost was paid and before it resolves: every other creature of the fight is asked, the
    // spell's targets first, as one that counteracts it. The spell being cast is the trigger's spell (TriggeringSpell), its user the opponent.
    public sealed class CastsASpellRequirement : LifeSimRequirement
    {
        public CastsASpellRequirement()
            : this(null)
        {
        }

        public CastsASpellRequirement(LifeSimCharacterParams Params)
            : base(CastsSpellRequirementName, Params)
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
            CastsASpellRequirement NewRequirement = new CastsASpellRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
