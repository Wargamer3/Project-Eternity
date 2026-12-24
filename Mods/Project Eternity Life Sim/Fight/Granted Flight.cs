namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The flight a move gives a mover that has none, at its Speed. It holds the mover in the air until what gave the move is over, then the mover falls.
    public static class GrantedFlight
    {
        public static void Give(GrantedMove Move)
        {
            if (Move.Mover.Combat.Flight != null)
            {
                return;
            }

            EncounterFlightRule Rule = new EncounterFlightRule(EncounterFlightRule.Flyers.SpellUser, false, 1, false, 0f, false, string.Empty, 0, 0, 0, 0, false);
            ActiveSpell FlightSpell = new ActiveSpell(Move.SourceSpell.SourceCastableSpell, Move.SourceSpell.CastRank, 1);
            Move.GivenFlight = new EncounterFlight(Rule, Move.SourceSpell.CastRank, FlightSpell);
            Move.Mover.Combat.AddFlight(Move.GivenFlight);
        }

        public static void End(GrantedMove Move)
        {
            if (Move.GivenFlight == null)
            {
                return;
            }

            Move.GivenFlight.FlightSpell.RoundsLeft = 0;
            Move.Mover.Combat.AdvanceFlights();
        }
    }
}
