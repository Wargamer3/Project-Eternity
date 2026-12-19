namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>Applies the damage of a rolled Strike, then plays the reaction the target used against it when the Strike missed.</summary>
    public sealed class EncounterStrikeDamage : EncounterSequence
    {
        public enum Stages { ApplyDamage, PlayMissReaction }

        private readonly Skirmish Fight;
        private readonly StrikeContext Context;
        private Stages Stage;
        private EncounterMissReaction MissReaction;

        // The damage the Strike dealt. 0 until the damage stage is played.
        public int DamageDealt;

        public EncounterStrikeDamage(Skirmish Fight, StrikeContext Context)
        {
            this.Fight = Fight;
            this.Context = Context;
            Stage = Stages.ApplyDamage;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.ApplyDamage)
            {
                DamageDealt = Fight.Strikes.ApplyWithResistance(Context);
                if (!Context.Roll.Hit && Context.DefenseReaction != null)
                {
                    MissReaction = new EncounterMissReaction(Fight, Context.DefenseReaction, Context.Target, Context.Attacker);
                }

                Stage = Stages.PlayMissReaction;
            }

            if (MissReaction != null)
            {
                MissReaction.PlayStages();
            }

            if (MissReaction == null || MissReaction.IsComplete)
            {
                IsComplete = true;
            }
        }
    }
}
