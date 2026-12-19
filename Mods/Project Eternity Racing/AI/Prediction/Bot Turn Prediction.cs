using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Picks the turn whose predicted trajectory scores best, from full lock one way to full lock the other,
    /// with the thrust and roll held. When none stays on the track, full lock into the coming turn gets one more chance.
    /// </summary>
    public class BotTurnPrediction
    {
        /// <summary>
        /// Thrust tested when the bot is coasting, so the prediction still moves.
        /// </summary>
        private const float CoastingThrust = 0.25f;

        private readonly BotPredictor Predictor;
        private readonly BotPath Path;
        private readonly AIConstants AI;
        private readonly PredictionResult BestResult;
        private readonly PredictionResult NewResult;

        public BotTurnPrediction(BotPredictor Predictor, BotPath Path, AIConstants AI)
        {
            this.Predictor = Predictor;
            this.Path = Path;
            this.AI = AI;

            BestResult = new PredictionResult();
            NewResult = new PredictionResult();
        }

        public float GetPredictedTurn(float Roll, float Thrust, float PredictionTime)
        {
            float HeldThrust = Thrust;
            if (HeldThrust == 0f)
            {
                HeldThrust = CoastingThrust;
            }

            float Turn = 1f;
            BestResult.Turn = Turn;
            BestResult.Thrust = HeldThrust;
            BestResult.Roll = Roll;
            Predictor.Predict(BestResult, PredictionTime);

            while (Turn > -1f)
            {
                Turn -= AI.PredictionInputStep;
                PredictTurn(Turn, HeldThrust, Roll, PredictionTime);
            }

            if (!BestResult.IsOnTrack && Path.CurrentSegmentIndex + 1 < Path.ListPathSegment.Count)
            {
                PredictTurn(GetFullLockIntoTurn(), HeldThrust, Roll, PredictionTime);
            }

            return BestResult.Turn;
        }

        private void PredictTurn(float Turn, float Thrust, float Roll, float PredictionTime)
        {
            NewResult.Turn = Turn;
            NewResult.Thrust = Thrust;
            NewResult.Roll = Roll;
            Predictor.Predict(NewResult, PredictionTime);

            if (NewResult.IsBetterThan(BestResult))
            {
                BestResult.CopyFrom(NewResult);
            }
        }

        /// <summary>
        /// A positive turn steers toward the Perpendicular side.
        /// </summary>
        private float GetFullLockIntoTurn()
        {
            TrackSegment NextSegment = Path.ListPathSegment[Path.CurrentSegmentIndex + 1];

            if (Vector3.Dot(Path.CurrentSegment.Perpendicular, NextSegment.Direction) > 0f)
            {
                return 1f;
            }

            return -1f;
        }
    }
}
