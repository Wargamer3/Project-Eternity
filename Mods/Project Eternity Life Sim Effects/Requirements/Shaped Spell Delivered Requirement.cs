using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Shapes Spell moment, valid once a Strike of the action delivers the spell (Life Sim Spell Delivered By Strike), for what the action adds to that Strike.
    public sealed class ShapedSpellDeliveredRequirement : LifeSimRequirement
    {
        public ShapedSpellDeliveredRequirement()
            : this(null)
        {
        }

        public ShapedSpellDeliveredRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Shaped Spell Delivered", Params)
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
            return Params.SpellCastContext.StrikeDelivery.IsRequested;
        }

        public override BaseSkillRequirement Copy()
        {
            ShapedSpellDeliveredRequirement NewRequirement = new ShapedSpellDeliveredRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
