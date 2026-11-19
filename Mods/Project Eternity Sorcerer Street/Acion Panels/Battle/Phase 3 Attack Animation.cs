using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelBattleAttackAnimationPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleAttackAnimationPhase";
        private BattleCreatureInfo Defender;
        private string AttackAnimationPath;
        private bool LeftSideAttackRightSide;
        private SimpleAnimation AttackAnimation;
        private SimpleAnimation PreviousAnimation;
        private bool Finished;

        public ActionPanelBattleAttackAnimationPhase(SorcererStreetMap Map)
            : base(Map, PanelName)
        {
            this.Map = Map;
        }

        public ActionPanelBattleAttackAnimationPhase(SorcererStreetMap Map, BattleCreatureInfo Defender, string AttackAnimationPath, bool LeftSideAttackRightSide)
            : base(Map, PanelName)
        {
            this.Map = Map;
            this.Defender = Defender;
            this.AttackAnimationPath = AttackAnimationPath;
            this.LeftSideAttackRightSide = LeftSideAttackRightSide;
            if (string.IsNullOrEmpty(AttackAnimationPath))
            {
                this.AttackAnimationPath = "Sorcerer Street/Default";
            }
        }

        public override void OnSelect()
        {
            if (AttackAnimation != null)
            {
                return;
            }

            PreviousAnimation = Defender.Animation;
            AttackAnimation = InitAnimation(LeftSideAttackRightSide, AttackAnimationPath, Defender, Map.Content != null, false, Map.Content);
            Defender.Animation = AttackAnimation;
        }

        public static SimpleAnimation InitAnimation(bool AnimationOnRight, string AttackAnimationPath, BattleCreatureInfo AnimatedCreature, bool PreloadAnimation, bool ApplyTimelineDamage = true,
            ContentManager Content = null, Card PresentationItem = null, BattleCreatureInfo ItemRecipient = null, bool NativeCardPresentation = false)
        {
            return InitAnimation(AnimationOnRight, AttackAnimationPath, AnimatedCreature, PreloadAnimation, ApplyTimelineDamage, Content, PresentationItem, ItemRecipient, NativeCardPresentation, out _);
        }

        internal static SimpleAnimation InitAnimation(bool AnimationOnRight, string AttackAnimationPath, BattleCreatureInfo AnimatedCreature, bool PreloadAnimation, bool ApplyTimelineDamage,
            ContentManager Content, Card PresentationItem, BattleCreatureInfo ItemRecipient, bool NativeCardPresentation, out AnimationScreen AttackAnimation)
        {
            if (string.IsNullOrEmpty(AttackAnimationPath))
            {
                AttackAnimation = new AnimationScreen("Sorcerer Street/Default", AnimatedCreature, false, NativeCardPresentation);
            }
            else
            {
                AttackAnimation = new AnimationScreen(AttackAnimationPath, AnimatedCreature, false, NativeCardPresentation);
            }

            if (Content != null)
            {
                AttackAnimation.Content = Content;
            }

            AttackAnimation.ApplyTimelineDamage = ApplyTimelineDamage;
            AttackAnimation.PresentationItem = PresentationItem;
            AttackAnimation.ItemRecipient = ItemRecipient;
            AttackAnimation.ItemSourceOnRight = AnimationOnRight;
            if (AnimatedCreature.Owner != null)
            {
                AttackAnimation.PresentationBook = AnimatedCreature.Owner.Inventory.ActiveBook;
            }

            if (!AnimatedCreature.Creature.UseCardAnimation)
            {
                AttackAnimation.HorizontalMirror = AnimationOnRight;
            }

            if (PreloadAnimation)
            {
                try
                {
                    AttackAnimation.Load();
                    AttackAnimation.UpdateKeyFrame(0);
                    AttackAnimation.ActiveKeyFrame = 1;
                }
                catch
                {
                    AttackAnimation.Unload();
                    throw;
                }
            }

            SimpleAnimation NewAnimation = new SimpleAnimation("", "", AttackAnimation);
            NewAnimation.Scale = new Vector2(1f);
            if (AnimationOnRight)
            {
                NewAnimation.Position = new Vector2(Constants.Width - AnimatedCreature.Creature.sprCard.Width - Constants.Width / 9, Constants.Height / 12);
            }
            else
            {
                NewAnimation.Position = new Vector2(Constants.Width / 9, Constants.Height / 12);
            }

            if (AttackAnimation.HasSceneTracks)
            {
                SimpleAnimation CardAnimation = AnimatedCreature.Animation;
                if (CardAnimation == null || CardAnimation.IsAnimated)
                {
                    CardAnimation = new SimpleAnimation("Battle card", "", AnimatedCreature.Creature.sprCard)
                    {
                        Position = NewAnimation.Position,
                        Scale = Vector2.One
                    };
                }

                float Scale = Constants.Height / Convert.ToSingle(AttackAnimation.ScreenHeight);
                NewAnimation.Scale = new Vector2(Scale);
                NewAnimation.Angle = CardAnimation.Angle;
                NewAnimation.Position = CardAnimation.Position + Vector2.Transform((new Vector2(AnimatedCreature.Creature.sprCard.Width,
                    AnimatedCreature.Creature.sprCard.Height) * 0.5f - CardAnimation.Origin) * CardAnimation.Scale, Matrix.CreateRotationZ(CardAnimation.Angle));
                AttackAnimation.HorizontalMirror = !AnimationOnRight;
                AttackAnimation.BindSceneCard(CardAnimation);
                if (AttackAnimation.IsNativeCardPresentation)
                {
                    // Native UI motions already contain their screen placement and side variant.
                    float CanvasScale = Math.Min(Constants.Width / Convert.ToSingle(AttackAnimation.ScreenWidth), Constants.Height / Convert.ToSingle(AttackAnimation.ScreenHeight));
                    NewAnimation.Scale = new Vector2(CanvasScale);
                    NewAnimation.Position = new Vector2(Constants.Width / 2f, Constants.Height / 2f);
                    AttackAnimation.HorizontalMirror = AttackAnimationPath == "Sorcerer Street/Tombstone Draw Ability" && AnimationOnRight;
                }
            }

            if (PresentationItem != null && !AttackAnimation.HasSceneTracks)
            {
                NewAnimation.Position = AttackAnimation.AnimationOrigin.Position;
                AttackAnimation.HorizontalMirror = false;
            }

            return NewAnimation;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            HasFinishedUpdatingBars(gameTime, Map.GlobalSorcererStreetBattleContext);
            if (!Map.GlobalSorcererStreetBattleContext.SelfCreature.Animation.HasEnded)
            {
                Map.GlobalSorcererStreetBattleContext.SelfCreature.Animation.Update(gameTime);
            }

            if (!Map.GlobalSorcererStreetBattleContext.OpponentCreature.Animation.HasEnded)
            {
                Map.GlobalSorcererStreetBattleContext.OpponentCreature.Animation.Update(gameTime);
            }

            if (AttackAnimation.HasEnded)
            {
                FinishPhase();
            }
        }

        public void FinishPhase()
        {
            if (Finished)
            {
                return;
            }

            Finished = true;
            AttackAnimation.ActiveAnimation.Unload();
            if (Defender.Animation == AttackAnimation)
            {
                Defender.Animation = PreviousAnimation;
            }

            RemoveFromPanelList(this);
        }

        protected override void OnCancelPanel()
        {
            FinishPhase();
        }

        public override void DoRead(ByteReader BR)
        {
            AttackAnimationPath = BR.ReadString();
            LeftSideAttackRightSide = BR.ReadBoolean();
            if (LeftSideAttackRightSide)
            {
                Defender = Map.GlobalSorcererStreetBattleContext.DefenderCreature;
            }
            else
            {
                Defender = Map.GlobalSorcererStreetBattleContext.InvaderCreature;
            }

            OnSelect();
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendString(AttackAnimationPath);
            BW.AppendBoolean(LeftSideAttackRightSide);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBattleAttackAnimationPhase(Map);
        }
    }
}
