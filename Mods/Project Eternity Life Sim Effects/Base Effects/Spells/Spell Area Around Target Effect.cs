using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The emanation of the cast surrounds the creature the spell targets instead of its user, as a swarm that covers it.
    public sealed class SpellAreaAroundTargetEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Area Around Target";

        public SpellAreaAroundTargetEffect()
            : base(Name, false)
        {
        }

        public SpellAreaAroundTargetEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.AreaAroundTarget = true;
            return "Area around the target";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellAreaAroundTargetEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
