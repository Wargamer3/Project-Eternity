using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>An animation file loaded and placed over one combatant's battle card.</summary>
    public sealed class BattleCardAnimation : SimpleAnimation
    {
        private const string DefaultAnimationPath = "Sorcerer Street/Default";
        // Battle animations are authored around a card this many pixels tall on a canvas AuthoredCanvasHeight pixels tall.
        private const float AuthoredCardHeight = 510f;
        private const float AuthoredCanvasHeight = 720f;
        public readonly AnimationScreen Screen;
        private readonly BattleCreatureInfo AnimatedCreature;
        private readonly bool AnimationOnRight;
        private readonly bool OrientedForSide;

        public BattleCardAnimation(string AnimationPath, BattleCreatureInfo AnimatedCreature, bool AnimationOnRight, bool LoopsAnimation, bool OrientedForSide, ContentManager Content)
            : base()
        {
            this.AnimatedCreature = AnimatedCreature;
            this.AnimationOnRight = AnimationOnRight;
            this.OrientedForSide = OrientedForSide;

            if (string.IsNullOrEmpty(AnimationPath))
            {
                Screen = new AnimationScreen(DefaultAnimationPath, AnimatedCreature, false);
            }
            else
            {
                Screen = new AnimationScreen(AnimationPath, AnimatedCreature, false);
            }

            if (Content != null)
            {
                Screen.Content = Content;
            }

            Screen.PlaysOnce = !LoopsAnimation;
            if (AnimatedCreature.Owner != null)
            {
                Screen.DisplayedBook = AnimatedCreature.Owner.Inventory.ActiveBook;
            }

            if (!AnimatedCreature.Creature.UseCardAnimation)
            {
                Screen.HorizontalMirror = AnimationOnRight;
            }

            IsAnimated = true;
            ActiveAnimation = Screen;
        }

        // Call before loading: the item's artwork is bound while the animation loads. Animations without an item pass null.
        public void SetDisplayedItem(Card DisplayedItem, BattleCreatureInfo ItemRecipient)
        {
            if (DisplayedItem != null)
            {
                Screen.AnimationItem = new BattleAnimationItem(DisplayedItem, AnimatedCreature, AnimationOnRight, ItemRecipient);
            }
        }

        public void LoadOnBattleCard()
        {
            Screen.Load();
            Screen.UpdateKeyFrame(0);
            Screen.ActiveKeyFrame = 1;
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

            // The animation origin is the card's center and the animation scales with the card as it is drawn.
            float CanvasCardHeight = AuthoredCardHeight * Screen.ScreenHeight / AuthoredCanvasHeight;
            Scale = StandingCardScale * (AnimatedCreature.Creature.sprCard.Height / CanvasCardHeight);
            Angle = StandingCardAngle;
            Position = GetBattleCardCenter(AnimatedCreature, AnimationOnRight);
            // Files chosen for a side already face the right way. Other animations are authored for the right side and mirrored on the left.
            Screen.HorizontalMirror = !AnimationOnRight && !OrientedForSide;
        }

        // The center of the combatant's card as it stands on the battle screen. A combatant without a standing card uses its side's empty slot.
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
