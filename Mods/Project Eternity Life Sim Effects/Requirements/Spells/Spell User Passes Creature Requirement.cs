using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the user of a lasting spell comes past an enemy it tumbled through or leapt over, which is the creature the spell acts on.
    public sealed class SpellUserPassesCreatureRequirement : LifeSimRequirement
    {
        public SpellUserPassesCreatureRequirement()
            : this(null)
        {
        }

        public SpellUserPassesCreatureRequirement(LifeSimCharacterParams Params)
            : base(SpellUserPassesCreatureRequirementName, Params)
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
            SpellUserPassesCreatureRequirement NewRequirement = new SpellUserPassesCreatureRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
