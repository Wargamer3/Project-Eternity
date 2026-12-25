using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character casts a spell: it alone is asked. The spell is the trigger's (Triggering Spell Trait).
    public sealed class CastsOwnSpellRequirement : LifeSimRequirement
    {
        public CastsOwnSpellRequirement()
            : this(null)
        {
        }

        public CastsOwnSpellRequirement(LifeSimCharacterParams Params)
            : base(CastsOwnSpellRequirementName, Params)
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
            CastsOwnSpellRequirement NewRequirement = new CastsOwnSpellRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
