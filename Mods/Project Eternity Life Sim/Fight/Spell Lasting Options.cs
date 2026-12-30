using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The options a lasting spell offered at the rank it was cast, for what changes the one it has.
    public static class SpellLastingOptions
    {
        public static List<string> GetOptions(LifeSimCharacterParams Params, ActiveSpell LastingSpell)
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            Params.SpellCasts.BeginNestedCast();
            List<string> ListOption = new List<string>(LastingSpell.SourceCastableSpell.Prepare(LastingSpell.CastRank, LastingSpell.ActionsSpent, null).ListCastChoice);
            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return ListOption;
        }
    }
}
