using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature the spell brings to 0 Hit Points dies instead of falling unconscious, as a death effect.
    public sealed class SpellKillsAtZeroHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Kills At Zero Hit Points";

        public SpellKillsAtZeroHitPointsEffect()
            : base(Name, false)
        {
        }

        public SpellKillsAtZeroHitPointsEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.KillsAtZeroHitPoints = true;
            return "Kills at 0 Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellKillsAtZeroHitPointsEffect NewEffect = new SpellKillsAtZeroHitPointsEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
