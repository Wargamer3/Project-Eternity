using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reactor takes the outcome of the save in the place of the creature that saved, without its own defenses once that creature's applied, as a champion
    // for an ally that failed. Only for an effect that can be applied to another creature. Added at the Save Result moment.
    public sealed class SaveReactionTakenByReactorEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Save Reaction Taken By Reactor";

        public SaveReactionTakenByReactorEffect()
            : base(Name, false)
        {
        }

        public SaveReactionTakenByReactorEffect(LifeSimCharacterParams Params)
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
            return Params.SaveContext.Save.Effect.IsTransferable;
        }

        protected override string DoExecuteEffect()
        {
            Params.SaveContext.UsedReaction.TakesOutcome = true;

            return "Outcome taken by reactor";
        }

        // The AI takes it for an ally at half its Hit Points or fewer, when it has more Hit Points left than that ally.
        public override bool PreviewForAI()
        {
            PlayerCharacter Reactor = Params.BattleContext.Self;
            PlayerCharacter Protected = Params.SaveContext.Save.Defender;
            return Protected.CurrentHP * 2 <= Protected.MaxHP && Reactor.CurrentHP > Protected.CurrentHP;
        }

        protected override BaseEffect DoCopy()
        {
            SaveReactionTakenByReactorEffect NewEffect = new SaveReactionTakenByReactorEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
