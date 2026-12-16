using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class ActionPanelSpecialTerrainBookDrawChoice : ActionPanelSorcererStreet
    {
        private const string PanelName = "Special Terrain Book Draw Choice";
        protected readonly int ActivePlayerIndex;
        protected readonly Player ActivePlayer;
        protected readonly List<string> ListDrawChoice;
        private readonly string Prompt;
        private readonly string MusicPath;
        private string DrawResultMessage;
        private WorldAnimation HandChangeAnimation;
        private string FollowUpAnimationName;
        private double HandChangeAnimationSeconds;
        private Card RevealedCard;

        protected ActionPanelSpecialTerrainBookDrawChoice(SorcererStreetMap Map, int ActivePlayerIndex, string Prompt, string MusicPath)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.Prompt = Prompt;
            this.MusicPath = MusicPath;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            _ActiveInputManager = ActivePlayer.InputManager;
            ListDrawChoice = new List<string>();
        }

        public override void OnSelect()
        {
            if (DrawResultMessage == null)
            {
                Map.ActiveSpecialTerrainBookDrawChoice = this;
                SorcererStreetAudio.PlaySpecialTerrainBookDrawMusic(Map, MusicPath);
            }
        }

        public void Unload()
        {
            if (HandChangeAnimation != null)
            {
                HandChangeAnimation.Unload();
                HandChangeAnimation = null;
            }

            Map.ActiveSpecialTerrainBookDrawChoice = null;
        }

        protected void RevealDrawnCard(Card DrawnCard, string AnimationName)
        {
            RevealedCard = DrawnCard;
            StartHandChangeAnimation(AnimationName);
            if (HandChangeAnimation == null)
            {
                OpenHandLimitDiscardPanel();
            }
        }

        protected void PlayHandChangeSequence(string AnimationName, string NextAnimationName)
        {
            FollowUpAnimationName = NextAnimationName;
            StartHandChangeAnimation(AnimationName);
        }

        private void StartHandChangeAnimation(string AnimationName)
        {
            if (Map.Content == null || Map.IsServer)
            {
                return;
            }

            string AnimationPath = Path.Combine(Map.Content.RootDirectory, "Animations/Sorcerer Street", AnimationName + ".pea");
            HandChangeAnimation = new WorldAnimation(ContentPaths.GetReadPath(AnimationPath), Map.Content);
            HandChangeAnimationSeconds = 0;
            HandChangeAnimation.AdvanceTo(0);
        }

        private void OpenHandLimitDiscardPanel()
        {
            if (ActivePlayer.ListCardInHand.Count > 6)
            {
                AddToPanelListAndSelect(new ActionPanelDiscardCardPhase(Map, ActivePlayerIndex, 6));
            }
        }

        public override void DoUpdate(GameTime GameTime)
        {
            if (HandChangeAnimation != null)
            {
                HandChangeAnimationSeconds += GameTime.ElapsedGameTime.TotalSeconds;
                HandChangeAnimation.AdvanceTo(HandChangeAnimationSeconds);
                if (HandChangeAnimationSeconds >= HandChangeAnimation.Duration && !HandChangeAnimation.IsOneShotSoundPlaying())
                {
                    HandChangeAnimation.Unload();
                    HandChangeAnimation = null;
                    if (FollowUpAnimationName != null)
                    {
                        StartHandChangeAnimation(FollowUpAnimationName);
                        FollowUpAnimationName = null;
                    }
                    else if (RevealedCard != null)
                    {
                        if (!ActivePlayer.IsPlayerControlled)
                        {
                            SorcererStreetAudio.PlayMenuConfirm(Map);
                        }

                        OpenHandLimitDiscardPanel();
                    }
                }

                return;
            }

            if (!ActivePlayer.IsPlayerControlled)
            {
                if (DrawResultMessage == null)
                {
                    ConfirmDrawChoice(GetDrawChoiceIndexForAI());
                }
                else
                {
                    Leave();
                }
                return;
            }

            int ChoiceCount = ListDrawChoice.Count + 1;
            if (ActiveInputManager.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                if (DrawResultMessage == null)
                {
                    ConfirmDrawChoice(ActionMenuCursor);
                }
                else
                {
                    Leave();
                }
            }
            else if (ActiveInputManager.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                Leave();
            }
            else if (DrawResultMessage == null && (ActiveInputManager.InputUpPressed() || ActiveInputManager.InputLeftPressed()))
            {
                ActionMenuCursor = (ActionMenuCursor + ChoiceCount - 1) % ChoiceCount;
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (DrawResultMessage == null && (ActiveInputManager.InputDownPressed() || ActiveInputManager.InputRightPressed()))
            {
                ActionMenuCursor = (ActionMenuCursor + 1) % ChoiceCount;
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
        }

        protected abstract int GetDrawChoiceIndexForAI();

        protected abstract string ApplyDrawChoice(int ChoiceIndex);

        private void ConfirmDrawChoice(int ChoiceIndex)
        {
            if (ChoiceIndex == ListDrawChoice.Count)
            {
                Leave();
            }
            else
            {
                DrawResultMessage = ApplyDrawChoice(ChoiceIndex);
            }
        }

        private void Leave()
        {
            Unload();
            SorcererStreetAudio.EndSpecialTerrainBookDrawMusic(Map);
            RemoveFromPanelList(this);
            if (!ListActionMenuChoice.HasMainPanel)
            {
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
            }
        }

        public override void Draw(CustomSpriteBatch Batch)
        {
            int Width = Math.Min(Constants.Width - 32, 640);
            int LineHeight = Map.fntMenuText.LineSpacing + 6;
            int LineCount = ListDrawChoice.Count + 3;
            string Heading = Prompt;
            if (DrawResultMessage != null)
            {
                Heading = DrawResultMessage;
                LineCount = 3;
            }

            int Height = LineHeight * LineCount;
            Vector2 BoxPosition = new Vector2((Constants.Width - Width) / 2, Constants.Height - Height - 24);
            MenuHelper.DrawBorderlessBox(Batch, BoxPosition, Width, Height);
            Batch.DrawStringMiddleAligned(Map.fntMenuText, Heading, new Vector2(Constants.Width / 2, BoxPosition.Y + LineHeight / 2), Color.White);
            if (DrawResultMessage != null)
            {
                if (RevealedCard != null && RevealedCard.sprCard != null)
                {
                    Vector2 Scale = new Vector2(-1f, 1f);
                    if (HandChangeAnimation != null)
                    {
                        Scale = HandChangeAnimation.AnimationOrigin.ScaleFactor;
                    }

                    Card.DrawCardMiniatureCentered(Batch, RevealedCard.sprCard, MenuHelper.sprCardBack, Color.White, Constants.Width / 2f, BoxPosition.Y / 2f, Scale.X, Scale.Y, Scale.X > 0f);
                }

                if (HandChangeAnimation == null)
                {
                    Batch.DrawStringMiddleAligned(Map.fntMenuText, "Continue", new Vector2(Constants.Width / 2, BoxPosition.Y + LineHeight * 2), Color.White);
                }

                return;
            }

            for (int C = 0; C < ListDrawChoice.Count; C++)
            {
                DrawChoice(Batch, BoxPosition, LineHeight, C, ListDrawChoice[C]);
            }
            DrawChoice(Batch, BoxPosition, LineHeight, ListDrawChoice.Count, "Leave");
        }

        private void DrawChoice(CustomSpriteBatch Batch, Vector2 BoxPosition, int LineHeight, int ChoiceIndex, string ChoiceLabel)
        {
            if (ChoiceIndex == ActionMenuCursor)
            {
                ChoiceLabel = "> " + ChoiceLabel;
            }
            Batch.DrawString(Map.fntMenuText, ChoiceLabel, BoxPosition + new Vector2(16, LineHeight * (ChoiceIndex + 1)), Color.White);
        }

        public override void DoRead(ByteReader Reader)
        {
        }

        public override void DoWrite(ByteWriter Writer)
        {
        }
    }
}
