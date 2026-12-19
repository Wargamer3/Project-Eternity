using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class CreatureCardAnimation : SimpleAnimation
    {
        private const string DefaultAnimationPath = "Sorcerer Street/Default";
        private const float AuthoredCardHeight = 510f;
        private const float AuthoredCanvasHeight = 720f;
        public readonly AnimationScreen Animation;
        private readonly BattleCreatureInfo AnimatedCreature;
        private readonly bool AnimationOnRight;
        private readonly bool OrientedForSide;

        public CreatureCardAnimation(string AnimationPath, BattleCreatureInfo AnimatedCreature, bool AnimationOnRight, bool LoopsAnimation, bool OrientedForSide, ContentManager Content)
            : base()
        {
            this.AnimatedCreature = AnimatedCreature;
            this.AnimationOnRight = AnimationOnRight;
            this.OrientedForSide = OrientedForSide;

            if (string.IsNullOrEmpty(AnimationPath))
            {
                Animation = new AnimationScreen(DefaultAnimationPath, AnimatedCreature, false);
            }
            else
            {
                Animation = new AnimationScreen(AnimationPath, AnimatedCreature, false);
            }

            if (Content != null)
            {
                Animation.Content = Content;
            }

            Animation.PlaysOnce = !LoopsAnimation;
            if (AnimatedCreature.Owner != null)
            {
                Animation.DisplayedBook = AnimatedCreature.Owner.Inventory.ActiveBook;
            }

            if (!AnimatedCreature.Creature.UseCardAnimation)
            {
                Animation.HorizontalMirror = AnimationOnRight;
            }

            IsAnimated = true;
            ActiveAnimation = Animation;
        }

        public void SetPresentedCard(Card Card, BattleCreatureInfo OpponentCreature)
        {
            if (Card != null)
            {
                Animation.PresentedCard = new PresentedCard(Card, AnimatedCreature, AnimationOnRight, OpponentCreature);
            }
        }

        public void LoadOnBattleCard()
        {
            Animation.Load();
            Animation.UpdateKeyFrame(0);
            Animation.ActiveKeyFrame = 1;
            PlaceOnBattleCard();
        }

        public void PlaceOnBattleCard()
        {
            Scale = new Vector2(1f);
            Position = GetBattleCardSlotPosition(AnimatedCreature, AnimationOnRight);
            if (!AnimatedCreature.Creature.UseCardAnimation)
            {
                return;
            }

            Vector2 StandingCardScale = Vector2.One;
            float StandingCardAngle = 0f;
            if (HasStandingCard(AnimatedCreature))
            {
                StandingCardScale = AnimatedCreature.Animation.Scale;
                StandingCardAngle = AnimatedCreature.Animation.Angle;
            }

            float CanvasCardHeight = AuthoredCardHeight * Animation.ScreenHeight / AuthoredCanvasHeight;
            Scale = StandingCardScale * (AnimatedCreature.Creature.sprCard.Height / CanvasCardHeight);
            Angle = StandingCardAngle;
            Position = GetBattleCardCenter(AnimatedCreature, AnimationOnRight);
            Animation.HorizontalMirror = !AnimationOnRight && !OrientedForSide;
        }

        public static Vector2 GetBattleCardCenter(BattleCreatureInfo CardCreature, bool CardOnRight)
        {
            Vector2 CardSize = new Vector2(CardCreature.Creature.sprCard.Width, CardCreature.Creature.sprCard.Height);
            if (HasStandingCard(CardCreature))
            {
                SimpleAnimation StandingCard = CardCreature.Animation;
                return StandingCard.Position + Vector2.Transform((CardSize * 0.5f - StandingCard.Origin) * StandingCard.Scale, Matrix.CreateRotationZ(StandingCard.Angle));
            }

            return GetBattleCardSlotPosition(CardCreature, CardOnRight) + CardSize * 0.5f;
        }

        private static bool HasStandingCard(BattleCreatureInfo CardCreature)
        {
            return CardCreature.Animation != null && !CardCreature.Animation.IsAnimated;
        }

        private static Vector2 GetBattleCardSlotPosition(BattleCreatureInfo CardCreature, bool CardOnRight)
        {
            if (CardOnRight)
            {
                return new Vector2(Constants.Width - CardCreature.Creature.sprCard.Width - Constants.Width / 9, Constants.Height / 12);
            }

            return new Vector2(Constants.Width / 9, Constants.Height / 12);
        }
    }
}
