using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Who still knows where its foes are in an action fight. The creatures that nobody of their side can tell for a while give up and leave it: it ends once no foe is left. One that
    /// runs away gets out of the fight the same way, by itself.
    /// </summary>
    public sealed class ActionPursuit
    {
        // A foe this close is heard behind a wall.
        private const float HeardMeters = 8f;
        // How far a foe is made out under the sky. In a dungeon, it is as far as people see each other there.
        private const float SkyMeters = 40f;
        // How far they call out to the others of their side where a foe is.
        private const float CallMeters = 15f;
        // One out of breath only follows what is this close.
        private const float TiredSightMeters = 10f;
        // Those who gave up leave the others alone for this long.
        private const double TruceSeconds = 15d;
        private const double LookSeconds = .5d;
        public const double LostSeconds = 5d;
        // Those who run after a foe slow down this far from the last blow.
        private const float TiringMeters = 20f;
        private const float TiredShare = .7f;
        // One that ran away for this long with a foe still beside it turns around, and fights to the end.
        private const double LongestRunSeconds = 8d;
        private const float CaughtMeters = 3f;
        // The ways out take a moment to find: one that found none looks again after this long.
        private const double SearchSeconds = 3d;

        private readonly OverworldEncounter Encounter;
        // How long the creature has had no idea where its foes are.
        private readonly Dictionary<PlayerCharacter, double> DicLostSecondsByCreature;
        private readonly Dictionary<PlayerCharacter, double> DicRunSecondsByRunaway;
        // Where each of them runs to, in the world.
        private readonly Dictionary<PlayerCharacter, Vector3> DicRefugeByRunaway;
        private readonly List<PlayerCharacter> ListCornered;
        // When each creature may look for a way out again.
        private readonly Dictionary<PlayerCharacter, double> DicNextSearchByCreature;
        private double ElapsedSeconds;
        private double LookRemaining;
        // The creature that took the last blow, and where in the world. Null before the first one.
        private PlayerCharacter LastStruckCreature;
        private Vector3 LastBlowPlace;

        public ActionPursuit(OverworldEncounter Encounter)
        {
            this.Encounter = Encounter;
            DicLostSecondsByCreature = new Dictionary<PlayerCharacter, double>();
            DicRunSecondsByRunaway = new Dictionary<PlayerCharacter, double>();
            DicRefugeByRunaway = new Dictionary<PlayerCharacter, Vector3>();
            ListCornered = new List<PlayerCharacter>();
            DicNextSearchByCreature = new Dictionary<PlayerCharacter, double>();
        }

        public void NoteBlow(PlayerCharacter StruckCreature)
        {
            LastStruckCreature = StruckCreature;
            LastBlowPlace = ArenaGround.GetWorldPosition(StruckCreature);
        }

        public bool IsRunningAway(PlayerCharacter Creature)
        {
            return DicRefugeByRunaway.ContainsKey(Creature);
        }

        // In the world.
        public Vector3 GetRefuge(PlayerCharacter Runaway)
        {
            return DicRefugeByRunaway[Runaway];
        }

        // False for one that was caught as it ran, and in a duel, which nobody leaves: it would never end.
        public bool CanRunAway(PlayerCharacter Creature)
        {
            return Encounter.IsOpenToOthers && !ListCornered.Contains(Creature);
        }

        // The creature looks for a room to run away to, and sets off when there is one. False when it stays.
        public bool RunAway(PlayerCharacter Creature)
        {
            double NextSearch;
            if (DicNextSearchByCreature.TryGetValue(Creature, out NextSearch) && ElapsedSeconds < NextSearch)
            {
                return false;
            }

            DicNextSearchByCreature[Creature] = ElapsedSeconds + SearchSeconds;
            Vector3 Refuge;
            if (!FindRefuge(Creature, out Refuge))
            {
                return false;
            }

            DicRefugeByRunaway[Creature] = Refuge;
            DicRunSecondsByRunaway[Creature] = 0d;
            Encounter.Fight.Report(new CombatLogLine().AddCombatant(Creature).AddText(" runs away."));
            return true;
        }

        // Another room of the dungeon, or open ground far from its foes.
        private bool FindRefuge(PlayerCharacter Creature, out Vector3 Refuge)
        {
            List<PlayerCharacter> ListFoe = Encounter.Action.GetStandingFoes(Creature);
            if (WorldStream.DungeonPlaces.GetPlaceOf(Creature) != null)
            {
                return WorldStream.DungeonPlaces.FindRefuge(Creature, ListFoe, out Refuge);
            }

            return OpenRefuge.Find(Creature, ListFoe, out Refuge);
        }

        // How fast the creature still runs after its foe.
        public float GetPaceShare(PlayerCharacter Creature)
        {
            if (IsRunningAway(Creature) || Encounter.Action.IsOnPlayersSide(Creature) || !IsTired(Creature))
            {
                return 1f;
            }

            return TiredShare;
        }

        private bool IsTired(PlayerCharacter Creature)
        {
            return LastStruckCreature != null && Vector3.Distance(ArenaGround.GetWorldPosition(Creature), LastBlowPlace) > TiringMeters * PracticeMath.UnitsPerMeter;
        }

        // From 0 while one of its foes knows where the character is to 1 when they give up.
        public float GetEscapeShare(PlayerCharacter Character)
        {
            double ShortestLoss = LostSeconds;
            foreach (PlayerCharacter Creature in Encounter.Fight.Bodies)
            {
                if (!Encounter.Action.IsStandingFoe(Character, Creature) || Creature.Combat.Owner != null)
                {
                    continue;
                }

                double LostTime;
                DicLostSecondsByCreature.TryGetValue(Creature, out LostTime);
                ShortestLoss = Math.Min(ShortestLoss, LostTime);
            }

            return Convert.ToSingle(ShortestLoss / LostSeconds);
        }

        public void Update(double Seconds)
        {
            ElapsedSeconds += Seconds;
            LookRemaining -= Seconds;
            // Nobody gives up a duel.
            if (LookRemaining > 0d || !Encounter.IsOpenToOthers)
            {
                return;
            }

            LookRemaining = LookSeconds;
            List<PlayerCharacter> ListInformedCreature = GetInformedCreatures();
            foreach (PlayerCharacter Creature in new List<PlayerCharacter>(Encounter.Fight.Bodies))
            {
                if (Creature.CurrentHP <= 0 || Creature.Combat.Owner != null || Encounter.Action.IsOnPlayersSide(Creature))
                {
                    continue;
                }

                FollowRunaway(Creature);
                if (KnowsWhereFoesAre(Creature, ListInformedCreature))
                {
                    DicLostSecondsByCreature[Creature] = 0d;
                    continue;
                }

                double LostTime;
                DicLostSecondsByCreature.TryGetValue(Creature, out LostTime);
                DicLostSecondsByCreature[Creature] = LostTime + LookSeconds;
                if (DicLostSecondsByCreature[Creature] >= LostSeconds)
                {
                    LetGo(Creature);
                }
            }
        }

        private void LetGo(PlayerCharacter Creature)
        {
            string Outcome = " lost the trail.";
            if (IsRunningAway(Creature))
            {
                Outcome = " got away.";
            }

            Encounter.Fight.Report(new CombatLogLine().AddCombatant(Creature).AddText(Outcome));
            Encounter.Leave(Creature);
            Creature.AI.TruceRemaining = TruceSeconds;
            DicLostSecondsByCreature.Remove(Creature);
            DicRefugeByRunaway.Remove(Creature);
            DicRunSecondsByRunaway.Remove(Creature);
            TellPlayers();
        }

        // The view of the fight goes away with the last foe: a note says why.
        private void TellPlayers()
        {
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (ActionCombat.HasPlayer(Combatant) && Encounter.Action.GetStandingFoes(Combatant).Count == 0)
                {
                    Combatant.SharedMapContex.User.Session.PracticeNote = "Nobody is after you anymore.";
                }
            }
        }

        private void FollowRunaway(PlayerCharacter Creature)
        {
            if (!IsRunningAway(Creature))
            {
                return;
            }

            DicRunSecondsByRunaway[Creature] += LookSeconds;
            RunFarther(Creature);
            PlayerCharacter NearestHostile = Encounter.Fight.NearestHostile(Creature);
            if (DicRunSecondsByRunaway[Creature] >= LongestRunSeconds && NearestHostile != null
                && ActionArc.GetDistance(Creature, NearestHostile) <= CaughtMeters * PracticeMath.UnitsPerMeter)
            {
                DicRefugeByRunaway.Remove(Creature);
                DicRunSecondsByRunaway.Remove(Creature);
                ListCornered.Add(Creature);
            }
        }

        // Nothing hides it in the open: it goes on until its foes lose sight of it.
        private void RunFarther(PlayerCharacter Runaway)
        {
            if (WorldStream.DungeonPlaces.GetPlaceOf(Runaway) != null
                || Vector3.Distance(ArenaGround.GetWorldPosition(Runaway), DicRefugeByRunaway[Runaway]) > OpenRefuge.ReachedMeters * PracticeMath.UnitsPerMeter)
            {
                return;
            }

            Vector3 Refuge;
            if (OpenRefuge.Find(Runaway, Encounter.Action.GetStandingFoes(Runaway), out Refuge))
            {
                DicRefugeByRunaway[Runaway] = Refuge;
            }
        }

        // Those who see or hear a foe themselves.
        private List<PlayerCharacter> GetInformedCreatures()
        {
            List<PlayerCharacter> ListInformedCreature = new List<PlayerCharacter>();
            foreach (PlayerCharacter Creature in Encounter.Fight.Bodies)
            {
                foreach (PlayerCharacter OtherCreature in Encounter.Fight.Bodies)
                {
                    if (Creature.CurrentHP > 0 && Encounter.Action.IsStandingFoe(Creature, OtherCreature) && Notices(Creature, OtherCreature))
                    {
                        ListInformedCreature.Add(Creature);
                        break;
                    }
                }
            }

            return ListInformedCreature;
        }

        // By itself, or by the others of its side close to it. Those who run away count for nobody, and those who are on their way to the fight or fetch others know where it is.
        private bool KnowsWhereFoesAre(PlayerCharacter Creature, List<PlayerCharacter> ListInformedCreature)
        {
            if (ListInformedCreature.Contains(Creature))
            {
                return true;
            }

            if (IsRunningAway(Creature))
            {
                return false;
            }

            if (Encounter.Action.Reinforcements.IsAnybodyOnTheWay())
            {
                return true;
            }

            foreach (PlayerCharacter InformedCreature in ListInformedCreature)
            {
                if (!IsRunningAway(InformedCreature) && Encounter.Fight.Relations.IsAlly(Creature, InformedCreature)
                    && CombatFrame.Distance(Creature, InformedCreature) <= CallMeters * PracticeMath.UnitsPerMeter)
                {
                    return true;
                }
            }

            return false;
        }

        private bool Notices(PlayerCharacter Creature, PlayerCharacter Foe)
        {
            float Distance = CombatFrame.Distance(Creature, Foe);
            if (Distance <= HeardMeters * PracticeMath.UnitsPerMeter)
            {
                return true;
            }

            float SightRange = SkyMeters * PracticeMath.UnitsPerMeter;
            if (WorldStream.DungeonPlaces.GetPlaceOf(Creature) != null)
            {
                SightRange = DungeonSight.GetRange();
            }

            if (IsTired(Creature))
            {
                SightRange = TiredSightMeters * PracticeMath.UnitsPerMeter;
            }

            return Distance <= SightRange && ApproachAI.IsInSight(Creature, Foe);
        }
    }
}
