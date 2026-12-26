using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The card of a favorite creature. A match copies its cards many times, and each copy still knows which creature it is.
    /// </summary>
    public sealed class FavoriteCreatureCard : CreatureCard
    {
        public readonly FavoriteCreature Favorite;

        // With its picture, unless Content is null.
        public FavoriteCreatureCard(FavoriteCreature Favorite, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect,
            Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
            : base(Favorite.CardPath, Content, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget)
        {
            this.Favorite = Favorite;
            Name = Favorite.Name;
        }

        private FavoriteCreatureCard(FavoriteCreatureCard Clone, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect,
            Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
            : base(Clone, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget)
        {
            Favorite = Clone.Favorite;
        }

        public override Texture2D LoadIllustration(ContentManager Content)
        {
            return FavoritePicture.GetPicture(Path, base.LoadIllustration(Content));
        }

        public override Card DoCopy(Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffects, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            return new FavoriteCreatureCard(this, DicRequirement, DicEffects, DicAutomaticSkillTarget, DicManualSkillTarget);
        }
    }
}
