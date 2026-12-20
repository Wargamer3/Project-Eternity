using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A spell that affects every creature of an area, or several creatures it targets. The damage is rolled once and each creature rolls its own save against it,
    /// one after the other; once a creature's save has its result, the creatures of the fight are asked about the damage it would take. The reactions used against
    /// the spell's damage hold for every creature it damages, as one that protects several of them. A target without an area needs the flat check against its
    /// concealment.
    /// </summary>
    public sealed class EncounterSpellAreaSaves : EncounterSequence
    {
        public enum Stages { StartSave, WaitForSave, OfferDamageReactions, PlayFollowUps }

        private readonly Skirmish Fight;
        private readonly PlayerCharacter SpellUser;
        private readonly string SpellName;
        private readonly StrikeRoll Roll;
        private readonly SpellDamageArea DamageArea;
        private readonly Dictionary<string, int> DicDamageByType;
        private readonly List<PlayerCharacter> ListAreaTarget;
        private Stages Stage;
        private int Natural;
        private int NextTargetIndex;
        private PlayerCharacter SaveTarget;
        private DefensiveSave SpellSave;
        private int TotalDamage;
        private readonly DamageReactions Reactions;
        private Dictionary<string, int> DicSavedDamage;
        private EncounterDamageReactionOffer DamageReactionOffer;
        private int NextFollowUpIndex;

        public EncounterSpellAreaSaves(Skirmish Fight, PlayerCharacter SpellUser, string SpellName, StrikeRoll Roll, SpellDamageArea DamageArea,
            Dictionary<string, int> DicDamageByType, List<PlayerCharacter> ListAreaTarget, int Natural)
        {
            this.Fight = Fight;
            this.SpellUser = SpellUser;
            this.SpellName = SpellName;
            this.Roll = Roll;
            this.DamageArea = DamageArea;
            this.DicDamageByType = DicDamageByType;
            this.ListAreaTarget = ListAreaTarget;
            this.Natural = Natural;
            Reactions = new DamageReactions();
            Stage = Stages.StartSave;
        }

        public override void PlayStages()
        {
            while (Stage != Stages.PlayFollowUps)
            {
                if (Stage == Stages.StartSave)
                {
                    StartNextSave();
                }

                if (Stage == Stages.WaitForSave)
                {
                    if (!SpellSave.HasResult())
                    {
                        return;
                    }

                    StartDamageReactions();
                }

                if (Stage == Stages.OfferDamageReactions)
                {
                    DamageReactionOffer.PlayStages();
                    if (!DamageReactionOffer.IsComplete)
                    {
                        return;
                    }

                    TotalDamage += Fight.Spells.ApplyAreaSpellSave(SpellUser, SaveTarget, Roll, SpellSave.GetResult(), DicSavedDamage, DamageArea, Reactions);
                    Stage = Stages.StartSave;
                }
            }

            while (NextFollowUpIndex < Reactions.ListFollowUpSequence.Count)
            {
                EncounterSequence FollowUpSequence = Reactions.ListFollowUpSequence[NextFollowUpIndex];
                FollowUpSequence.PlayStages();
                if (!FollowUpSequence.IsComplete)
                {
                    return;
                }

                NextFollowUpIndex++;
            }

            Fight.LastDamage = TotalDamage;
            IsComplete = true;
        }

        // The creatures of the fight are asked about the damage the creature would take, the creature first among those the spell threatens.
        private void StartDamageReactions()
        {
            DicSavedDamage = Fight.Spells.GetSavedDamageByType(SaveTarget, Roll, SpellSave.GetResult(), DicDamageByType);
            List<PlayerCharacter> ListThreatenedCreature = new List<PlayerCharacter>();
            ListThreatenedCreature.Add(SaveTarget);
            foreach (PlayerCharacter AreaTarget in ListAreaTarget)
            {
                if (AreaTarget != SaveTarget)
                {
                    ListThreatenedCreature.Add(AreaTarget);
                }
            }

            DamageReactionOffer = new EncounterDamageReactionOffer(Fight, SpellUser, ListThreatenedCreature, DicSavedDamage, Roll, SpellName, Reactions);
            Stage = Stages.OfferDamageReactions;
        }

        private void StartNextSave()
        {
            if (NextTargetIndex == 0)
            {
                // The cast first, each target's save under it.
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" cast ").AddAction(SpellName).AddText("."));
            }
            if (NextTargetIndex >= ListAreaTarget.Count)
            {
                Stage = Stages.PlayFollowUps;
                return;
            }

            SaveTarget = ListAreaTarget[NextTargetIndex];
            NextTargetIndex++;
            if (DamageArea == null && SaveTarget != SpellUser && FightRoll.FailsFlatCheck(Fight, SpellUser, SaveTarget))
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" cast a spell at ").AddCombatant(SaveTarget).AddText(": ").AddCondition("flat check failed").AddText("."));
                return;
            }

            SpellSave = Fight.Spells.RollSpellSave(SpellUser, SaveTarget, Roll, Natural);
            Natural = RandomHelper.Next(20) + 1;
            Stage = Stages.WaitForSave;
        }
    }
}
