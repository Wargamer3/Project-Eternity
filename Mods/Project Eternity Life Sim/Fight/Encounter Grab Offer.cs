using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // After a hit with an attack that grabs, as a cabled fist, its user chooses whether to spend an action to Grapple the creature with it. The check neither takes nor
    // adds to the multiple attack penalty.
    public sealed class EncounterGrabOffer : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Grabber;
        private readonly PlayerCharacter StruckCreature;
        private readonly Weapon GrabbingAttack;
        private EncounterDecision GrabDecision;

        public EncounterGrabOffer(Skirmish Fight, PlayerCharacter Grabber, PlayerCharacter StruckCreature, Weapon GrabbingAttack)
        {
            this.Fight = Fight;
            this.Grabber = Grabber;
            this.StruckCreature = StruckCreature;
            this.GrabbingAttack = GrabbingAttack;
        }

        private bool CanGrab()
        {
            return Fight.Acting == Grabber && Grabber.Combat.ActionsLeft >= 1 && Fight.AllowsOtherAction(Grabber) && StruckCreature.CurrentHP > 0
                && !StruckCreature.Combat.IsHeldBy(Grabber) && Grabber.Combat.AllowsStrike(GrabbingAttack) && AthleticsManeuverRules.IsWithinSizeLimit(Grabber, StruckCreature)
                && CombatFrame.Distance(Grabber, StruckCreature) <= OverworldEncounter.GetMeleeReachUnits(Grabber, StruckCreature, GrabbingAttack);
        }

        public override void PlayStages()
        {
            if (GrabDecision == null)
            {
                if (!CanGrab())
                {
                    IsComplete = true;
                    return;
                }

                string Prompt = "Spend 1 action to Grab " + StruckCreature.Name + " with the " + GrabbingAttack.Name + "?";
                GrabDecision = Fight.AskCombatDecision(Grabber, Prompt, "Grab", "Don't Grab");
            }

            if (!GrabDecision.Answered)
            {
                return;
            }

            if (GrabDecision.Accepted && CanGrab())
            {
                Grabber.Combat.SpendEncounterActions(1);
                StrikeDegree Degree = AthleticsManeuverRules.Grapple(Grabber, StruckCreature, GrabbingAttack, RandomHelper.Next(20) + 1, 0);
                Fight.Report(new CombatLogLine().AddCombatant(Grabber).AddText(" used ").AddAction("Grab").AddText(" on ").AddCombatant(StruckCreature).AddText(": ").AddDegree(Degree)
                    .AddText("."));
                AthleticsManeuverRules.OfferGrapple(Fight, Grabber, StruckCreature, GrabbingAttack, Degree);
            }

            IsComplete = true;
        }
    }
}
