namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The minutes of a Refocus, which give back a Focus Point, or more for some characters.
    /// </summary>
    public sealed class RefocusActivity : TimedActivity
    {
        public RefocusActivity(int Minutes)
            : base("Refocusing", Minutes / 60d)
        {
        }

        public override bool CanGoOn(PlayerCharacter Character)
        {
            return true;
        }

        public override void Complete(PlayerCharacter Character)
        {
            int Recovered = Character.Combat.Focus.Refocus();
            if (Recovered == 1)
            {
                Character.Logs.AddLog("Regained 1 Focus Point.");
            }
            else if (Recovered > 1)
            {
                Character.Logs.AddLog("Regained " + Recovered + " Focus Points.");
            }
        }
    }
}
