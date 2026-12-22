using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Rendering;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class PresentedCard
    {
        public const string PresentedCardMarkerType = "Presented Card";
        private const float AuthoredTravelDistance = 1000f;
        public readonly Card Card;
        private readonly BattleCreatureInfo SourceCreature;
        private readonly bool SourceOnRight;
        private readonly BattleCreatureInfo OpponentCreature;
        private SpriteBatch CardSpriteBatch;
        public Texture2D CardSprite;

        public PresentedCard(Card Card, BattleCreatureInfo SourceCreature, bool SourceOnRight, BattleCreatureInfo OpponentCreature)
        {
            this.Card = Card;
            this.SourceCreature = SourceCreature;
            this.SourceOnRight = SourceOnRight;
            this.OpponentCreature = OpponentCreature;
        }

        public void BindToAnimation(AnimationScreen Screen)
        {
            CardSprite = Card.sprCard;
            if (CardSprite == null)
            {
                CardSprite = Screen.Content.Load<Texture2D>("Sorcerer Street/" + GetCardFolder(Card) + Card.Path);
            }

            Vector2 SourcePosition = CreatureCardAnimation.GetBattleCardCenter(SourceCreature, SourceOnRight);
            Vector2 DestinationPosition = SourcePosition;
            if (OpponentCreature != null)
            {
                DestinationPosition = CreatureCardAnimation.GetBattleCardCenter(OpponentCreature, !SourceOnRight);
            }

            float StandingCardScale = CreatureCardAnimation.GetBattleCardScale();
            if (SourceCreature.Animation != null)
            {
                StandingCardScale = SourceCreature.Animation.Scale.X;
            }

            float CardScale = SourceCreature.Creature.sprCard.Width * StandingCardScale / CardSprite.Width;
            List<MarkerTimeline> ListCardMarker = new List<MarkerTimeline>();
            for (int L = 0; L < Screen.ListAnimationLayer.BasicLayerCount; L++)
            {
                AddCardMarkers(Screen.ListAnimationLayer[L], ListCardMarker);
            }

            foreach (MarkerTimeline CardMarker in ListCardMarker)
            {
                CardMarker.Sprite = CardSprite;
                foreach (VisibleAnimationObjectKeyFrame MarkerKeyFrame in CardMarker.DicAnimationKeyFrame.Values)
                {
                    MarkerKeyFrame.Position = SourcePosition + (DestinationPosition - SourcePosition) * (MarkerKeyFrame.Position.X / AuthoredTravelDistance) + new Vector2(0, MarkerKeyFrame.Position.Y * CreatureCardAnimation.GetBattleCardScale());
                    MarkerKeyFrame.ScaleFactor *= CardScale;
                }
            }
        }

        public void DrawCardMarkers(AnimationClass.AnimationLayer Layer, Matrix BatchScale)
        {
            List<MarkerTimeline> ListActiveCardMarker = new List<MarkerTimeline>();
            AddActiveCardMarkers(Layer, ListActiveCardMarker);
            if (ListActiveCardMarker.Count == 0)
            {
                return;
            }

            if (CardSpriteBatch == null)
            {
                CardSpriteBatch = new SpriteBatch(GameScreen.GraphicsDevice);
            }

            CardSpriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, null, null, null, null, BatchScale);
            foreach (MarkerTimeline ActiveCardMarker in ListActiveCardMarker)
            {
                Vector2 SpriteCenter = new Vector2(ActiveCardMarker.Sprite.Width, ActiveCardMarker.Sprite.Height) * 0.5f;
                CardSpriteBatch.Draw(ActiveCardMarker.Sprite, ActiveCardMarker.Position, null, Color.White * (ActiveCardMarker.Alpha / 255f), ActiveCardMarker.Angle, SpriteCenter, ActiveCardMarker.ScaleFactor, SpriteEffects.None, 0);
            }

            CardSpriteBatch.End();
        }

        public void Unload()
        {
            if (CardSpriteBatch != null)
            {
                CardSpriteBatch.Dispose();
            }

            CardSpriteBatch = null;
        }

        private static void AddCardMarkers(AnimationClass.AnimationLayer Layer, List<MarkerTimeline> ListCardMarker)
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
                    if (Marker.MarkerType == PresentedCardMarkerType)
                    {
                        ListCardMarker.Add(Marker);
                    }
                }
            }

            for (int C = 0; C < Layer.ListChildren.Count; C++)
            {
                AddCardMarkers(Layer.ListChildren[C], ListCardMarker);
            }
        }

        private static void AddActiveCardMarkers(AnimationClass.AnimationLayer Layer, List<MarkerTimeline> ListActiveCardMarker)
        {
            for (int M = 0; M < Layer.ListActiveMarker.Count; M++)
            {
                MarkerTimeline ActiveMarker = Layer.ListActiveMarker[M];
                if (ActiveMarker.MarkerType == PresentedCardMarkerType)
                {
                    ListActiveCardMarker.Add(ActiveMarker);
                }
            }

            for (int C = 0; C < Layer.ListChildren.Count; C++)
            {
                AddActiveCardMarkers(Layer.ListChildren[C], ListActiveCardMarker);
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
