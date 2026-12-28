using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The double of its target the spell makes has as many Hit Points as the target has now. Added at the Spell Cast moment, after Spell Duplicates Target.
    public sealed class SpellDuplicateKeepsHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Duplicate Keeps Hit Points";

        public SpellDuplicateKeepsHitPointsEffect()
            : base(Name, false)
        {
        }

        public SpellDuplicateKeepsHitPointsEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Summon.DuplicateKeepsHitPoints = true;
            return "The same Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellDuplicateKeepsHitPointsEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
