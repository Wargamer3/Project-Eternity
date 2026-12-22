using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reactor takes all the effects of the hit in the target's place, without its own defenses once the target's applied, as a champion for an ally.
    // Added at the Targeted Attack Hit moment.
    public sealed class TargetedAttackTakenByReactorEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Targeted Attack Taken By Reactor";

        public TargetedAttackTakenByReactorEffect()
            : base(Name, false)
        {
        }

        public TargetedAttackTakenByReactorEffect(LifeSimCharacterParams Params)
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
            Params.TargetedAttackContext.UsedReaction.TakesHit = true;

            return "Hit taken by reactor";
        }

        // The AI takes it for an ally at half its Hit Points or fewer, when it has more Hit Points left than that ally.
        public override bool PreviewForAI()
        {
            PlayerCharacter Reactor = Params.BattleContext.Self;
            PlayerCharacter Protected = Params.BattleContext.ThreatenedCreature;
            return Protected.CurrentHP * 2 <= Protected.MaxHP && Reactor.CurrentHP > Protected.CurrentHP;
        }

        protected override BaseEffect DoCopy()
        {
            TargetedAttackTakenByReactorEffect NewEffect = new TargetedAttackTakenByReactorEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
