using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class MoveOpponentEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Move Opponent";

        public MoveOpponentEffect()
            : base(Name, false)
        {
        }

        public MoveOpponentEffect(SorcererStreetBattleParams Params)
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
            SorcererStreetBattleContext Context = Params.GlobalContext;
            BattleCreatureInfo Attacker = Context.SelfCreature;
            BattleCreatureInfo Opponent = Context.OpponentCreature;

            return Context.CanUseBattleEffects && !Attacker.DisplacedFromBattle && !Opponent.DisplacedFromBattle;
        }

        protected override string DoExecuteEffect()
        {
            BattleCreatureInfo Opponent = LocalContext.OpponentCreature;
            Opponent.DisplacedFromBattle = true;
            Opponent.ExitDestination = SorcererStreetBattleContext.BattleExitDestinations.VacantLand;
            Opponent.DamageReceived = 0;
            SorcererStreetBattleContext Context = Params.GlobalContext;

            string Animation = "Sorcerer Street/Blaster Displacement Left Ability";
            if (Opponent == Context.DefenderCreature)
            {
                Animation = "Sorcerer Street/Blaster Displacement Right Ability";
            }

            Context.QueueBattleAnimation(Opponent, Animation);
            return "Move opponent out of battle";
        }

        protected override BaseEffect DoCopy()
        {
            MoveOpponentEffect NewEffect = new MoveOpponentEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
