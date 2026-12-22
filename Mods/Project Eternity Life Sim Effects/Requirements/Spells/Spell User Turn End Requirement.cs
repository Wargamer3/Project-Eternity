using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The end of the spell user's turn while the spell lasts, run once for the creatures in the spell's zone, as a cloud whose rain burns the undead.
    public sealed class SpellUserTurnEndRequirement : LifeSimRequirement
    {
        public SpellUserTurnEndRequirement()
            : this(null)
        {
        }

        public SpellUserTurnEndRequirement(LifeSimCharacterParams Params)
            : base(SpellUserTurnEndRequirementName, Params)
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
            SpellUserTurnEndRequirement NewRequirement = new SpellUserTurnEndRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
