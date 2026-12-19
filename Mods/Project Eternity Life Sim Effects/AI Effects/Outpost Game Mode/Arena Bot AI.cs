using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a bot of an Outpost match looks for: the match it fights in, the nearest enemy, and where its egg errand leads.
    public static class ArenaBotAI
    {
        // The bot's fighter in the match played on the map, or null outside a match or for a body that is not fighting.
        public static ArenaFighter GetBotAI(NavMapGameManager Map, PlayerCharacter Owner)
        {
            if (Map == null || Map.Arena == null || Owner == null || !Map.Arena.Match.Fight.IsFighting(Owner))
            {
                return null;
            }

            ArenaFighter Bot = Map.Arena.Match.Fight.GetFighter(Owner);
            if (Bot.IsDead() || Map.Arena.Match.HasWinner())
            {
                return null;
            }

            return Bot;
        }

        // The nearest living enemy within MaxUnits on the ground, or farther when a radar of the bot's team sees it:
        // guardians only, or every enemy but the guardians.
        public static ArenaFighter GetNearestEnemyAI(ArenaMatch Match, ArenaFighter Bot, float MaxUnits, bool Guardians)
        {
            ArenaFighter NearestEnemy = null;
            float NearestDistance = float.MaxValue;
            float MaxDistance = MaxUnits * MaxUnits;
            Vector3 BotPosition = ArenaGround.GetWorldPosition(Bot.Character);
            foreach (ArenaFighter ActiveFighter in Match.Fight.ListFighter)
            {
                if (ActiveFighter.IsDead() || ActiveFighter.Respawns == Guardians || !Match.Fight.Relations.IsHostile(Bot.Character, ActiveFighter.Character))
                {
                    continue;
                }

                Vector3 Offset = ArenaGround.GetWorldPosition(ActiveFighter.Character) - BotPosition;
                float Distance = Offset.X * Offset.X + Offset.Y * Offset.Y;
                if ((Distance <= MaxDistance || ActiveFighter.SeenByEnemyRadar) && Distance < NearestDistance)
                {
                    NearestEnemy = ActiveFighter;
                    NearestDistance = Distance;
                }
            }

            return NearestEnemy;
        }

        // The deployable a bot buys for its team: of those the team can pay for, the one it has the fewest of standing. Null when it can pay for none.
        public static ArenaDeployable GetDeployableAI(ArenaSession Session, ArenaTeam Team)
        {
            ArenaDeployable FewestDeployable = null;
            int FewestCount = int.MaxValue;
            foreach (ArenaDeployable ActiveDeployable in Session.ListDeployable)
            {
                if (ActiveDeployable.Cost > Team.Points)
                {
                    continue;
                }

                int Count = 0;
                foreach (ArenaPlacedDeployable ActivePlaced in Session.Match.Deployments.ListPlaced)
                {
                    if (ActivePlaced.Team == Team && ActivePlaced.Deployable == ActiveDeployable)
                    {
                        Count++;
                    }
                }

                if (Count < FewestCount)
                {
                    FewestDeployable = ActiveDeployable;
                    FewestCount = Count;
                }
            }

            return FewestDeployable;
        }

        // Where a bot puts a deployable: in front of the nearest outpost its team holds, or of its base, on the side of the enemy base.
        public static Vector2 GetDeploySpotAI(ArenaMatch Match, ArenaFighter Bot, float DistanceUnits)
        {
            ArenaTeam BotTeam = Match.GetTeam(Bot.Team);
            Vector3 BotPosition = ArenaGround.GetWorldPosition(Bot.Character);
            Vector2 Guarded = BotTeam.Base.GetCenter();
            float NearestDistance = float.MaxValue;
            foreach (ArenaOutpost ActiveOutpost in Match.ListOutpost)
            {
                float Distance = Vector2.DistanceSquared(new Vector2(BotPosition.X, BotPosition.Y), ActiveOutpost.Area.GetCenter());
                if (ActiveOutpost.IsHeldBy(BotTeam) && Distance < NearestDistance)
                {
                    Guarded = ActiveOutpost.Area.GetCenter();
                    NearestDistance = Distance;
                }
            }

            Vector2 Toward = GetEnemyBaseDirectionAI(Match, BotTeam, Guarded);
            return Guarded + Toward * DistanceUnits;
        }

        // The direction from the point to the nearest enemy base, or along X when there is none.
        public static Vector2 GetEnemyBaseDirectionAI(ArenaMatch Match, ArenaTeam BotTeam, Vector2 From)
        {
            Vector2 Toward = Vector2.UnitX;
            float NearestDistance = float.MaxValue;
            foreach (ArenaTeam ActiveTeam in Match.ListTeam)
            {
                Vector2 Offset = ActiveTeam.Base.GetCenter() - From;
                if (ActiveTeam != BotTeam && Offset.LengthSquared() > 0.0001f && Offset.LengthSquared() < NearestDistance)
                {
                    Toward = Vector2.Normalize(Offset);
                    NearestDistance = Offset.LengthSquared();
                }
            }

            return Toward;
        }

        // A bot carrying an egg heads for the nearest outpost that can take it. One without an egg heads for its base when the
        // base has an egg and some outpost can take it. Null when there is no errand.
        public static WorldArea GetEggDestinationAI(ArenaMatch Match, ArenaFighter Bot)
        {
            ArenaOutpost NearestOutpost = null;
            float NearestDistance = float.MaxValue;
            Vector3 BotPosition = ArenaGround.GetWorldPosition(Bot.Character);
            foreach (ArenaOutpost ActiveOutpost in Match.ListOutpost)
            {
                if (!ActiveOutpost.IsEmpty() || ActiveOutpost.HasEgg())
                {
                    continue;
                }

                float Distance = Vector2.DistanceSquared(new Vector2(BotPosition.X, BotPosition.Y), ActiveOutpost.Area.GetCenter());
                if (Distance < NearestDistance)
                {
                    NearestOutpost = ActiveOutpost;
                    NearestDistance = Distance;
                }
            }

            if (NearestOutpost == null)
            {
                return null;
            }

            if (Bot.CarriesEgg)
            {
                return NearestOutpost.Area;
            }

            ArenaTeam BotTeam = Match.GetTeam(Bot.Team);
            if (BotTeam.Eggs > 0)
            {
                return BotTeam.Base;
            }

            return null;
        }
    }
}
