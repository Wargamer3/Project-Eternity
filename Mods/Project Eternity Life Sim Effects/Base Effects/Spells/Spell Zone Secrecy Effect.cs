using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last zone added to the spell is hard to see: only the spell user, its allies and the creatures that notice it with a Seek against the spell DC know where it is.
    // Added after the Spell Zone effect.
    public sealed class SpellZoneSecrecyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Secrecy";

        public SpellZoneSecrecyEffect()
            : base(Name, false)
        {
        }

        public SpellZoneSecrecyEffect(LifeSimCharacterParams Params)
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
                LastingSpell.ListZone[LastingSpell.ListZone.Count - 1].Secrecy = new SpellZoneSecrecy(Params.SpellCastContext.DifficultyClass);
            }

            return "Zone hidden";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellZoneSecrecyEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
