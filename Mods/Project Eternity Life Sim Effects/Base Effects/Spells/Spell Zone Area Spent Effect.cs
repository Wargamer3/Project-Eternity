using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature that moves into one of the areas of the zone added last spends all of that area, as one of several pods that burst. Added at the Spell Cast moment after
    // Spell Zone Squares.
    public sealed class SpellZoneAreaSpentEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Area Spent";

        public SpellZoneAreaSpentEffect()
            : base(Name, false)
        {
        }

        public SpellZoneAreaSpentEffect(LifeSimCharacterParams Params)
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
            if (LastingSpell.ListZone.Count > 0 && LastingSpell.ListZone[LastingSpell.ListZone.Count - 1].Squares != null)
            {
                LastingSpell.ListZone[LastingSpell.ListZone.Count - 1].Squares.Rules.ClearsWholeArea = true;
            }

            return "Each area is spent once entered";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellZoneAreaSpentEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
