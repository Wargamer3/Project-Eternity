using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature falls to 0 Hit Points, as one that stayed too long in the state that kept it alive. Runs at a moment of a lasting spell, as Spell End.
    public sealed class SpellDropsCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Drops Creature";

        public SpellDropsCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellDropsCreatureEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.DropsToZeroHitPoints = true;
            return "Falls to 0 Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDropsCreatureEffect NewEffect = new SpellDropsCreatureEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
