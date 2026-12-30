using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // There is no air in the last zone of the spell: those in it that need some hold their breath (CreatureBreath).
    public sealed class SpellZoneWithoutAirEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Without Air";

        public SpellZoneWithoutAirEffect()
            : base(Name, false)
        {
        }

        public SpellZoneWithoutAirEffect(LifeSimCharacterParams Params)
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
                LastZone.IsAirless = true;
            }

            return "No air";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellZoneWithoutAirEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
