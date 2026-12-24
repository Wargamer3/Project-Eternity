namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What is left of the train, 1 when whole.
    /// </summary>
    public class TrainBattleTrain
    {
        public float Life;

        public TrainBattleTrain()
        {
            Life = 1f;
        }

        public void TakeDamage(float Damage)
        {
            Life -= Damage;
        }
    }
}
