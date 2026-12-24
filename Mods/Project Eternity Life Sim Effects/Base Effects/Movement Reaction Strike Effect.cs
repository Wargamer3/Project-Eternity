using ProjectEternity.Core;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reaction of the character is a melee Strike against the opponent that moves or gives it another opening, with its weapon or its unarmed attack.
    // The skills that follow this effect are activated once that Strike is over.
    public sealed class MovementReactionStrikeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Movement Reaction Strike";

        public MovementReactionStrikeEffect()
            : base(Name, false)
        {
        }

        public MovementReactionStrikeEffect(LifeSimCharacterParams Params)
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
            PlayerCharacter Reactor = Params.BattleContext.Self;

            return MeleeReach.GetReactionWeapon(Reactor, Params.BattleContext.Opponent) != null;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Reactor = Params.BattleContext.Self;
            PlayerCharacter Mover = Params.BattleContext.Opponent;
            Skirmish Fight = Params.BattleContext.Fight;
            LifeSimWatcherReactionContext ReactionContext = Params.WatcherReactionContext;
            string ReactionName = ReactionContext.ReactionName;
            // The Strike can play other skills before it comes back: nothing is read from the contexts after it.
            EncounterReactionStrike StartedStrike = Fight.Strikes.StartReactionStrike(Reactor, Mover, MeleeReach.GetReactionWeapon(Reactor, Mover), RandomHelper.Next(20) + 1, ReactionName, 0, true);
            if (StartedStrike != null)
            {
                StartedStrike.ListActiveSkill.AddRange(ListFollowingSkill);
            }

            ReactionContext.StartedStrike = StartedStrike;

            return ReactionName;
        }

        protected override BaseEffect DoCopy()
        {
            MovementReactionStrikeEffect NewEffect = new MovementReactionStrikeEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
