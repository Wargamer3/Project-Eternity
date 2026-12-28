using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts on a creature, it is a minion of the spell user, on its side: it has no turns of its own, and acts when its master commands it. Added at the
    // Spell Cast moment.
    public sealed class SpellTakesMinionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Takes Minion";

        public SpellTakesMinionEffect()
            : base(Name, false)
        {
        }

        public SpellTakesMinionEffect(LifeSimCharacterParams Params)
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
        {
            Params.SpellCastContext.LastingSpell.TakesMinion = true;
            return "Takes a minion";
        }
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellTakesMinionEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
