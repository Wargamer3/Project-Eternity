using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At a reaction's moment: the AI uses the reaction only while the hostile creature that triggered it takes its turn with actions left, as an escape from the
    // attacks still to come. It does nothing else.
    public sealed class ReactionWhileOpponentActsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Reaction While Opponent Acts";

        public ReactionWhileOpponentActsEffect()
            : base(Name, false)
        {
        }

        public ReactionWhileOpponentActsEffect(LifeSimCharacterParams Params)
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

            return "AI reaction rule";
        }

        public override bool PreviewForAI()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter Opponent = BattleContext.Opponent;
            return BattleContext.Fight.Acting == Opponent && Opponent.Combat.ActionsLeft > 0 && BattleContext.Fight.Relations.IsHostile(BattleContext.Self, Opponent);
        }

        protected override BaseEffect DoCopy()
        {
            ReactionWhileOpponentActsEffect NewEffect = new ReactionWhileOpponentActsEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
