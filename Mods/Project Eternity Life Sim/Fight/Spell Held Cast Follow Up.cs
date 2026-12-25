using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of an action casts one of the spells it holds as part of it: the first one that harms a foe or helps an ally, whichever creature it goes to. On another result,
    // or without a creature the spell suits, the slot can be spent for nothing.
    public sealed class SpellHeldCastFollowUp : SpellFollowUp
    {
        private readonly SpellHeldCastRules Rules;

        public SpellHeldCastFollowUp(SpellHeldCastRules Rules)
        {
            this.Rules = Rules;
        }

        public override bool HarmsTarget()
        {
            foreach (string SpellPath in Rules.ListSpellPath)
            {
                if (Rules.Recipient == SpellHeldCastRules.Recipients.Target && new Spell(SpellPath).Defense != Spell.Defenses.None)
                {
                    return true;
                }
            }

            return false;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            List<EncounterSequence> ListSequence = new List<EncounterSequence>();
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            PlayerCharacter SpellUser = LastingSpell.SpellUser;
            PlayerCharacter Target = SpellCastContext.Target;
            if (Target == null)
            {
                Target = SpellUser;
            }

            bool IsLost = Rules.LostWhen.Length > 0 && LastingSpell.HasSaveResult(Target, Rules.LostWhen);
            bool IsCast = Rules.When == "Always" || LastingSpell.HasSaveResult(Target, Rules.When);
            if (!IsLost && !IsCast)
            {
                return new EncounterOrderedSequences(ListSequence);
            }

            CastableSpell HeldSpell = null;
            List<PlayerCharacter> ListRecipient = new List<PlayerCharacter>();
            if (IsCast && (!Rules.SpendsReaction || SpellUser.Combat.ReactionLeft > 0))
            {
                foreach (string SpellPath in Rules.ListSpellPath)
                {
                    CastableSpell OwnSpell = CreateHeldSpell(SpellUser, SpellPath, SpellCastContext);
                    if (OwnSpell.Part.Rank <= 0)
                    {
                        continue;
                    }

                    ListRecipient = GetRecipients(Fight, OwnSpell, Target, ListReachedCreature, SpellCastContext);
                    if (ListRecipient.Count > 0)
                    {
                        HeldSpell = OwnSpell;
                        break;
                    }
                }
            }

            if (HeldSpell == null)
            {
                LoseHeldSpell(Fight, SpellUser, SpellCastContext);
                return new EncounterOrderedSequences(ListSequence);
            }

            if (Rules.SpendsReaction)
            {
                Fight.SpendReaction(SpellUser, SpellCastContext.CastSpell.Name);
            }

            if (Rules.GivesStrikeResult)
            {
                HeldSpell.Part.HasGivenDegree = true;
                HeldSpell.Part.GivenDegree = StrikeDegree.Failure;
                if (LastingSpell.HasSaveResult(Target, "Critical"))
                {
                    HeldSpell.Part.GivenDegree = StrikeDegree.CriticalFailure;
                }
            }

            ListSequence.Add(new EncounterPartSpellCast(Fight, HeldSpell, ListRecipient, Rules.ActionsSpent));
            return new EncounterOrderedSequences(ListSequence);
        }

        private CastableSpell CreateHeldSpell(PlayerCharacter SpellUser, string SpellPath, LifeSimSpellCastContext SpellCastContext)
        {
            CastableSpell HeldSpell = new CastableSpell(SpellUser, new Spell(SpellPath));
            if (Rules.SpendsNothing)
            {
                HeldSpell.Part = new SpellCastPart(SpellCastContext.CastRank, string.Empty, Rules.LeavesOutGestures);
                return HeldSpell;
            }

            string SpentSpellPath = SpellPath;
            if (Rules.SpentSpellPath.Length > 0)
            {
                SpentSpellPath = Rules.SpentSpellPath;
            }

            int SpentRank = new CastableSpell(SpellUser, new Spell(SpentSpellPath)).GetCastRank();
            if (Rules.SpentMinimumRank > 0)
            {
                SpentRank = 0;
                PreparedSpellSlot SpentSlot = SpellUser.Combat.PreparedSlots.GetWeakestSlot(Rules.SpentMinimumRank);
                if (SpentSlot != null)
                {
                    SpentRank = SpentSlot.Rank;
                    SpentSpellPath = SpentSlot.SpellPath;
                }
            }

            HeldSpell.Part = new SpellCastPart(SpentRank, SpentSpellPath, Rules.LeavesOutGestures);
            HeldSpell.Part.SavePenalty = Rules.SavePenalty;
            return HeldSpell;
        }

        // The slot of the first spell its user can cast is spent for nothing.
        private void LoseHeldSpell(Skirmish Fight, PlayerCharacter SpellUser, LifeSimSpellCastContext SpellCastContext)
        {
            if (Rules.SpendsNothing)
            {
                return;
            }

            foreach (string SpellPath in Rules.ListSpellPath)
            {
                CastableSpell LostSpell = CreateHeldSpell(SpellUser, SpellPath, SpellCastContext);
                if (LostSpell.Part.Rank > 0)
                {
                    LostSpell.SpendCastResource(LostSpell.Part.Rank);
                    Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText("'s ").AddAction(LostSpell.CastSpell.Name).AddText(" is lost."));
                    return;
                }
            }
        }

        private List<PlayerCharacter> GetRecipients(Skirmish Fight, CastableSpell HeldSpell, PlayerCharacter Target, List<PlayerCharacter> ListReachedCreature,
            LifeSimSpellCastContext SpellCastContext)
        {
            PlayerCharacter SpellUser = HeldSpell.SpellUser;
            List<PlayerCharacter> ListRecipient = new List<PlayerCharacter>();
            switch (Rules.Recipient)
            {
                case SpellHeldCastRules.Recipients.Target:
                    if (Target.CurrentHP > 0 && HeldSpell.Suits(Fight, Target, Rules.ActionsSpent))
                    {
                        ListRecipient.Add(Target);
                    }

                    break;

                case SpellHeldCastRules.Recipients.AnotherCreature:
                    AddOtherCreature(Fight, HeldSpell, ListReachedCreature, Math.Max(SpellCastContext.RangeFeet, 5), SpellUser, ListRecipient);
                    break;

                default:
                    if (HeldSpell.Suits(Fight, SpellUser, Rules.ActionsSpent))
                    {
                        ListRecipient.Add(SpellUser);
                        if (Rules.Recipient == SpellHeldCastRules.Recipients.SpellUserAndAlly)
                        {
                            AddOtherCreature(Fight, HeldSpell, ListRecipient, 5, Target, ListRecipient);
                        }
                    }

                    break;
            }

            return ListRecipient;
        }

        // The creature the spell suits best within the distance of another one, besides those of the list: the one that misses the most Hit Points for a spell that helps,
        // the one that has the fewest left for a spell that harms.
        private void AddOtherCreature(Skirmish Fight, CastableSpell HeldSpell, List<PlayerCharacter> ListExcluded, int DistanceFeet, PlayerCharacter Center, List<PlayerCharacter> ListRecipient)
        {
            PlayerCharacter BestCreature = null;
            int BestNeed = int.MinValue;
            foreach (PlayerCharacter OtherCreature in Fight.Bodies)
            {
                bool IsWithinDistance = OtherCreature == Center || OverworldEncounter.IsWithinRange(Center, OtherCreature, DistanceFeet);
                if (OtherCreature.CurrentHP <= 0 || ListExcluded.Contains(OtherCreature) || !IsWithinDistance || !HeldSpell.Suits(Fight, OtherCreature, Rules.ActionsSpent))
                {
                    continue;
                }

                int Need = OtherCreature.MaxHP - OtherCreature.CurrentHP;
                if (Fight.Relations.IsHostile(HeldSpell.SpellUser, OtherCreature))
                {
                    Need = -OtherCreature.CurrentHP;
                }

                if (Need > BestNeed)
                {
                    BestCreature = OtherCreature;
                    BestNeed = Need;
                }
            }

            if (BestCreature != null)
            {
                ListRecipient.Add(BestCreature);
            }
        }
    }
}
