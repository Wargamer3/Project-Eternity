using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell leaves a double of itself behind: the double stands there until a blow hits it or the spell ends, and the foes of the user no longer know where it
    // is. Runs at the Spell Cast moment.
    public sealed class SpellLeavesDecoyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Leaves Decoy";

        public SpellLeavesDecoyEffect()
            : base(Name, false)
        {
        }

        public SpellLeavesDecoyEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Summon.LeavesDecoy = true;
            Params.SpellCastContext.LastingSpell.SummonsCreature = true;
            return "Leaves a decoy";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLeavesDecoyEffect NewEffect = new SpellLeavesDecoyEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
