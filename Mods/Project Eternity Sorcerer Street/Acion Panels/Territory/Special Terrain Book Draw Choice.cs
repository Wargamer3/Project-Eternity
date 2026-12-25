using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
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
        private readonly string[] ArrayPromptLine;
        private readonly string LeaveLabel;
        private readonly int WindowWidth;
        private readonly string MusicPath;
        private string DrawResultMessage;
        private WorldAnimation HandChangeAnimation;
        private string FollowUpAnimationName;
        private string FollowUpResultMessage;
        private double HandChangeAnimationSeconds;
        private Card RevealedCard;

        protected ActionPanelSpecialTerrainBookDrawChoice(SorcererStreetMap Map, int ActivePlayerIndex, string Prompt, string LeaveLabel, int WindowWidth, string MusicPath)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.LeaveLabel = LeaveLabel;
            this.WindowWidth = WindowWidth;
            ArrayPromptLine = Prompt.Split('\n');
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
                Map.WorldAnimations.StopAnimation(HandChangeAnimation);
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

        protected void PlayHandChangeSequence(string AnimationName, string NextAnimationName, string NextResultMessage)
        {
            FollowUpAnimationName = NextAnimationName;
            FollowUpResultMessage = NextResultMessage;
            StartHandChangeAnimation(AnimationName);
        }

        private void StartHandChangeAnimation(string AnimationName)
        {
            if (Map.Content == null || Map.IsServer)
            {
                return;
            }

            HandChangeAnimation = Map.WorldAnimations.StartAnimation(Map.WorldAnimations.GetAnimationPath(AnimationName));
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

        public override void DoUpdate(GameTime gameTime)
        {
            if (HandChangeAnimation != null)
            {
                HandChangeAnimationSeconds += gameTime.ElapsedGameTime.TotalSeconds;
                HandChangeAnimation.AdvanceTo(HandChangeAnimationSeconds);
                if (HandChangeAnimationSeconds >= HandChangeAnimation.Duration && !HandChangeAnimation.IsOneShotSoundPlaying())
                {
                    Map.WorldAnimations.StopAnimation(HandChangeAnimation);
                    HandChangeAnimation = null;
                    if (FollowUpAnimationName != null)
                    {
                        StartHandChangeAnimation(FollowUpAnimationName);
                        FollowUpAnimationName = null;
                        DrawResultMessage = FollowUpResultMessage;
                    }
                    else if (RevealedCard != null)
                    {
                        if (ActivePlayer.IsAIControlled())
                        {
                            SorcererStreetAudio.PlayMenuConfirm(Map);
                        }

                        OpenHandLimitDiscardPanel();
                    }
                }

                return;
            }

            if (ActivePlayer.IsAIControlled())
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

        public override void Draw(CustomSpriteBatch g)
        {
            if (DrawResultMessage != null)
            {
                DrawDrawResult(g);
                return;
            }

            float Ratio = Constants.Height / 720f;
            float WindowX = Constants.Width / 2f - WindowWidth / 2f * Ratio;
            float WindowY = 305 * Ratio;
            int WindowHeight = (41 + 36 * (ArrayPromptLine.Length + ListDrawChoice.Count + 1));
            MenuHelper.DrawBox(g, new Vector2(WindowX, WindowY), (int)(WindowWidth * Ratio), (int)(WindowHeight * Ratio));

            float LineY = WindowY + 24 * Ratio;
            foreach (string PromptLine in ArrayPromptLine)
            {
                g.DrawString(Map.fntMenuText, PromptLine, new Vector2(WindowX + 40 * Ratio, LineY), SorcererStreetMap.TextColor);
                LineY += 36 * Ratio;
            }

            MenuHelper.DrawFingerIcon(g, new Vector2(WindowX - 26 * Ratio, LineY + 36 * ActionMenuCursor * Ratio), Ratio);
            foreach (string DrawChoice in ListDrawChoice)
            {
                g.DrawString(Map.fntMenuText, DrawChoice, new Vector2(WindowX + 70 * Ratio, LineY), SorcererStreetMap.TextColor);
                LineY += 36 * Ratio;
            }

            g.DrawString(Map.fntMenuText, LeaveLabel, new Vector2(WindowX + 70 * Ratio, LineY), SorcererStreetMap.TextColor);
        }

        private void DrawDrawResult(CustomSpriteBatch g)
        {
            if (RevealedCard != null && RevealedCard.sprCard != null)
            {
                Vector2 Scale = new Vector2(-1f, 1f);
                if (HandChangeAnimation != null)
                {
                    Scale = HandChangeAnimation.AnimationOrigin.ScaleFactor;
                }

                float CardY = Constants.Height * 260f / 720;
                Texture2D sprRevealedCard = HandCardDisplay.GetImage(Map, RevealedCard, ActivePlayer, ActivePlayer);
                Card.DrawCardMiniatureCentered(g, sprRevealedCard, MenuHelper.sprCardBack, Color.White, Constants.Width / 2f, CardY, Scale.X, Scale.Y, Scale.X > 0f);
            }

            SystemMessage ResultMessage = new SystemMessage(DrawResultMessage, Map.Symbols);
            ResultMessage.Draw(g, Map.fntMenuText);
        }

        public override void DoRead(ByteReader Reader)
        {
        }

        public override void DoWrite(ByteWriter Writer)
        {
        }
    }
}
