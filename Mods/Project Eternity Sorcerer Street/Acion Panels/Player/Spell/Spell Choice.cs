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
        private readonly string Prompt;
        private readonly int ChoiceCount;
        private readonly Player SpellUser;
        private double AITimer;
        internal SpellCastFollowUp SpellFollowUp;
        public bool HoldsForConfirm { get; protected set; }

        protected ActionPanelSpellChoice(SorcererStreetMap Map, Player SpellUser, string Prompt, int ChoiceCount, bool CanCancel = true)
            : base("Spell Choice", Map, CanCancel)
        {
            this.SpellUser = SpellUser;
            this.Prompt = Prompt;
            this.ChoiceCount = ChoiceCount;
            if (ChoiceCount <= 0)
            {
                throw new ArgumentException("A spell choice requires at least one option.", nameof(ChoiceCount));
            }
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime GameTime)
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

                AITimer += GameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer < 0.5)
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
            if (ChoiceIndex < 0 || ChoiceIndex >= ChoiceCount)
            {
                throw new ArgumentOutOfRangeException(nameof(ChoiceIndex));
            }
            RemoveFromPanelList(this);
            if (SpellFollowUp == null)
            {
                Choose(ChoiceIndex);
                return;
            }

            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            SpellCastFollowUp PreviousFollowUp = Params.ActiveSpellFollowUp;
            Params.ActiveSpellFollowUp = SpellFollowUp;
            try
            {
                Choose(ChoiceIndex);
            }
            finally
            {
                Params.ActiveSpellFollowUp = PreviousFollowUp;
            }
            SpellFollowUp.ContinueAfterEffectChoice();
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
            float LineHeight = Map.fntMenuText.LineSpacing + 6;
            int VisibleChoiceCount = Math.Min(8, ChoiceCount);
            int FirstVisibleChoice = Math.Max(0, Math.Min(ActionMenuCursor - VisibleChoiceCount / 2, ChoiceCount - VisibleChoiceCount));
            int Width = Math.Min(Constants.Width - 32, 800);
            int Height = (int)(LineHeight * (VisibleChoiceCount + 2));
            int X = (Constants.Width - Width) / 2;
            int Y = Constants.Height - Height - 24;
            MenuHelper.DrawBorderlessBox(g, new Vector2(X, Y), Width, Height);
            g.DrawStringMiddleAligned(Map.fntMenuText, Prompt, new Vector2(Constants.Width / 2, Y + LineHeight / 2), Color.White);
            for (int C = FirstVisibleChoice; C < FirstVisibleChoice + VisibleChoiceCount; C++)
            {
                string Cursor = "  ";
                if (C == ActionMenuCursor)
                {
                    Cursor = "> ";
                }

                g.DrawString(Map.fntMenuText, Cursor + GetChoiceLabel(C), new Vector2(X + 16, Y + LineHeight * (C - FirstVisibleChoice + 1)), Color.White);
            }
        }
    }
}
