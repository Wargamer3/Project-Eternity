using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The body of a favorite creature that walks through the world with its sorcerer, and fights beside them as strong as its card became.
    /// </summary>
    public sealed class WalkingFavorite
    {
        private const double LookSeconds = 0.25d;
        // Too far to catch up: it comes back behind its sorcerer.
        private const float LostDistance = 16f * PracticeMath.UnitsPerMeter;

        public readonly FavoriteCreature Favorite;
        public readonly PlayerCharacter Body;
        public readonly CompanionWay Way;
        private readonly NavMapGameManager MapManager;
        private readonly PlayerCharacter Leader;
        // What its card was when this body was made.
        private readonly int WorldDamage;
        private readonly int WorldHP;
        public bool IsInWorld;
        private double LookDelay;

        // It is not in the world yet.
        public WalkingFavorite(FavoriteCreature Favorite, NavMapGameManager MapManager, PlayerCharacter Leader)
        {
            this.Favorite = Favorite;
            this.MapManager = MapManager;
            this.Leader = Leader;
            BestiaryEntry CreatureEntry = new BestiaryEntry(Favorite.BestiaryPath);
            if (Favorite.LookPath.Length > 0)
            {
                CreatureEntry.ModelPath = Favorite.LookPath;
            }

            WorldDamage = Favorite.Growth.GetWorldDamage();
            WorldHP = Favorite.Growth.GetWorldHP();
            CreatureEntry.HitPoints += WorldHP;
            foreach (BestiaryStrike CreatureStrike in CreatureEntry.ListStrike)
            {
                CreatureStrike.Damage = GetStrongerDamage(CreatureStrike.Damage, WorldDamage);
            }

            Body = new PlayerCharacter(CreatureEntry, MapManager.Content, MapManager, Leader.SharedMapContex.CurrentMapInfo);
            Body.Combat.Side = Leader.Combat.Side;
            Body.Combat.CombatFactionId = Leader.Combat.CombatFactionId;
            // Without the path, it also learns what the companions of a player know in a fight.
            Body.AI.AIProfilePath = string.Empty;
            Body.AI.AIProfile = new CharacterAIProfile(CharacterCompanion.AIProfilePath);
            Body.AI.AIProfile.LoadBehaviorSets();
            Body.AI.AIControlled = true;
            Body.Init();
            Way = new CompanionWay(MapManager, Body, Leader);
        }

        private static string GetStrongerDamage(string PrintedDamage, int AddedDamage)
        {
            DamageExpression StrikeDamage = PracticeMath.ParseDamage(PrintedDamage);
            return StrikeDamage.Count + "d" + StrikeDamage.Faces + "+" + (StrikeDamage.Bonus + AddedDamage);
        }

        // Its sorcerer spent points on it, or took some back, since this body was made.
        public bool IsOutgrown()
        {
            return WorldDamage != Favorite.Growth.GetWorldDamage() || WorldHP != Favorite.Growth.GetWorldHP();
        }

        public bool IsFighting()
        {
            return Body.Combat.CombatEncounter != null;
        }

        public bool HasFallen()
        {
            return Body.CurrentHP <= 0;
        }

        public void EnterWorld()
        {
            IsInWorld = true;
            StandBesideLeader(true);
            Body.AI.SeedBelief();
            AIObjective FollowOrder = new AIObjective();
            FollowOrder.GoalName = FollowSorcererOrder.FollowGoal;
            FollowOrder.ChosenBehavior = new FollowSorcererOrder(this);
            FollowOrder.IsStandingOrder = true;
            Body.Orders.CommitBottom(FollowOrder);
        }

        public void LeaveWorld()
        {
            IsInWorld = false;
            while (Body.Orders.TopObjective() != null)
            {
                Body.Orders.PopTopObjective();
            }

            Body.SharedMapContex.CurrentMapInfo.Drop(Body);
            MapManager.Physics.Release(Body);
        }

        // Only while it is in the world.
        public void Update(double ElapsedSeconds)
        {
            LookDelay -= ElapsedSeconds;
            if (LookDelay > 0d)
            {
                return;
            }

            LookDelay = LookSeconds;
            // It can be renamed while it walks.
            Body.Name = Favorite.Name;
            if (Body.CurrentHP < Body.MaxHP)
            {
                // Nothing heals wounds in this world, no more for it than for its sorcerer.
                Body.HealthRecovery.RecoverFully();
            }

            if (MapManager.Physics.Drives(Leader))
            {
                // It never bars the way of its sorcerer.
                MapManager.Physics.ShareSpace(Body, Leader);
            }

            if (Way.GetLeaderDistance() > LostDistance)
            {
                StandBesideLeader(false);
            }
            else
            {
                Way.Look();
            }
        }

        private void StandBesideLeader(bool IsSeen)
        {
            Way.ForgetTrail();
            Leader.SharedMapContex.CurrentMapInfo.Adopt(Body);
            Body.Movement.SetPosition(ArenaGround.GetLocalPosition(Body, Way.GetPlaceBesideLeader(IsSeen)));
            // The physics keeps it on the ground and out of the walls.
            MapManager.Physics.Adopt(Body);
            Body.RotationMatrix = Leader.RotationMatrix;
        }
    }
}
