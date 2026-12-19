namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Picks the roll whose predicted trajectory scores best, from full roll one way to full roll the other,
    /// with the turn and thrust held.
    /// </summary>
    public class BotRollPrediction
    {
        /// <summary>
        /// Gap between tested rolls, fixed in the native code rather than read from the AI constants.
        /// </summary>
        private const float RollStep = 0.25f;

        private readonly BotPredictor Predictor;
        private readonly PredictionResult BestResult;
        private readonly PredictionResult NewResult;

        public BotRollPrediction(BotPredictor Predictor)
        {
            this.Predictor = Predictor;

            BestResult = new PredictionResult();
            NewResult = new PredictionResult();
        }

        public float GetPredictedRoll(float Turn, float Thrust, float PredictionTime)
        {
            float Roll = 1f;
            BestResult.Turn = Turn;
            BestResult.Thrust = Thrust;
            BestResult.Roll = Roll;
            Predictor.Predict(BestResult, PredictionTime);

            while (Roll > -1f)
            {
                Roll -= RollStep;
                PredictRoll(Turn, Thrust, Roll, PredictionTime);
            }

            return BestResult.Roll;
        }

        private void PredictRoll(float Turn, float Thrust, float Roll, float PredictionTime)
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
    }
}
