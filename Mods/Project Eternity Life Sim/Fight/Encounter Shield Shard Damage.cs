namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>The shards of a blocking shield hurt the attacker once its Reflex save is known.</summary>
    public sealed class EncounterShieldShardDamage : EncounterSequence
    {
        private readonly DefensiveSave ShardSave;
        private readonly PlayerCharacter Target;
        private readonly int Damage;

        public EncounterShieldShardDamage(DefensiveSave ShardSave, PlayerCharacter Target, int Damage)
        {
            this.ShardSave = ShardSave;
            this.Target = Target;
            this.Damage = Damage;
        }

        public override void PlayStages()
        {
            if (!ShardSave.HasResult())
            {
                return;
            }

            IsComplete = true;
            SavingThrowResult ShardResult = ShardSave.GetResult();
            FightRoll.ApplyHurt(Target, FightRoll.BasicAmount(Damage, ShardResult.Degree) / ShardResult.DamageDivisor);
        }
    }
}
