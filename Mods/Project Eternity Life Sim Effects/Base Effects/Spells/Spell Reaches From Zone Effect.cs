using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The hands of the user of the spell reach what is beside its zone as if it stood there: it picks up weapons, and uses what it carries on the creatures there. The
    // spell ends once it leaves the place where it cast it.
    public sealed class SpellReachesFromZoneEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Reaches From Zone";

        public SpellReachesFromZoneEffect()
            : base(Name, false)
        {
        }

        public SpellReachesFromZoneEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.ReachesFromZone = true;
            return "Reaches from afar";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellReachesFromZoneEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
