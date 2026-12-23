using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class ActionPanelSpellChoice : ActionPanelSorcererStreet
    {
        protected readonly string[] ArrayPromptLine;
        protected readonly int ChoiceCount;
        private readonly Player SpellUser;
        private readonly double AIStepSeconds;
        private double AITimer;
        public bool HoldsForConfirm { get; protected set; }

        protected ActionPanelSpellChoice(SorcererStreetMap Map, Player SpellUser, string Prompt, int ChoiceCount, bool CanCancel = true, double AIStepSeconds = 0.5)
            : base("Spell Choice", Map, CanCancel && SpellUser.IsPlayerControlled)
        {
            this.SpellUser = SpellUser;
            ArrayPromptLine = Prompt.Split('\n');
            this.ChoiceCount = ChoiceCount;
            this.AIStepSeconds = AIStepSeconds;
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!SpellUser.IsPlayerControlled)
            {
                int PreferredChoice = GetPreferredChoiceIndex();
                if (PreferredChoice < 0)
                {
                    PreferredChoice = 0;
                }
                if (PreferredChoice >= ChoiceCount)
                {
                    PreferredChoice = ChoiceCount - 1;
                }

                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer < AIStepSeconds)
                {
                    return;
                }

                AITimer = 0;
                if (ActionMenuCursor < PreferredChoice)
                {
                    ++ActionMenuCursor;
                    SorcererStreetAudio.PlayMenuCursor(Map);
                    return;
                }
                if (ActionMenuCursor > PreferredChoice)
                {
                    --ActionMenuCursor;
                    SorcererStreetAudio.PlayMenuCursor(Map);
                    return;
                }

                SorcererStreetAudio.PlayMenuConfirm(Map);
                Confirm(ActionMenuCursor);
                return;
            }

            if (ActiveInputManager.InputUpPressed() || ActiveInputManager.InputLeftPressed())
            {
                ActionMenuCursor = (ActionMenuCursor + ChoiceCount - 1) % ChoiceCount;
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (ActiveInputManager.InputDownPressed() || ActiveInputManager.InputRightPressed())
            {
                ActionMenuCursor = (ActionMenuCursor + 1) % ChoiceCount;
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (ActiveInputManager.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                Confirm(ActionMenuCursor);
            }
        }

        public void Confirm(int ChoiceIndex)
        {
            RemoveFromPanelList(this);
            Choose(ChoiceIndex);
        }

        protected virtual int GetPreferredChoiceIndex()
        {
            return 0;
        }

        protected abstract string GetChoiceLabel(int ChoiceIndex);
        protected abstract void Choose(int ChoiceIndex);

        protected override void OnCancelPanel()
        {
            SorcererStreetAudio.PlayMenuCancel(Map);
        }

        public override void DoRead(ByteReader BR)
        {
            throw new NotSupportedException("Spell choices are local-only.");
        }

        public override void DoWrite(ByteWriter BW)
        {
            throw new NotSupportedException("Spell choices are local-only.");
        }

        protected override ActionPanel Copy()
        {
            throw new NotSupportedException("Spell choices are local-only.");
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            float LineHeight = 36 * Ratio;
            int VisibleChoiceCount = Math.Min(8, ChoiceCount);
            int FirstVisibleChoice = Math.Max(0, Math.Min(ActionMenuCursor - VisibleChoiceCount / 2, ChoiceCount - VisibleChoiceCount));
            float WindowWidth = 600 * Ratio;
            float WindowHeight = LineHeight * (ArrayPromptLine.Length + VisibleChoiceCount) + 41 * Ratio;
            float WindowX = (Constants.Width - WindowWidth) / 2;
            float WindowY = Constants.Height - WindowHeight - 44 * Ratio;
            MenuHelper.DrawNamedBox(g, "Menu", new Vector2(WindowX, WindowY), Convert.ToInt32(WindowWidth), Convert.ToInt32(WindowHeight));

            float LineY = WindowY + 24 * Ratio;
            foreach (string PromptLine in ArrayPromptLine)
            {
                g.DrawString(Map.fntMenuText, PromptLine, new Vector2(WindowX + 40 * Ratio, LineY), Color.White);
                LineY += LineHeight;
            }

            for (int C = FirstVisibleChoice; C < FirstVisibleChoice + VisibleChoiceCount; C++)
            {
                g.DrawString(Map.fntMenuText, GetChoiceLabel(C), new Vector2(WindowX + 70 * Ratio, LineY), Color.White);
                if (C == ActionMenuCursor)
                {
                    MenuHelper.DrawFingerIcon(g, new Vector2(WindowX - 26 * Ratio, LineY), Ratio);
                }
                LineY += LineHeight;
            }
        }
    }
}
