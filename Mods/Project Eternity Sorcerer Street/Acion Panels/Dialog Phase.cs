using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelDialogPhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "DialogPhase";
        private const double AIRevealTime = 40d / 60d;
        private const double AICloseTime = 80d / 60d;
        private const int RevealFramesPerCharacter = 2;

        private Player Speaker;
        private Player Opponent;
        private List<DialogPhasePage> ListPage;
        private bool ClosesOnComputerTurn;
        private int PageIndex;
        private List<QuotePlayback> ListLoadedPortrait;
        private QuotePlayback PlayingQuote;
        private string ShownText;
        private double ElapsedSeconds;
        private bool QuoteRevealed;
        private double RevealFrames;
        private double ConfirmWaitFrames;

        public ActionPanelDialogPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
            ShownText = string.Empty;
            ListPage = new List<DialogPhasePage>();
            ListLoadedPortrait = new List<QuotePlayback>();
        }

        private ActionPanelDialogPhase(SorcererStreetMap Map, Player Speaker, Player Opponent, CharacterQuote SelectedQuote)
            : this(Map)
        {
            this.Speaker = Speaker;
            this.Opponent = Opponent;
            ListPage.Add(new DialogPhasePage(Speaker.Inventory.Character.Character.Name, SelectedQuote));
            ClosesOnComputerTurn = true;
        }

        public ActionPanelDialogPhase(SorcererStreetMap Map, List<DialogPhasePage> ListPage)
            : this(Map)
        {
            this.ListPage.AddRange(ListPage);
        }

        public static bool CanShowQuotes(SorcererStreetMap Map)
        {
            return Map.Content != null && Map.fntDefaultText != null && !Map.IsServer && !Map.IsOnlineClient && Map.OnlineServer == null;
        }

        public static bool CanSpeak(Player Speaker)
        {
            return Speaker != null && Speaker.Inventory != null && Speaker.Inventory.Character != null && Speaker.Inventory.Character.Character != null;
        }

        public static bool ShowQuote(SorcererStreetMap Map, Player Speaker, QuoteSet Quotes, Player Opponent = null)
        {
            ActionPanelDialogPhase Dialog = GetQuotePanel(Map, Speaker, Quotes, Opponent);
            if (Dialog == null)
            {
                return false;
            }

            Map.ListActionMenuChoice.AddToPanelListAndSelect(Dialog);
            return true;
        }

        public static ActionPanelDialogPhase GetQuotePanel(SorcererStreetMap Map, Player Speaker, QuoteSet Quotes, Player Opponent = null)
        {
            PlayerCharacter Character = Speaker.Inventory.Character.Character;
            int MapQuoteIndex = Character.ListQuoteSetMapName.IndexOf(Map.MapName) + 1;
            int OpponentQuoteIndex = 0;
            if (CanSpeak(Opponent))
            {
                OpponentQuoteIndex = Character.ListQuoteSetVersusName.IndexOf(Opponent.Inventory.Character.Character.Name) + 1;
            }

            if (MapQuoteIndex > 0 && MapQuoteIndex < Quotes.ListMapQuote.Count)
            {
                ActionPanelDialogPhase MapDialog = GetQuotePanel(Map, Speaker, Opponent, Quotes.ListMapQuote[MapQuoteIndex], OpponentQuoteIndex);
                if (MapDialog != null)
                {
                    return MapDialog;
                }
            }

            return GetQuotePanel(Map, Speaker, Opponent, Quotes.ListMapQuote[0], OpponentQuoteIndex);
        }

        private static ActionPanelDialogPhase GetQuotePanel(SorcererStreetMap Map, Player Speaker, Player Opponent, QuoteSetMap MapQuotes, int OpponentQuoteIndex)
        {
            if (OpponentQuoteIndex > 0 && OpponentQuoteIndex < MapQuotes.ListQuoteVersus.Count)
            {
                ActionPanelDialogPhase OpponentDialog = GetQuotePanel(Map, Speaker, Opponent, MapQuotes.ListQuoteVersus[OpponentQuoteIndex]);
                if (OpponentDialog != null)
                {
                    return OpponentDialog;
                }
            }

            return GetQuotePanel(Map, Speaker, Opponent, MapQuotes.ListQuoteVersus[0]);
        }

        private static ActionPanelDialogPhase GetQuotePanel(SorcererStreetMap Map, Player Speaker, Player Opponent, QuoteSetVersus OpponentQuotes)
        {
            List<int> ListQuoteIndex = new List<int>();
            for (int Q = 0; Q < OpponentQuotes.ListQuote.Count; Q++)
            {
                if (!string.IsNullOrWhiteSpace(OpponentQuotes.ListQuote[Q].Text))
                {
                    ListQuoteIndex.Add(Q);
                }
            }

            if (ListQuoteIndex.Count == 0)
            {
                return null;
            }

            int QuoteIndex = ListQuoteIndex[0];
            if (ListQuoteIndex.Count > 1)
            {
                QuoteIndex = ListQuoteIndex[RandomHelper.Next(ListQuoteIndex.Count)];
            }

            return new ActionPanelDialogPhase(Map, Speaker, Opponent, OpponentQuotes.ListQuote[QuoteIndex]);
        }

        public override void OnSelect()
        {
            ShowPage(0);
        }

        private void ShowPage(int NewPageIndex)
        {
            PageIndex = NewPageIndex;
            CharacterQuote ActivePage = ListPage[PageIndex].Quote;
            ShownText = GetShownText(ActivePage.Text);
            if (PlayingQuote != null)
            {
                PlayingQuote.StopSounds();
            }

            PlayingQuote = GetPagePortrait(ActivePage);
            PlayingQuote.PlayVoice(ActivePage.VoicePath);
            ElapsedSeconds = 0;
            QuoteRevealed = false;
            RevealFrames = 0;
            ConfirmWaitFrames = 0;
        }

        private QuotePlayback GetPagePortrait(CharacterQuote ActivePage)
        {
            foreach (QuotePlayback LoadedPortrait in ListLoadedPortrait)
            {
                if (LoadedPortrait.SourcePortraitPath == ActivePage.PortraitPath && LoadedPortrait.SourceAnimationPath == ActivePage.AnimationPath)
                {
                    LoadedPortrait.Restart();
                    return LoadedPortrait;
                }
            }

            QuotePlayback NewPortrait = new QuotePlayback(Map.Content, ActivePage.PortraitPath, ActivePage.AnimationPath, Map.DicDialogueTimelineByType);
            ListLoadedPortrait.Add(NewPortrait);
            return NewPortrait;
        }

        private string GetShownText(string QuoteText)
        {
            Player NamedSelf = Speaker;
            if (NamedSelf == null)
            {
                NamedSelf = Map.GetStoryPlayer();
            }

            string QuoteTextWithNames = QuoteText.Replace("{{Player:Self}}", NamedSelf.Name);
            if (Opponent != null)
            {
                QuoteTextWithNames = QuoteTextWithNames.Replace("{{Player:Opponent}}", Opponent.Name);
            }

            if (Speaker != null)
            {
                foreach (Player Teammate in Map.ListPlayer)
                {
                    if (Teammate != Speaker && Teammate.TeamIndex == Speaker.TeamIndex)
                    {
                        QuoteTextWithNames = QuoteTextWithNames.Replace("{{Player:Ally}}", Teammate.Name);
                        break;
                    }
                }

                BattleCreatureInfo InvaderCreature = Map.GlobalSorcererStreetBattleContext.InvaderCreature;
                BattleCreatureInfo DefenderCreature = Map.GlobalSorcererStreetBattleContext.DefenderCreature;
                if (InvaderCreature != null && DefenderCreature != null && InvaderCreature.Creature != null && DefenderCreature.Creature != null)
                {
                    if (InvaderCreature.Owner == Speaker)
                    {
                        QuoteTextWithNames = QuoteTextWithNames.Replace("{{Creature:Self}}", InvaderCreature.Creature.Name).Replace("{{Creature:Opponent}}", DefenderCreature.Creature.Name);
                    }
                    else if (DefenderCreature.Owner == Speaker)
                    {
                        QuoteTextWithNames = QuoteTextWithNames.Replace("{{Creature:Self}}", DefenderCreature.Creature.Name).Replace("{{Creature:Opponent}}", InvaderCreature.Creature.Name);
                    }
                }
            }

            return QuoteTextWithNames;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            PlayingQuote.Update(gameTime);
            ElapsedSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (QuoteRevealed)
            {
                ConfirmWaitFrames += gameTime.ElapsedGameTime.TotalSeconds * Timeline.FramesPerSeconds;
            }
            else
            {
                RevealFrames += gameTime.ElapsedGameTime.TotalSeconds * Timeline.FramesPerSeconds;
                QuoteRevealed = RevealFrames >= ShownText.Length * RevealFramesPerCharacter;
            }

            bool ComputerTurn = !Map.ListPlayer[Map.ActivePlayerIndex].IsPlayerControlled;
            if (ClosesOnComputerTurn && ComputerTurn)
            {
                if (ElapsedSeconds >= AIRevealTime)
                {
                    QuoteRevealed = true;
                }

                if (ElapsedSeconds >= AICloseTime && !PlayingQuote.IsPlaying)
                {
                    CloseActivePage();
                }
                return;
            }

            if (GetConfirmPressed(ComputerTurn))
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                if (QuoteRevealed)
                {
                    CloseActivePage();
                }
                else
                {
                    QuoteRevealed = true;
                }
            }
        }

        private bool GetConfirmPressed(bool ComputerTurn)
        {
            if (ComputerTurn)
            {
                return InputHelper.InputConfirmPressed();
            }

            return ActiveInputManager.InputConfirmPressed();
        }

        private void CloseActivePage()
        {
            if (PageIndex + 1 < ListPage.Count)
            {
                ShowPage(PageIndex + 1);
                return;
            }

            foreach (QuotePlayback LoadedPortrait in ListLoadedPortrait)
            {
                LoadedPortrait.Unload();
            }

            ListLoadedPortrait.Clear();
            RemoveFromPanelList(this);
        }

        public override void DoRead(ByteReader BR)
        {
            int SpeakerIndex = BR.ReadInt32();
            if (SpeakerIndex >= 0)
            {
                Speaker = Map.ListPlayer[SpeakerIndex];
            }

            int OpponentIndex = BR.ReadInt32();
            if (OpponentIndex >= 0)
            {
                Opponent = Map.ListPlayer[OpponentIndex];
            }

            ClosesOnComputerTurn = BR.ReadBoolean();

            int PageCount = BR.ReadInt32();
            for (int P = 0; P < PageCount; ++P)
            {
                string PageSpeakerName = BR.ReadString();
                CharacterQuote NewQuote = new CharacterQuote(BR.ReadString());
                NewQuote.PortraitPath = BR.ReadString();
                NewQuote.VoicePath = BR.ReadString();
                NewQuote.AnimationPath = BR.ReadString();
                ListPage.Add(new DialogPhasePage(PageSpeakerName, NewQuote));
            }
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(Map.ListPlayer.IndexOf(Speaker));
            BW.AppendInt32(Map.ListPlayer.IndexOf(Opponent));
            BW.AppendBoolean(ClosesOnComputerTurn);

            BW.AppendInt32(ListPage.Count);
            foreach (DialogPhasePage SentPage in ListPage)
            {
                BW.AppendString(SentPage.SpeakerName);
                BW.AppendString(SentPage.Quote.Text);
                BW.AppendString(SentPage.Quote.PortraitPath);
                BW.AppendString(SentPage.Quote.VoicePath);
                BW.AppendString(SentPage.Quote.AnimationPath);
            }
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelDialogPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            Vector2 Scale = new Vector2(Constants.Width / 1280f, Constants.Height / 720f);
            int VisibleCharacterCount = ShownText.Length;
            if (!QuoteRevealed)
            {
                VisibleCharacterCount = Convert.ToInt32(Math.Min(ShownText.Length, Math.Floor(RevealFrames / RevealFramesPerCharacter)));
            }

            Map.DialogBox.Draw(g, Vector2.Zero, Scale, ListPage[PageIndex].SpeakerName, ShownText, VisibleCharacterCount, Color.White, 1f);
            if (QuoteRevealed)
            {
                Map.DialogBox.DrawConfirmCursor(g, Vector2.Zero, Scale, ConfirmWaitFrames, Color.White, 1f);
            }

            if (PlayingQuote.HasPortrait)
            {
                PlayingQuote.DrawPortrait(g, new Rectangle(0, 0, Constants.Width, Constants.Height), SpriteEffects.None);
                return;
            }

            if (Speaker == null)
            {
                return;
            }

            g.End();
            g.Begin();

            Matrix Projection = Matrix.CreateOrthographicOffCenter(0, Constants.Width, Constants.Height, 0, 300, -300);
            if (g.GraphicsDevice.UseHalfPixelOffset)
            {
                Projection = Matrix.CreateTranslation(-0.5f, -0.5f, 0) * Projection;
            }

            g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            g.GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
            g.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
            ProjectEternity.Core.Rendering.Animated3DModel ActiveGltf = Speaker.GamePiece.UnitGltfModel;
            if (ActiveGltf != null)
            {
                SorcererStreetGltf.Draw(ActiveGltf, SorcererStreetGltf.Portrait(7f, 150, 2000), SorcererStreetGltf.PortraitProjection(-300, 300), Matrix.CreateScale(1f, 1f, -1f));
            }
            g.End();
            g.Begin();
        }
    }
}
