namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An outpost of an arena match. An empty outpost takes an egg; when the egg hatches, its team holds the outpost and the
    // creature that came out guards it. Killing the creature empties the outpost again.
    public sealed class ArenaOutpost
    {
        public readonly WorldArea Area;
        private ArenaTeam Holder;
        private ArenaFighter Guardian;
        private ArenaTeam EggTeam;
        public double HatchRemaining;
        // The body of the last guardian killed here, left where it fell until the next one hatches.
        public PlayerCharacter FallenGuardian;

        public ArenaOutpost(WorldArea Area)
        {
            this.Area = Area;
            Holder = null;
            Guardian = null;
            EggTeam = null;
            HatchRemaining = 0d;
            FallenGuardian = null;
        }

        public bool IsEmpty()
        {
            return Holder == null;
        }

        public bool IsHeldBy(ArenaTeam Team)
        {
            return Holder == Team;
        }

        public ArenaTeam GetHolder()
        {
            return Holder;
        }

        public void Take(ArenaTeam Team)
        {
            Holder = Team;
        }

        public void Lose()
        {
            Holder = null;
            Guardian = null;
        }

        public bool HasGuardian()
        {
            return Guardian != null;
        }

        public ArenaFighter GetGuardian()
        {
            return Guardian;
        }

        public void SetGuardian(ArenaFighter NewGuardian)
        {
            Guardian = NewGuardian;
        }

        public bool HasEgg()
        {
            return EggTeam != null;
        }

        public ArenaTeam GetEggTeam()
        {
            return EggTeam;
        }

        public void PlaceEgg(ArenaTeam Team, double HatchSeconds)
        {
            EggTeam = Team;
            HatchRemaining = HatchSeconds;
        }

        public void ClearEgg()
        {
            EggTeam = null;
            HatchRemaining = 0d;
        }
    }
}
