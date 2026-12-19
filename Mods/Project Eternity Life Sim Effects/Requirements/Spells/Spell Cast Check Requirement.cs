using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the game checks whether a spell can be cast, before its target is chosen.
    public sealed class SpellCastCheckRequirement : LifeSimRequirement
    {
        public SpellCastCheckRequirement()
            : this(null)
        {
        }

        public SpellCastCheckRequirement(LifeSimCharacterParams Params)
            : base(SpellCastCheckRequirementName, Params)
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
            SpellCastCheckRequirement NewRequirement = new SpellCastCheckRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
