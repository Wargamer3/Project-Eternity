using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike of the action only counteracts when it deals precision damage, with a check of the class DC of its user, as a blade that cuts the threads of a spell. Runs at
    // the Spell Cast moment.
    public sealed class SpellCounteractAfterSneakAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Counteract After Sneak Attack";

        public SpellCounteractAfterSneakAttackEffect()
            : base(Name, false)
        {
        }

        public SpellCounteractAfterSneakAttackEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Counteract.FollowsSneakAttack = true;
            return "Counteracts after a sneak attack";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCounteractAfterSneakAttackEffect NewEffect = new SpellCounteractAfterSneakAttackEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
