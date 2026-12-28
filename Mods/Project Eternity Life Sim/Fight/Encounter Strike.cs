namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>One prepared Strike played one stage at a time. It stops while the target has a question to answer and goes on once the answer is written.
    /// A Strike timed to its swing deals its damage once the swing reaches the target.</summary>
    public sealed class EncounterStrike : EncounterSequence
    {
        public enum Stages { RollStrike, WaitForContact, ApplyDamage }

        public readonly StrikeContext Context;
        private readonly Skirmish Fight;
        private readonly bool TargetReactsToHit;
        // A Strike made as part of another action or as a reaction starts the motion of its attacker once it is rolled.
        private readonly bool SwingsOnceRolled;
        // The moment the swing reaches the target. Null for a Strike that deals its damage as soon as it is rolled.
        private StrikeContact Contact;
        private readonly EncounterStrikeRolls StrikeRolls;
        private Stages Stage;
        private EncounterStrikeDamage StrikeDamage;

        // The damage the Strike dealt. 0 until the damage stage is played.
        public int DamageDealt;

        // The attacker swings once the Strike is rolled, and the target reacts to a hit.
        public EncounterStrike(Skirmish Fight, StrikeContext Context)
            : this(Fight, Context, true, null)
        {
            SwingsOnceRolled = true;
        }

        public EncounterStrike(Skirmish Fight, StrikeContext Context, bool TargetReactsToHit, StrikeContact Contact)
        {
            this.Fight = Fight;
            this.Context = Context;
            this.TargetReactsToHit = TargetReactsToHit;
            this.Contact = Contact;
            StrikeRolls = new EncounterStrikeRolls(Fight, Context);
            Stage = Stages.RollStrike;
        }

        // True once the Strike was lost to a flat check or a reaction: it has no degree.
        public bool IsLost()
        {
            return StrikeRolls.IsStrikeLost;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.RollStrike)
            {
                StrikeRolls.PlayStages();
                if (!StrikeRolls.IsComplete)
                {
                    return;
                }

                if (SwingsOnceRolled)
                {
                    StartSwing();
                }

                if (Context.ThrownWeapon != null)
                {
                    Context.ThrownWeapon.Rebounds = Context.Roll.WeaponRebounds;
                }

                // A thrown weapon still flies when the Strike is lost to a flat check.
                if (StrikeRolls.IsStrikeLost && Context.ThrownWeapon == null)
                {
                    IsComplete = true;
                    return;
                }

                Stage = Stages.WaitForContact;
            }

            if (Stage == Stages.WaitForContact)
            {
                if (Contact != null && !Contact.IsReached())
                {
                    return;
                }

                if (StrikeRolls.IsStrikeLost || IsBlowLost())
                {
                    LandThrownWeapon();
                    IsComplete = true;
                    return;
                }

                StrikeDamage = new EncounterStrikeDamage(Fight, Context);
                Stage = Stages.ApplyDamage;
            }

            StrikeDamage.PlayStages();
            DamageDealt = StrikeDamage.DamageDealt;
            if (StrikeDamage.IsComplete)
            {
                if (Context.Roll.Hit)
                {
                    BlowEffects.ShowHit(Context);
                }

                if (TargetReactsToHit && Context.Roll.Hit)
                {
                    Context.Target.Animation.ReactToCombatHit();
                }

                LandThrownWeapon();
                IsComplete = true;
            }
        }

        // The blow that was on its way reaches nobody (OverworldEncounter.GetLostBlowReason): the Strike ends there.
        private bool IsBlowLost()
        {
            OverworldEncounter Encounter = Context.Attacker.Combat.CombatEncounter;
            if (Contact == null || Encounter == null)
            {
                return false;
            }

            string LostBlowReason = Encounter.GetLostBlowReason(Context.Attacker, Context.Target, Context.Attack, Context.Ranged, Context.Distance);
            if (LostBlowReason.Length == 0)
            {
                return false;
            }

            StrikeRolls.IsStrikeLost = true;
            Fight.Strikes.LoseBlow(Context, LostBlowReason);
            return true;
        }

        private void LandThrownWeapon()
        {
            if (Context.ThrownWeapon != null && !Context.SharesProjectile)
            {
                Context.Attacker.Combat.CombatEncounter.LandThrownWeapon(Context.ThrownWeapon, Context.Target, !StrikeRolls.IsStrikeLost && Context.Roll.Hit);
            }
        }

        private void StartSwing()
        {
            OverworldEncounter Encounter = Context.Attacker.Combat.CombatEncounter;
            if (Encounter != null)
            {
                Contact = Encounter.StartStrikeMotion(Context, !StrikeRolls.IsStrikeLost && Context.Roll.Hit);
            }
        }
    }
}
