using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell needs one target on the side of its user and one on the other side, as an ally and the enemy it is warded against: it has 2 targets.
    public sealed class SpellTargetsBothSidesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Targets Both Sides";

        public SpellTargetsBothSidesEffect()
            : base(Name, false)
        {
        }

        public SpellTargetsBothSidesEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.TargetsBothSides = true;
            Params.SpellCastContext.MaxTargets = Math.Max(2, Params.SpellCastContext.MaxTargets);
            return "One target on each side";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellTargetsBothSidesEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
