using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ReturnBattleOpponentToHandEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Return Battle Opponent To Hand";

        public ReturnBattleOpponentToHandEffect()
            : base(Name, false)
        {
        }

        public ReturnBattleOpponentToHandEffect(SorcererStreetBattleParams Params)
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
            SorcererStreetBattleContext Battle = Params.GlobalContext;
            if (!Battle.CanUseBattleEffects)
            {
                return false;
            }

            BattleCreatureInfo Attacker = Battle.SelfCreature;
            BattleCreatureInfo Opponent = Battle.OpponentCreature;
            return Attacker.FinalHP > 0 && Opponent.FinalHP > 0 && !Attacker.DisplacedFromBattle && !Opponent.DisplacedFromBattle;
        }

        protected override string DoExecuteEffect()
        {
            BattleCreatureInfo Opponent = LocalContext.OpponentCreature;
            Opponent.DisplacedFromBattle = true;
            Opponent.ExitDestination = SorcererStreetBattleContext.BattleExitDestinations.Hand;
            Params.GlobalContext.QueueBattleAnimation(Opponent, "Sorcerer Street/Creature Return Activation Ability 3D");
            return "Return battle opponent to hand";
        }

        protected override BaseEffect DoCopy()
        {
            return new ReturnBattleOpponentToHandEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
