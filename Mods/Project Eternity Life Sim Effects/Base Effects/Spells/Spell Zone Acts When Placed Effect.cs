using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures standing in the zone when it appears count as entering it: the Spell Zone Enter moment runs for them. Runs at the Spell Cast moment, after the effect that
    // makes the zone.
    public sealed class SpellZoneActsWhenPlacedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Acts When Placed";

        public SpellZoneActsWhenPlacedEffect()
            : base(Name, false)
        {
        }

        public SpellZoneActsWhenPlacedEffect(LifeSimCharacterParams Params)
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
            if (LastingSpell.ListZone.Count > 0)
            {
                LastingSpell.ListZone[LastingSpell.ListZone.Count - 1].ActsWhenPlaced = true;
            }

            return "Acts when placed";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellZoneActsWhenPlacedEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
