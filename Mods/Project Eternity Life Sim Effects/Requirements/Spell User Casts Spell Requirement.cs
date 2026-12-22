using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A moment of a lasting spell: its user casts another spell, once it passed its checks, as a wheel that adds cold damage to a fire spell. The cast spell's
    // context is the casting spell context of the moment.
    public sealed class SpellUserCastsSpellRequirement : LifeSimRequirement
    {
        public SpellUserCastsSpellRequirement()
            : this(null)
        {
        }

        public SpellUserCastsSpellRequirement(LifeSimCharacterParams Params)
            : base(SpellUserCastsSpellRequirementName, Params)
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
            SpellUserCastsSpellRequirement NewRequirement = new SpellUserCastsSpellRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
