using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The card of a favorite creature, as strong as it became. A match copies its cards many times, and each copy still knows which creature it is.
    /// </summary>
    public sealed class FavoriteCreatureCard : CreatureCard
    {
        private const string AbilitySeparator = " / ";

        public readonly FavoriteCreature Favorite;

        // With its picture, unless Content is null.
        public FavoriteCreatureCard(FavoriteCreature Favorite, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect,
            Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
            : base(Favorite.CardPath, Content, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget)
        {
            this.Favorite = Favorite;
            Name = Favorite.Name;
            MagicCost += Favorite.Growth.GetAddedGold();
            AddGrownStats();
            foreach (FavoriteAbility LearnedAbility in Favorite.Growth.ListAbility)
            {
                LearnAbility(LearnedAbility, DicRequirement, DicEffect, DicAutomaticSkillTarget);
            }
        }

        private FavoriteCreatureCard(FavoriteCreatureCard Clone, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect,
            Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
            : base(Clone, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget)
        {
            Favorite = Clone.Favorite;
            AddGrownStats();
        }

        // Every card starts with the values printed on the common one.
        private void AddGrownStats()
        {
            MaxHP += Favorite.Growth.GetAddedHP();
            CurrentHP = MaxHP;
            CurrentST += Favorite.Growth.GetAddedST();
        }

        // The abilities that work outside of a battle start with the copies of the card, which are the ones a match is played with.
        private void LearnAbility(FavoriteAbility LearnedAbility, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget)
        {
            ListActiveSkill.AddRange(LearnedAbility.LoadSkills(DicRequirement, DicEffect, DicAutomaticSkillTarget));
            // A card without the name of a skill chain is copied without its skills.
            if (string.IsNullOrWhiteSpace(SkillChainName))
            {
                SkillChainName = LearnedAbility.SkillChainPath;
            }

            if (Description.Length > 0)
            {
                Description += AbilitySeparator;
            }

            Description += LearnedAbility.Name;
        }

        public override Texture2D LoadIllustration(ContentManager Content)
        {
            return FavoritePicture.GetPicture(Path, base.LoadIllustration(Content), Content);
        }

        public override Card DoCopy(Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffects, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            return new FavoriteCreatureCard(this, DicRequirement, DicEffects, DicAutomaticSkillTarget, DicManualSkillTarget);
        }
    }
}
