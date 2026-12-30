namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Raise a Shield whose cost is paid.
    public sealed class EncounterShieldRaise : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter ShieldUser;

        public EncounterShieldRaise(Skirmish Fight, PlayerCharacter ShieldUser)
        {
            this.Fight = Fight;
            this.ShieldUser = ShieldUser;
        }

        public override void PlayStages()
        {
            ShieldBlock.Raise(ShieldUser);
            Fight.LastResult = "Shield raised.";
            // The arm brings up a shield it holds by itself. A shield of magic answers a raised hand.
            if (ShieldUser.Combat.RaisedShieldSpell != null)
            {
                ShieldUser.Animation.PlaySpellCast(Gesture.Get(GestureNames.RaiseHand));
            }

            IsComplete = true;
        }
    }
}
