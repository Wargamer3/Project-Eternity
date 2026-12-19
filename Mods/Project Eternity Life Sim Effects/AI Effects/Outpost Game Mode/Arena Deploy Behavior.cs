using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Spends the team's points on a deployable while the team has fewer than MaximumTeamDeployables standing: the bot walks
    // in front of the nearest outpost its team holds, or of its base, and puts it there facing the enemy base.
    public class ArenaDeployBehavior : LifeSimBehavior
    {
        const int DeployWeight = 3;
        // The bots stop buying here, so their team still earns its way to the win.
        const int MaximumTeamDeployables = 4;
        const float SpotMeters = 4f;

        public ArenaDeployBehavior()
            : base("Arena Deploy", "Arena Deploy")
        {
        }

        public override AIBehavior Copy()
        {
            ArenaDeployBehavior Clone = new ArenaDeployBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            ArenaDeployable Deployable = GetDeployableAI(Map);
            if (Deployable == null)
            {
                return new List<AutomatedAction>();
            }

            ArenaMatch Match = Map.Arena.Match;
            ArenaFighter Bot = Match.Fight.GetFighter(Params.Owner);
            Vector2 Spot = ArenaBotAI.GetDeploySpotAI(Match, Bot, SpotMeters * PracticeMath.UnitsPerMeter);
            Vector2 Facing = ArenaBotAI.GetEnemyBaseDirectionAI(Match, Match.GetTeam(Bot.Team), Spot);
            Vector3 Feet;
            MapInfo Chunk = ArenaGround.GetChunkAt(Spot, out Feet);
            List<AutomatedAction> ListSteps = LifePlan.GoTo(Params.Owner, Chunk, Feet);
            ListSteps.Add(new ArenaPlaceDeployableStep(Params.Owner, Match, Bot, Deployable, Facing));
            return StanceSequence.Splice(Params.Owner.Movement.CurrentPose, ListSteps);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (!MatchRole.Accepts(Params.Owner, BehaviorName) || GetDeployableAI(Map) == null)
            {
                EligibilityWeight = 0;
            }
            else
            {
                EligibilityWeight = DeployWeight;
            }
        }

        // The deployable to buy now, or null when the bot is not fighting, its team has enough standing or it can pay for none.
        private ArenaDeployable GetDeployableAI(NavMapGameManager Map)
        {
            ArenaFighter Bot = ArenaBotAI.GetBotAI(Map, Params.Owner);
            if (Bot == null)
            {
                return null;
            }

            ArenaTeam BotTeam = Map.Arena.Match.GetTeam(Bot.Team);
            if (BotTeam == null || Map.Arena.Match.Deployments.CountPlacedBy(BotTeam) >= MaximumTeamDeployables)
            {
                return null;
            }

            return ArenaBotAI.GetDeployableAI(Map.Arena, BotTeam);
        }
    }
}
