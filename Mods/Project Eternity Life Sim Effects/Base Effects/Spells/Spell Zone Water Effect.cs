using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last zone of the spell is full of deep water: those in it swim, and the ones that can't breathe there hold their breath (CreatureBreath).
    public sealed class SpellZoneWaterEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Water";

        public SpellZoneWaterEffect()
            : base(Name, false)
        {
        }

        public SpellZoneWaterEffect(LifeSimCharacterParams Params)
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
                SpellZone LastZone = LastingSpell.ListZone[LastingSpell.ListZone.Count - 1];
                LastZone.IsWater = true;
            }

            return "Water";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellZoneWaterEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
