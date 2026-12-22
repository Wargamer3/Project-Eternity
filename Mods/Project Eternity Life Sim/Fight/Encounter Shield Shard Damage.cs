namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The shards of a blocking shield hurt the attacker once its Reflex save is known, or the creature a reaction put in its place, and each creature that shares
    /// its outcome.
    /// </summary>
    public sealed class EncounterShieldShardDamage : EncounterSequence
    {
        private readonly DefensiveSave ShardSave;
        private readonly int Damage;

        public EncounterShieldShardDamage(DefensiveSave ShardSave, int Damage)
        {
            this.ShardSave = ShardSave;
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
            int ShardDamage = FightRoll.BasicAmount(Damage, ShardResult.Degree) / ShardResult.DamageDivisor;
            FightRoll.Hurt(ShardSave.GetAffectedCreature(), ShardDamage, false, null);
            foreach (PlayerCharacter SharingCreature in ShardSave.GetSharingCreatures())
            {
                FightRoll.Hurt(SharingCreature, ShardDamage, false, null);
            }
        }
    }
}
