using System;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Picks the thrust whose predicted trajectory scores best, from the most allowed down to full brake,
    /// with the turn held. A lower thrust must beat the best score by a margin. When nothing stays on the track
    /// and the ship is already fast enough, it brakes.
    /// </summary>
    public class BotThrustPrediction
    {
        /// <summary>
        /// Lowest thrust tested while reversing, so the prediction never asks for more reverse.
        /// </summary>
        private const float ReversingThrustFloor = 0.25f;

        private readonly BotPredictor Predictor;
        private readonly ShipSimulation Simulation;
        private readonly AIConstants AI;
        private readonly BotConstants Bot;
        private readonly PredictionResult BestResult;
        private readonly PredictionResult NewResult;

        public BotThrustPrediction(BotPredictor Predictor, ShipSimulation Simulation, AIConstants AI, BotConstants Bot)
        {
            this.Predictor = Predictor;
            this.Simulation = Simulation;
            this.AI = AI;
            this.Bot = Bot;

            BestResult = new PredictionResult();
            NewResult = new PredictionResult();
        }

        public float GetPredictedThrust(float Turn, float Roll, float PredictionTime, float Speed, float DesiredSpeed)
        {
            float Thrust = GetThrustCap();
            BestResult.Turn = Turn;
            BestResult.Thrust = Thrust;
            BestResult.Roll = Roll;
            Predictor.Predict(BestResult, PredictionTime);

            float ThrustFloor = -1f;
            if (Simulation.IsReversing)
            {
                ThrustFloor = ReversingThrustFloor;
            }

            do
            {
                Thrust -= AI.PredictionInputStep;
                PredictThrust(Turn, Thrust, Roll, PredictionTime);
            }
            while (Thrust > ThrustFloor);

            if (!BestResult.IsOnTrack && Speed >= DesiredSpeed)
            {
                return -1f;
            }

            return BestResult.Thrust;
        }

        /// <summary>
        /// The bot's thrust limit, rounded down to a tested step.
        /// </summary>
        private float GetThrustCap()
        {
            float ThrustCap = MathF.Min(1f, Bot.ThrustMax);
            float Remainder = ThrustCap % AI.PredictionInputStep;
            if (Remainder < 0f)
            {
                Remainder += AI.PredictionInputStep;
            }

            return ThrustCap - Remainder;
        }

        private void PredictThrust(float Turn, float Thrust, float Roll, float PredictionTime)
        {
            NewResult.Turn = Turn;
            NewResult.Thrust = Thrust;
            NewResult.Roll = Roll;
            Predictor.Predict(NewResult, PredictionTime);

            if (NewResult.IsBetterThan(BestResult) && NewResult.EvaluationScore > BestResult.EvaluationScore + AI.LowerThrustScoreMargin)
            {
                BestResult.CopyFrom(NewResult);
            }
        }
    }
}
