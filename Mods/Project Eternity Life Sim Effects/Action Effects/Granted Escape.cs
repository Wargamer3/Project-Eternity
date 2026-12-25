using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature uses its reaction to Escape, as an ally a spell frees: it is asked about each thing that holds it until it accepts one, then makes the motion and the roll,
    /// with its best modifier. Outside its turn it has no multiple attack penalty and the attempt doesn't count for it. A critical success lets it Stride 5 feet.
    /// </summary>
    public sealed class GrantedEscape : EncounterSequence
    {
        public enum Stages { Offer, WaitForAnswer, WaitForContact, WaitForStride }

        private const string ActionName = "Escape";
        private const int CriticalStrideFeet = 5;

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Creature;
        // The creature that lends its modifiers for the skills named.
        private readonly PlayerCharacter Helper;
        private readonly string HelperSkillNames;
        private readonly string CooldownKey;
        // The creature spends no reaction for it, as one a champion frees.
        private readonly bool IsFreeAction;
        private readonly List<PlayerCharacter> ListObstacle;
        private int ObstacleIndex;
        private EncounterDecision Decision;
        private StrikeContact Contact;
        private EncounterGrantedMoves CriticalStride;
        private Stages Stage;

        public GrantedEscape(OverworldEncounter Encounter, PlayerCharacter Creature, PlayerCharacter Helper, string HelperSkillNames, string CooldownKey, bool IsFreeAction)
        {
            this.Encounter = Encounter;
            this.Creature = Creature;
            this.Helper = Helper;
            this.HelperSkillNames = HelperSkillNames;
            this.CooldownKey = CooldownKey;
            this.IsFreeAction = IsFreeAction;
            ListObstacle = EscapeRules.GetObstacles(Encounter.Fight, Creature);
            Stage = Stages.Offer;
        }

        public override void PlayStages()
        {
            while (!IsComplete)
            {
                if (Stage == Stages.Offer)
                {
                    OfferEscape();
                }
                else if (Stage == Stages.WaitForAnswer)
                {
                    if (!Decision.Answered)
                    {
                        return;
                    }

                    FollowAnswer();
                }
                else if (Stage == Stages.WaitForContact)
                {
                    if (!Contact.IsReached())
                    {
                        return;
                    }

                    MakeCheck();
                }
                else
                {
                    CriticalStride.PlayStages();
                    if (!CriticalStride.IsComplete)
                    {
                        return;
                    }

                    IsComplete = true;
                }
            }
        }

        private void OfferEscape()
        {
            if (ObstacleIndex >= ListObstacle.Count || Creature.CurrentHP <= 0 || Creature.Combat.HasEncounterCooldown(CooldownKey))
            {
                IsComplete = true;
                return;
            }

            if (!IsFreeAction && !Encounter.Fight.HasReaction(Creature, ActionName))
            {
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(Creature).AddText(" has no reaction left to ").AddAction(ActionName).AddText("."));
                IsComplete = true;
                return;
            }

            string Cost = "a reaction";
            if (IsFreeAction)
            {
                Cost = "a free action";
            }

            string Prompt = Creature.Name + " can use " + Cost + " to Escape from " + EscapeRules.GetObstacleName(Creature, ListObstacle[ObstacleIndex]) + ".";
            Decision = Encounter.Fight.AskCombatDecision(Creature, Prompt, ActionName, "Decline");
            Stage = Stages.WaitForAnswer;
        }

        private void FollowAnswer()
        {
            if (!Decision.Accepted)
            {
                ObstacleIndex++;
                Stage = Stages.Offer;
            }
            else if (IsFreeAction || Encounter.Fight.SpendReaction(Creature, ActionName))
            {
                Contact = Encounter.StartManeuverMotion(Creature, ManeuverMotion.Escape, ListObstacle[ObstacleIndex]);
                Stage = Stages.WaitForContact;
            }
            else
            {
                IsComplete = true;
            }
        }

        private void MakeCheck()
        {
            PlayerCharacter Obstacle = ListObstacle[ObstacleIndex];
            int Penalty = 0;
            if (Encounter.Fight.Acting == Creature)
            {
                Penalty = PracticeMath.MapPenalty(Creature.Combat.StrikesThisTurn);
                Creature.Combat.StrikesThisTurn++;
            }

            EscapeCheck Check = EscapeCheck.GetBest(Creature, Helper, HelperSkillNames);
            StrikeDegree Degree = EscapeRules.Escape(Encounter.Fight, Creature, Obstacle, Check, RandomHelper.Next(20) + 1, Penalty, CooldownKey);
            Encounter.FollowManeuverResult(Creature, ManeuverMotion.Escape, Obstacle);
            if (Degree != StrikeDegree.CriticalSuccess)
            {
                IsComplete = true;
                return;
            }

            GrantedMoveRules StrideRules = new GrantedMoveRules();
            StrideRules.AllowedMoves = GrantedMoveRules.Moves.Stride;
            StrideRules.Distance = GrantedMoveRules.Distances.Feet;
            StrideRules.DistanceFeet = CriticalStrideFeet;
            List<GrantedMove> ListMove = new List<GrantedMove>();
            ListMove.Add(new GrantedMove(Creature, null, ActionName, StrideRules));
            CriticalStride = new EncounterGrantedMoves(Encounter, ListMove);
            Stage = Stages.WaitForStride;
        }
    }
}
