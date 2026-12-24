using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The persistent damage a creature takes at the end of its turn, one after the other: the creatures of the fight are asked about each before the creature's
    /// resistances and once it took it, as for the damage of an attack, then one flat check of 15 or more ends them all. Persistent damage no creature inflicted,
    /// as an affliction's, asks nothing. Persistent damage added meanwhile waits for the next turn.
    /// </summary>
    public sealed class EncounterPersistentDamage : EncounterSequence
    {
        public enum Stages { StartDamage, OfferDamageReactions, PlayFollowUps }

        private readonly Skirmish Fight;
        private readonly PlayerCharacter Who;
        private readonly int Check;
        private readonly List<DamagePacket> ListPacket;
        private readonly List<EncounterSequence> ListFollowUpSequence;
        private int NextPacketIndex;
        private int NextFollowUpIndex;
        private DamagePacket ActivePacket;
        private Dictionary<string, int> DicDamageByType;
        private DamageReactions Reactions;
        private EncounterDamageReactionOffer DamageReactionOffer;
        private Stages Stage;

        public EncounterPersistentDamage(Skirmish Fight, PlayerCharacter Who)
        {
            this.Fight = Fight;
            this.Who = Who;
            Check = RandomHelper.Next(20) + 1;
            ListPacket = new List<DamagePacket>(Who.Combat.Persistent);
            ListPacket.Reverse();
            ListFollowUpSequence = new List<EncounterSequence>();
            Stage = Stages.StartDamage;
        }

        public override void PlayStages()
        {
            while (!IsComplete)
            {
                if (Stage == Stages.StartDamage)
                {
                    StartNextDamage();
                }
                else if (Stage == Stages.OfferDamageReactions)
                {
                    DamageReactionOffer.PlayStages();
                    if (!DamageReactionOffer.IsComplete)
                    {
                        return;
                    }

                    ApplyDamage();
                }
                else
                {
                    if (!Reactions.AreHurtsTaken())
                    {
                        return;
                    }

                    while (NextFollowUpIndex < ListFollowUpSequence.Count)
                    {
                        EncounterSequence FollowUpSequence = ListFollowUpSequence[NextFollowUpIndex];
                        FollowUpSequence.PlayStages();
                        if (!FollowUpSequence.IsComplete)
                        {
                            return;
                        }

                        NextFollowUpIndex++;
                    }

                    FightRoll.EndPersistentDamageOnRecovery(Who, ActivePacket, Check);
                    Stage = Stages.StartDamage;
                }
            }
        }

        private void StartNextDamage()
        {
            if (NextPacketIndex >= ListPacket.Count || Who.Combat.Dead)
            {
                IsComplete = true;
                return;
            }

            ActivePacket = ListPacket[NextPacketIndex];
            NextPacketIndex++;
            DicDamageByType = FightRoll.RollPersistentDamage(ActivePacket, 0);
            Reactions = new DamageReactions();
            ListFollowUpSequence.Clear();
            NextFollowUpIndex = 0;
            if (ActivePacket.Source == null)
            {
                ApplyDamage();
                return;
            }

            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Who);
            DamageEvent WouldTakeDamage = new DamageEvent(ActivePacket.Source, ListTarget, LifeSimDamageContext.DamageKinds.Persistent, DicDamageByType, null, GetDamageName(), Reactions);
            DamageReactionOffer = new EncounterDamageReactionOffer(Fight, EncounterDamageReactionOffer.DamageMoments.WouldTakeDamage, WouldTakeDamage);
            Stage = Stages.OfferDamageReactions;
        }

        private string GetDamageName()
        {
            return "persistent " + ActivePacket.Type.ToLowerInvariant() + " damage";
        }

        private void ApplyDamage()
        {
            int DamageTaken = FightRoll.ApplyPersistentDamage(Who, ActivePacket, DicDamageByType, Reactions, Fight);
            if (DamageTaken > 0)
            {
                Fight.LastDamage = DamageTaken;
                Fight.Report(new CombatLogLine().AddCombatant(Who).AddText(" takes ").AddNumber(DamageTaken).AddText(" " + GetDamageName() + ", ").AddNumber(Who.CurrentHP)
                    .AddText(" HP left."));
                Reactions.ReportDefenses(Fight, Who);
            }

            ListFollowUpSequence.Add(new EncounterAfterDamage(Fight, new DamageEvent(ActivePacket.Source, Who, LifeSimDamageContext.DamageKinds.Persistent, DicDamageByType, null,
                GetDamageName(), Reactions, Reactions.GetDamageTakenByType(Who), DamageTaken, new List<string>())));
            ListFollowUpSequence.AddRange(Reactions.ListFollowUpSequence);
            Stage = Stages.PlayFollowUps;
        }
    }
}
