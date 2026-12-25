using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The maneuvers of the action come once its Strikes are all made, only when one of them dealt precision damage, and without the multiple attack penalty when each of them
    // dealt damage. Runs at the Spell Cast moment.
    public sealed class SpellManeuverAfterSneakAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Maneuver After Sneak Attack";

        public SpellManeuverAfterSneakAttackEffect()
            : base(Name, false)
        {
        }

        public SpellManeuverAfterSneakAttackEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ManeuversFollowSneakAttack = true;
            return "Maneuver after a sneak attack";
        }

        protected override BaseEffect DoCopy()
        {
            SpellManeuverAfterSneakAttackEffect NewEffect = new SpellManeuverAfterSneakAttackEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
