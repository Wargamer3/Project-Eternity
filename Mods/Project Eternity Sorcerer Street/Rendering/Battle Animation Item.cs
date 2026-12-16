using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Rendering;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>An item card shown by a battle animation: its artwork, read by the animation's own timelines and shown on the "Item" markers that travel from the source creature's card to the recipient's.</summary>
    public sealed class BattleAnimationItem
    {
        public const string ItemMarkerType = "Item";
        // An item marker's authored X runs from 0 at the source card to this value at the recipient's card.
        private const float AuthoredTravelDistance = 1000f;
        public readonly Card DisplayedItem;
        private readonly BattleCreatureInfo ItemSourceCreature;
        private readonly bool ItemSourceOnRight;
        private readonly BattleCreatureInfo ItemRecipient;
        private SpriteBatch ItemSpriteBatch;
        public Texture2D ItemSprite;

        public BattleAnimationItem(Card DisplayedItem, BattleCreatureInfo ItemSourceCreature, bool ItemSourceOnRight, BattleCreatureInfo ItemRecipient)
        {
            this.DisplayedItem = DisplayedItem;
            this.ItemSourceCreature = ItemSourceCreature;
            this.ItemSourceOnRight = ItemSourceOnRight;
            this.ItemRecipient = ItemRecipient;
        }

        public void BindToAnimation(AnimationScreen Screen)
        {
            ItemSprite = DisplayedItem.sprCard;
            if (ItemSprite == null)
            {
                ItemSprite = Screen.Content.Load<Texture2D>("Sorcerer Street/" + GetCardFolder(DisplayedItem) + DisplayedItem.Path);
            }

            Vector2 SourcePosition = BattleCardAnimation.GetBattleCardCenter(ItemSourceCreature, ItemSourceOnRight);
            Vector2 DestinationPosition = SourcePosition;
            if (ItemRecipient != null)
            {
                DestinationPosition = BattleCardAnimation.GetBattleCardCenter(ItemRecipient, !ItemSourceOnRight);
            }

            float StandingCardScale = 1f;
            if (ItemSourceCreature.Animation != null)
            {
                StandingCardScale = ItemSourceCreature.Animation.Scale.X;
            }

            float ItemScale = ItemSourceCreature.Creature.sprCard.Width * StandingCardScale / ItemSprite.Width;
            List<MarkerTimeline> ListItemMarker = new List<MarkerTimeline>();
            for (int L = 0; L < Screen.ListAnimationLayer.BasicLayerCount; L++)
            {
                AddItemMarkers(Screen.ListAnimationLayer[L], ListItemMarker);
            }

            foreach (MarkerTimeline ItemMarker in ListItemMarker)
            {
                ItemMarker.Sprite = ItemSprite;
                foreach (VisibleAnimationObjectKeyFrame MarkerKeyFrame in ItemMarker.DicAnimationKeyFrame.Values)
                {
                    MarkerKeyFrame.Position = SourcePosition + (DestinationPosition - SourcePosition) * (MarkerKeyFrame.Position.X / AuthoredTravelDistance) + new Vector2(0, MarkerKeyFrame.Position.Y);
                    MarkerKeyFrame.ScaleFactor *= ItemScale;
                }
            }
        }

        public void DrawItemMarkers(AnimationClass.AnimationLayer Layer, Matrix BatchScale)
        {
            List<MarkerTimeline> ListActiveItemMarker = new List<MarkerTimeline>();
            AddActiveItemMarkers(Layer, ListActiveItemMarker);
            if (ListActiveItemMarker.Count == 0)
            {
                return;
            }

            if (ItemSpriteBatch == null)
            {
                ItemSpriteBatch = new SpriteBatch(GameScreen.GraphicsDevice);
            }

            ItemSpriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, null, null, null, null, BatchScale);
            foreach (MarkerTimeline ActiveItemMarker in ListActiveItemMarker)
            {
                Vector2 SpriteCenter = new Vector2(ActiveItemMarker.Sprite.Width, ActiveItemMarker.Sprite.Height) * 0.5f;
                ItemSpriteBatch.Draw(ActiveItemMarker.Sprite, ActiveItemMarker.Position, null, Color.White * (ActiveItemMarker.Alpha / 255f), ActiveItemMarker.Angle, SpriteCenter, ActiveItemMarker.ScaleFactor, SpriteEffects.None, 0);
            }

            ItemSpriteBatch.End();
        }

        public void Unload()
        {
            if (ItemSpriteBatch != null)
            {
                ItemSpriteBatch.Dispose();
            }

            ItemSpriteBatch = null;
        }

        private static void AddItemMarkers(AnimationClass.AnimationLayer Layer, List<MarkerTimeline> ListItemMarker)
        {
            foreach (List<Timeline> ListTimeline in Layer.DicTimelineEvent.Values)
            {
                for (int T = 0; T < ListTimeline.Count; T++)
                {
                    if (!(ListTimeline[T] is MarkerTimeline))
                    {
                        continue;
                    }

                    MarkerTimeline Marker = (MarkerTimeline)ListTimeline[T];
                    if (Marker.MarkerType == ItemMarkerType)
                    {
                        ListItemMarker.Add(Marker);
                    }
                }
            }

            for (int C = 0; C < Layer.ListChildren.Count; C++)
            {
                AddItemMarkers(Layer.ListChildren[C], ListItemMarker);
            }
        }

        private static void AddActiveItemMarkers(AnimationClass.AnimationLayer Layer, List<MarkerTimeline> ListActiveItemMarker)
        {
            for (int M = 0; M < Layer.ListActiveMarker.Count; M++)
            {
                MarkerTimeline ActiveMarker = Layer.ListActiveMarker[M];
                if (ActiveMarker.MarkerType == ItemMarkerType)
                {
                    ListActiveItemMarker.Add(ActiveMarker);
                }
            }

            for (int C = 0; C < Layer.ListChildren.Count; C++)
            {
                AddActiveItemMarkers(Layer.ListChildren[C], ListActiveItemMarker);
            }
        }

        private static string GetCardFolder(Card PresentedCard)
        {
            if (PresentedCard is CreatureCard)
            {
                return "Creature Cards/";
            }

            if (PresentedCard is SpellCard)
            {
                return "Spell Cards/";
            }

            return "Item Cards/";
        }
    }
}
