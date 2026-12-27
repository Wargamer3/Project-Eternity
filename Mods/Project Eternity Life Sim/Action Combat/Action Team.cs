using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// How those who fight the same foe share it in an action fight: a few stand in front of it and strike, one blow after the other, and the rest wait around them. One that struck
    /// leaves its place, and steps back once others took it.
    /// </summary>
    public sealed class ActionTeam
    {
        // How many stand in front of a person. One more fits for each size its foe is larger.
        private const int FrontPlaces = 2;
        // Those who don't wait for anybody push in between the others: this many more strike together at most.
        private const int AddedStrikers = 1;
        // Two blows on the same foe aren't announced closer than this, so that each of them can be answered.
        private const double BlowGapSeconds = .3d;
        // How far from the player its companions go by themselves after a foe the player doesn't see.
        private const float CompanyMeters = 10f;
        // One that follows the player from farther than this runs as fast as it can.
        private const float LaggingMeters = 7f;

        private readonly OverworldEncounter Encounter;

        public ActionTeam(OverworldEncounter Encounter)
        {
            this.Encounter = Encounter;
        }

        public static int GetFrontPlaces(PlayerCharacter Foe)
        {
            float PersonRadius = PracticeMath.ToUnits(2.5f);
            return FrontPlaces + Math.Max(0, Convert.ToInt32(Foe.CreatureSize.GetSpaceRadiusUnits() / PersonRadius) - 1);
        }

        // True when the combatant can stand in front of the foe, or go on standing there.
        public bool HasPlace(PlayerCharacter Combatant, PlayerCharacter Foe)
        {
            int FrontCount = 0;
            foreach (PlayerCharacter OtherCreature in Encounter.Fight.Bodies)
            {
                if (SharesFoe(Combatant, OtherCreature) && Encounter.Action.GetBrain(OtherCreature).IsInFrontOf(Foe))
                {
                    FrontCount++;
                }
            }

            return FrontCount < GetFrontPlaces(Foe);
        }

        // False while as many as can strike the foe together do it, or right after another blow on it was announced.
        public bool HasOpening(PlayerCharacter Combatant, PlayerCharacter Foe)
        {
            int StrikerCount = 0;
            foreach (PlayerCharacter OtherCreature in Encounter.Fight.Bodies)
            {
                if (!SharesFoe(Combatant, OtherCreature) || !Encounter.Action.GetBrain(OtherCreature).IsStrikingAt(Foe))
                {
                    continue;
                }

                StrikerCount++;
                if (Encounter.Action.GetFighter(OtherCreature).GetAnnouncedSeconds() < BlowGapSeconds)
                {
                    return false;
                }
            }

            return StrikerCount < GetFrontPlaces(Foe) + AddedStrikers;
        }

        // How many others of its side go after the hostile. A player isn't counted.
        public int CountFoes(PlayerCharacter Combatant, PlayerCharacter Hostile)
        {
            int FoeCount = 0;
            foreach (PlayerCharacter OtherCreature in Encounter.Fight.Bodies)
            {
                if (SharesFoe(Combatant, OtherCreature) && Encounter.Action.GetBrain(OtherCreature).IsFighting(Hostile))
                {
                    FoeCount++;
                }
            }

            return FoeCount;
        }

        // True when a player on the side of the combatant struck the hostile last, or aimed at it.
        public bool IsFoeOfPlayer(PlayerCharacter Combatant, PlayerCharacter Hostile)
        {
            foreach (PlayerCharacter OtherCreature in Encounter.Fight.Bodies)
            {
                if (ActionCombat.HasPlayer(OtherCreature) && Encounter.Fight.Relations.IsAlly(OtherCreature, Combatant) && Encounter.Action.GetFighter(OtherCreature).LastFoe == Hostile)
                {
                    return true;
                }
            }

            return false;
        }

        // The player the combatant goes with: the closest one of its side on its feet. Null for one that goes with none, as a monster or a player.
        public PlayerCharacter GetPlayerToFollow(PlayerCharacter Combatant)
        {
            PlayerCharacter ClosestPlayer = null;
            if (ActionCombat.HasPlayer(Combatant))
            {
                return null;
            }

            foreach (PlayerCharacter OtherCreature in Encounter.Fight.Bodies)
            {
                if (ActionCombat.HasPlayer(OtherCreature) && OtherCreature.CurrentHP > 0 && Encounter.Fight.Relations.IsAlly(OtherCreature, Combatant)
                    && (ClosestPlayer == null || CombatFrame.Distance(Combatant, OtherCreature) < CombatFrame.Distance(Combatant, ClosestPlayer)))
                {
                    ClosestPlayer = OtherCreature;
                }
            }

            return ClosestPlayer;
        }

        // True for one that goes back to the player, or that was told to stay close to it, and is far behind.
        public bool IsCatchingUp(PlayerCharacter Combatant)
        {
            if (Combatant.Combat.Tactics.Posture != CombatTactics.Postures.Follow && Encounter.Action.GetBrain(Combatant).HasFoe())
            {
                return false;
            }

            PlayerCharacter FollowedPlayer = GetPlayerToFollow(Combatant);
            return FollowedPlayer != null && CombatFrame.Distance(Combatant, FollowedPlayer) > LaggingMeters * PracticeMath.UnitsPerMeter;
        }

        // False for a foe that is far from the player the combatant goes with, behind the walls of a dungeon: the combatant stays with the player and lets the foe come.
        public bool IsWithinCompany(PlayerCharacter Combatant, PlayerCharacter Hostile)
        {
            PlayerCharacter FollowedPlayer = GetPlayerToFollow(Combatant);
            return FollowedPlayer == null || CombatFrame.Distance(FollowedPlayer, Hostile) <= CompanyMeters * PracticeMath.UnitsPerMeter
                || !WorldStream.DungeonPlaces.IsHidden(FollowedPlayer, CombatFrame.FrameOf(Hostile), Hostile.Position);
        }

        // A player goes where it wants: nobody waits for it.
        private bool SharesFoe(PlayerCharacter Combatant, PlayerCharacter OtherCreature)
        {
            return !ActionCombat.HasPlayer(OtherCreature) && Encounter.Fight.Relations.IsAllied(OtherCreature, Combatant);
        }
    }
}
