using System;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// What a sorcerer can do with the points of a favorite creature. The card is made again after each change, so it always shows what the next match is played with.
    /// </summary>
    public sealed class FavoriteTraining
    {
        public readonly FavoriteCreature Trainee;
        // The abilities its common card has are part of it.
        private readonly CreatureCard CommonCard;
        public FavoriteCreatureCard Card;
        public bool HasChanges;

        public FavoriteTraining(FavoriteCreature Trainee)
        {
            this.Trainee = Trainee;
            CommonCard = new CreatureCard(Trainee.CardPath, null, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
            MakeCard();
        }

        private void MakeCard()
        {
            Card = new FavoriteCreatureCard(Trainee, GameScreen.ContentFallback, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
        }

        private void KeepChange()
        {
            HasChanges = true;
            MakeCard();
        }

        public bool CanAddST()
        {
            return Trainee.GetFreePoints() > 0 && Card.CurrentST + FavoriteGrowth.StatStep <= FavoriteGrowth.HighestStat;
        }

        public void AddST()
        {
            Trainee.Growth.STStepCount++;
            KeepChange();
        }

        public bool CanTakeSTBack()
        {
            return Trainee.Growth.STStepCount > 0;
        }

        public void TakeSTBack()
        {
            Trainee.Growth.STStepCount--;
            KeepChange();
        }

        public bool CanAddHP()
        {
            return Trainee.GetFreePoints() > 0 && Card.MaxHP + FavoriteGrowth.StatStep <= FavoriteGrowth.HighestStat;
        }

        public void AddHP()
        {
            Trainee.Growth.HPStepCount++;
            KeepChange();
        }

        public bool CanTakeHPBack()
        {
            return Trainee.Growth.HPStepCount > 0;
        }

        public void TakeHPBack()
        {
            Trainee.Growth.HPStepCount--;
            KeepChange();
        }

        public bool HasLearned(FavoriteAbility OfferedAbility)
        {
            return Trainee.Growth.ListAbility.Contains(OfferedAbility);
        }

        public string GetKindName()
        {
            return CommonCard.Name;
        }

        // Its kind is born with it.
        public bool HasByNature(FavoriteAbility OfferedAbility)
        {
            return CommonCard.Description.Contains(OfferedAbility.Name, StringComparison.OrdinalIgnoreCase);
        }

        public bool CanLearn(FavoriteAbility OfferedAbility)
        {
            return !HasLearned(OfferedAbility) && !HasByNature(OfferedAbility) && Trainee.Growth.ListAbility.Count < FavoriteGrowth.MaximumAbilityCount
                && Trainee.GetFreePoints() >= OfferedAbility.PointCost;
        }

        public void Learn(FavoriteAbility ChosenAbility)
        {
            Trainee.Growth.ListAbility.Add(ChosenAbility);
            KeepChange();
        }

        public void Forget(FavoriteAbility LearnedAbility)
        {
            Trainee.Growth.ListAbility.Remove(LearnedAbility);
            KeepChange();
        }

        public bool CanStartOver()
        {
            return Trainee.Growth.GetSpentPoints() > 0;
        }

        public void StartOver()
        {
            Trainee.Growth.Clear();
            KeepChange();
        }

        public void Rename(string NewName)
        {
            Trainee.Name = NewName;
            KeepChange();
        }
    }
}
