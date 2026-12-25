using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character Sustains a spell of its own: its traits and feats add to what the Sustain does, as a familiar that acts with each hex of its witch. The Shaped Spell
    // requirements read the spell.
    public sealed class SustainsSpellRequirement : LifeSimRequirement
    {
        public SustainsSpellRequirement()
            : this(null)
        {
        }

        public SustainsSpellRequirement(LifeSimCharacterParams Params)
            : base(SustainsSpellRequirementName, Params)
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
            SustainsSpellRequirement NewRequirement = new SustainsSpellRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
