using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects leave a glittering trail on the ground behind them while it lasts.
    public sealed class SpellLeavesTrailEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Leaves Trail";

        public SpellLeavesTrailEffect()
            : base(Name, false)
        {
        }

        public SpellLeavesTrailEffect(LifeSimCharacterParams Params)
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
            LastingSpell.LeavesTrail = true;
            return "Leaves a trail";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellLeavesTrailEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
