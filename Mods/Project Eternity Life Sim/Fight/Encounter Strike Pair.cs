using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Two Strikes made as one action, each at its own contact. Whoever times the contacts, the animation of the pair or EncounterStrikePairContacts, starts a contact
    /// then plays the stages until that contact is played. A first hit waits for the second Strike when both are made against the same target: two hits combine their damage.
    /// </summary>
    public sealed class EncounterStrikePair : EncounterSequence
    {
        public enum Stages { BeforeFirstContact, RollFirstStrike, ApplyFirstStrike, BeforeSecondContact, RollSecondStrike, ApplyPairedHits, PlayPairedFollowUps, ApplyLoneFirstHit, ApplySecondStrike,
            AfterSecondContact }

        private readonly Skirmish Fight;
        private readonly PlayerCharacter Attacker;
        private readonly PlayerCharacter FirstTarget;
        private readonly PlayerCharacter SecondTarget;
        private readonly Weapon Attack;
        private readonly string Activity;
        private readonly string StrikePairPath;
        private readonly int FirstNatural;
        private readonly int SecondNatural;
        private readonly int FirstDieFace;
        private readonly int SecondDieFace;
        private readonly bool FirstLethal;
        private readonly bool SecondLethal;
        private readonly StrikeAugmentation FirstAugmentation;
        private readonly StrikeAugmentation SecondAugmentation;
        private readonly SpellResistanceBypass ResistanceBypass;
        private Stages Stage;
        private StrikeContext FirstStrike;
        private StrikeContext SecondStrike;
        private EncounterStrikeRolls FirstStrikeRolls;
        private EncounterStrikeRolls SecondStrikeRolls;
        private EncounterStrikeDamage FirstStrikeDamage;
        private EncounterStrikeDamage SecondStrikeDamage;
        // The first hit whose damage waits for the second Strike.
        private StrikeContext PendingFirstHit;
        // The reactions to the damage of two hits on the same target, combined, and the offer that asks about it.
        private DamageReactions PairedDamageReactions;
        private EncounterDamageReactionOffer PairedDamageOffer;
        private Dictionary<string, int> DicPairedDamageByType;
        // What follows the paired hits: the reactions to the damage taken (EncounterAfterDamage), then what the reactions to their damage do.
        private readonly List<EncounterSequence> ListPairedFollowUpSequence;
        private int NextPairedFollowUpIndex;
        private int FirstDamage;
        private int SecondDamage;

        // Set once the first contact is played. IsComplete says the same for the second contact.
        public bool FirstContactPlayed;
        public bool FirstHit;
        public bool SecondHit;

        public EncounterStrikePair(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter FirstTarget, PlayerCharacter SecondTarget, Weapon Attack,
            int FirstNatural, int SecondNatural, int FirstDieFace, int SecondDieFace, string Activity, bool FirstLethal, bool SecondLethal,
            StrikeAugmentation FirstAugmentation, StrikeAugmentation SecondAugmentation, string StrikePairPath, SpellResistanceBypass ResistanceBypass)
        {
            this.Fight = Fight;
            this.Attacker = Attacker;
            this.FirstTarget = FirstTarget;
            this.SecondTarget = SecondTarget;
            this.Attack = Attack;
            this.FirstNatural = FirstNatural;
            this.SecondNatural = SecondNatural;
            this.FirstDieFace = FirstDieFace;
            this.SecondDieFace = SecondDieFace;
            this.FirstLethal = FirstLethal;
            this.SecondLethal = SecondLethal;
            this.FirstAugmentation = FirstAugmentation;
            this.SecondAugmentation = SecondAugmentation;
            this.ResistanceBypass = ResistanceBypass;
            this.Activity = Activity;
            this.StrikePairPath = StrikePairPath;
            ListPairedFollowUpSequence = new List<EncounterSequence>();
            Stage = Stages.BeforeFirstContact;
        }

        public void StartFirstContact()
        {
            Fight.ActivateStrikePairStart(Attacker, FirstTarget, StrikePairPath);
            FirstStrike = Fight.Strikes.PreparePairedStrike(Attacker, FirstTarget, Attack, FirstNatural, FirstDieFace, Activity, FirstLethal, FirstAugmentation, ResistanceBypass);
            if (FirstStrike == null)
            {
                EndFirstContact();
                return;
            }

            FirstStrikeRolls = new EncounterStrikeRolls(Fight, FirstStrike);
            Stage = Stages.RollFirstStrike;
            PlayStages();
        }

        public void StartSecondContact()
        {
            SecondStrike = Fight.Strikes.PreparePairedStrike(Attacker, SecondTarget, Attack, SecondNatural, SecondDieFace, Activity, SecondLethal, SecondAugmentation, ResistanceBypass);
            if (SecondStrike == null)
            {
                StartLoneFirstHit();
                PlayStages();
                return;
            }

            SecondStrikeRolls = new EncounterStrikeRolls(Fight, SecondStrike);
            Stage = Stages.RollSecondStrike;
            PlayStages();
        }

        public override void PlayStages()
        {
            if (Stage == Stages.RollFirstStrike)
            {
                FirstStrikeRolls.PlayStages();
                if (!FirstStrikeRolls.IsComplete)
                {
                    return;
                }

                KeepFirstStrike();
            }

            if (Stage == Stages.ApplyFirstStrike)
            {
                FirstStrikeDamage.PlayStages();
                if (!FirstStrikeDamage.IsComplete)
                {
                    return;
                }

                FirstDamage = FirstStrikeDamage.DamageDealt;
                EndFirstContact();
            }

            if (Stage == Stages.RollSecondStrike)
            {
                SecondStrikeRolls.PlayStages();
                if (!SecondStrikeRolls.IsComplete)
                {
                    return;
                }

                ApplyStrikesAfterSecondRoll();
            }

            if (Stage == Stages.ApplyPairedHits)
            {
                PairedDamageOffer.PlayStages();
                if (!PairedDamageOffer.IsComplete)
                {
                    return;
                }

                Fight.Strikes.ApplyPairedHits(PendingFirstHit, SecondStrike, PairedDamageReactions, out FirstDamage, out SecondDamage);
                if (FirstDamage + SecondDamage > 0)
                {
                    List<string> ListInflictedPersistentType = FightRoll.GetStrikePersistentTypes(PendingFirstHit.Roll);
                    ListInflictedPersistentType.AddRange(FightRoll.GetStrikePersistentTypes(SecondStrike.Roll));
                    ListPairedFollowUpSequence.Add(new EncounterAfterDamage(Fight, new DamageEvent(Attacker, SecondTarget, LifeSimDamageContext.DamageKinds.Strike, DicPairedDamageByType,
                        PendingFirstHit.Roll, Attack.Name, PairedDamageReactions, PairedDamageReactions.GetDamageTakenByType(SecondTarget), FirstDamage + SecondDamage,
                        ListInflictedPersistentType)));
                }

                ListPairedFollowUpSequence.AddRange(PairedDamageReactions.ListFollowUpSequence);
                PendingFirstHit = null;
                Stage = Stages.PlayPairedFollowUps;
            }

            if (Stage == Stages.PlayPairedFollowUps)
            {
                if (!PairedDamageReactions.AreHurtsTaken())
                {
                    return;
                }

                while (NextPairedFollowUpIndex < ListPairedFollowUpSequence.Count)
                {
                    EncounterSequence FollowUpSequence = ListPairedFollowUpSequence[NextPairedFollowUpIndex];
                    FollowUpSequence.PlayStages();
                    if (!FollowUpSequence.IsComplete)
                    {
                        return;
                    }

                    NextPairedFollowUpIndex++;
                }

                EndSecondContact();
            }

            if (Stage == Stages.ApplyLoneFirstHit)
            {
                if (PendingFirstHit != null)
                {
                    FirstStrikeDamage.PlayStages();
                    if (!FirstStrikeDamage.IsComplete)
                    {
                        return;
                    }

                    FirstDamage = FirstStrikeDamage.DamageDealt;
                    PendingFirstHit = null;
                }

                if (SecondStrike == null || SecondStrikeRolls.IsStrikeLost)
                {
                    EndSecondContact();
                    return;
                }

                SecondStrikeDamage = new EncounterStrikeDamage(Fight, SecondStrike);
                Stage = Stages.ApplySecondStrike;
            }

            if (Stage == Stages.ApplySecondStrike)
            {
                SecondStrikeDamage.PlayStages();
                if (!SecondStrikeDamage.IsComplete)
                {
                    return;
                }

                SecondDamage = SecondStrikeDamage.DamageDealt;
                EndSecondContact();
            }
        }

        /// <summary>Applies a first hit that was still waiting for the second Strike, when the pair ends before its second contact.</summary>
        public void EndBeforeSecondContact()
        {
            if (PendingFirstHit != null)
            {
                Fight.LastDamage = Fight.Strikes.ApplyWithResistance(PendingFirstHit, new DamageReactions());
                PendingFirstHit = null;
            }
        }

        private void KeepFirstStrike()
        {
            if (FirstStrikeRolls.IsStrikeLost)
            {
                EndFirstContact();
                return;
            }

            FirstHit = FirstStrike.Roll.Hit;
            if (FirstHit && FirstTarget == SecondTarget)
            {
                Strike.AdvanceStrike(FirstStrike);
                PendingFirstHit = FirstStrike;
                EndFirstContact();
            }
            else
            {
                FirstStrikeDamage = new EncounterStrikeDamage(Fight, FirstStrike);
                Stage = Stages.ApplyFirstStrike;
            }
        }

        private void EndFirstContact()
        {
            FirstContactPlayed = true;
            Stage = Stages.BeforeSecondContact;
        }

        private void ApplyStrikesAfterSecondRoll()
        {
            if (SecondStrikeRolls.IsStrikeLost)
            {
                StartLoneFirstHit();
                return;
            }

            SecondHit = SecondStrike.Roll.Hit;
            if (PendingFirstHit != null && SecondHit)
            {
                // The creatures of the fight are asked about the damage of both hits, combined, then it is applied.
                List<StrikeContext> ListPair = new List<StrikeContext>();
                ListPair.Add(PendingFirstHit);
                ListPair.Add(SecondStrike);
                List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
                ListTarget.Add(SecondTarget);
                PairedDamageReactions = new DamageReactions();
                DicPairedDamageByType = Fight.Strikes.GetCombinedDamageByType(SecondTarget, ListPair);
                DamageEvent WouldTakeDamage = new DamageEvent(Attacker, ListTarget, LifeSimDamageContext.DamageKinds.Strike, DicPairedDamageByType, PendingFirstHit.Roll, Attack.Name,
                    PairedDamageReactions);
                PairedDamageOffer = new EncounterDamageReactionOffer(Fight, EncounterDamageReactionOffer.DamageMoments.WouldTakeDamage, WouldTakeDamage);
                Stage = Stages.ApplyPairedHits;
            }
            else
            {
                StartLoneFirstHit();
            }
        }

        // A first hit that waited for the second Strike deals its damage alone, as that Strike doesn't hit with it.
        private void StartLoneFirstHit()
        {
            if (PendingFirstHit != null)
            {
                FirstStrikeDamage = new EncounterStrikeDamage(Fight, PendingFirstHit);
            }

            Stage = Stages.ApplyLoneFirstHit;
        }

        private void EndSecondContact()
        {
            Fight.LastDamage = FirstDamage + SecondDamage;
            int HitDamage = 0;
            int HitCount = 0;
            bool HasCriticalHit = false;
            if (FirstHit)
            {
                HitDamage += FirstDamage;
                HitCount++;
                HasCriticalHit = FirstStrike.Roll.Critical;
            }

            if (SecondHit)
            {
                HitDamage += SecondDamage;
                HitCount++;
                HasCriticalHit |= SecondStrike.Roll.Critical;
            }

            Fight.ActivateStrikePairSkills(Attacker, FirstTarget, SecondTarget, HitDamage, HitCount, HasCriticalHit, StrikePairPath, Attack);

            Stage = Stages.AfterSecondContact;
            IsComplete = true;
        }
    }
}
