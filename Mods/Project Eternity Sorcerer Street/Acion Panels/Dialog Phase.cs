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
    /// <summary>
    /// A dialogue box over the board: a character's quote, or the pages a map script gives to a speaker who may not be a player.
    /// Each page shows its text with its portrait animation and voice.
    /// </summary>
    public class ActionPanelDialogPhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "DialogPhase";
        private const double AIRevealTime = 40d / 60d;
        private const double AICloseTime = 80d / 60d;

        private string SpeakerName;
        // The player whose board model stands in for a page without a portrait. A speaker who is not a player has none.
        private Player Speaker;
        private List<CharacterQuote> ListPage;
        // A character's quote closes by itself on a computer player's turn. A map script's dialogue waits for the human player.
        private bool ClosesOnComputerTurn;
        private int PageIndex;
        private QuotePlayback PlayingQuote;
        private DynamicText Text;
        private double ElapsedSeconds;
        private bool QuoteRevealed;

        public ActionPanelDialogPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
            SpeakerName = string.Empty;
            ListPage = new List<CharacterQuote>();
        }

        private ActionPanelDialogPhase(SorcererStreetMap Map, Player Speaker, CharacterQuote SelectedQuote)
            : this(Map)
        {
            this.Speaker = Speaker;
            SpeakerName = Speaker.Inventory.Character.Character.Name;
            ListPage.Add(SelectedQuote);
            ClosesOnComputerTurn = true;
        }

        public ActionPanelDialogPhase(SorcererStreetMap Map, string SpeakerName, List<CharacterQuote> ListPage)
            : this(Map)
        {
            this.SpeakerName = SpeakerName;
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
                ActionPanelDialogPhase MapDialog = GetQuotePanel(Map, Speaker, Quotes.ListMapQuote[MapQuoteIndex], OpponentQuoteIndex);
                if (MapDialog != null)
                {
                    return MapDialog;
                }
            }

            return GetQuotePanel(Map, Speaker, Quotes.ListMapQuote[0], OpponentQuoteIndex);
        }

        private static ActionPanelDialogPhase GetQuotePanel(SorcererStreetMap Map, Player Speaker, QuoteSetMap MapQuotes, int OpponentQuoteIndex)
        {
            if (OpponentQuoteIndex > 0 && OpponentQuoteIndex < MapQuotes.ListQuoteVersus.Count)
            {
                ActionPanelDialogPhase OpponentDialog = GetQuotePanel(Map, Speaker, MapQuotes.ListQuoteVersus[OpponentQuoteIndex]);
                if (OpponentDialog != null)
                {
                    return OpponentDialog;
                }
            }

            return GetQuotePanel(Map, Speaker, MapQuotes.ListQuoteVersus[0]);
        }

        private static ActionPanelDialogPhase GetQuotePanel(SorcererStreetMap Map, Player Speaker, QuoteSetVersus OpponentQuotes)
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

            return new ActionPanelDialogPhase(Map, Speaker, OpponentQuotes.ListQuote[QuoteIndex]);
        }

        public override void OnSelect()
        {
            Text = new DynamicText();
            Text.TextMaxWidthInPixel = 740;
            Text.LineHeight = Map.fntDefaultText.LineSpacing;
            Text.ListProcessor.Add(new RegularTextProcessor(Text, Map.fntDefaultText));
            IconProcessor IconParser = new IconProcessor(Text);
            Text.ListProcessor.Add(IconParser);
            Text.ListProcessor.Add(new PlayerNameProcessor(Text, Map.fntDefaultText, Map));
            Text.SetDefaultProcessor(new DefaultTextProcessor(Text, Map.fntDefaultText));
            Text.Load(Map.Content);
            if (Map.Symbols != null)
            {
                Card.PreloadIcons(IconParser, Map.Symbols);
            }
            ShowPage(0);
        }

        private void ShowPage(int NewPageIndex)
        {
            PageIndex = NewPageIndex;
            CharacterQuote ActivePage = ListPage[PageIndex];
            Text.ParseText(ActivePage.Text);
            PlayingQuote = new QuotePlayback(Map.Content, ActivePage.PortraitPath, ActivePage.VoicePath, ActivePage.AnimationPath);
            ElapsedSeconds = 0;
            QuoteRevealed = false;
        }

        public override void DoUpdate(GameTime GameTime)
        {
            Text.Update(GameTime);
            PlayingQuote.Update(GameTime);
            ElapsedSeconds += GameTime.ElapsedGameTime.TotalSeconds;
            bool ComputerTurn = !Map.ListPlayer[Map.ActivePlayerIndex].IsPlayerControlled;
            if (ClosesOnComputerTurn && ComputerTurn)
            {
                QuoteRevealed = ElapsedSeconds >= AIRevealTime;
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

        // On a computer player's turn, the local player reads and confirms a map script's dialogue.
        private bool GetConfirmPressed(bool ComputerTurn)
        {
            if (ComputerTurn)
            {
                return InputHelper.InputConfirmPressed();
            }

            return ActiveInputManager.InputConfirmPressed();
        }

        // Shows the next page, or closes the dialogue after its last page.
        private void CloseActivePage()
        {
            PlayingQuote.Unload();
            if (PageIndex + 1 < ListPage.Count)
            {
                ShowPage(PageIndex + 1);
                return;
            }

            RemoveFromPanelList(this);
        }

        public override void DoRead(ByteReader BR)
        {
            int SpeakerIndex = BR.ReadInt32();
            if (SpeakerIndex >= 0)
            {
                Speaker = Map.ListPlayer[SpeakerIndex];
            }

            SpeakerName = BR.ReadString();
            ClosesOnComputerTurn = BR.ReadBoolean();
            int PageCount = BR.ReadInt32();
            for (int P = 0; P < PageCount; ++P)
            {
                CharacterQuote NewPage = new CharacterQuote(BR.ReadString());
                NewPage.PortraitPath = BR.ReadString();
                NewPage.VoicePath = BR.ReadString();
                NewPage.AnimationPath = BR.ReadString();
                ListPage.Add(NewPage);
            }
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(Map.ListPlayer.IndexOf(Speaker));
            BW.AppendString(SpeakerName);
            BW.AppendBoolean(ClosesOnComputerTurn);
            BW.AppendInt32(ListPage.Count);
            foreach (CharacterQuote ActivePage in ListPage)
            {
                BW.AppendString(ActivePage.Text);
                BW.AppendString(ActivePage.PortraitPath);
                BW.AppendString(ActivePage.VoicePath);
                BW.AppendString(ActivePage.AnimationPath);
            }
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelDialogPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Scale = 1.4f;
            int TextboxWidth = 700;
            g.Draw(Map.sprPortraitStart, new Vector2(0, (int)(Constants.Height - Map.sprPortraitStart.Height * Scale)), null, Color.White, 0f, Vector2.Zero, Scale, SpriteEffects.None, 1f);
            g.Draw(Map.sprPortraitMiddle, new Rectangle((int)(Map.sprPortraitStart.Width * Scale - Scale), (int)(Constants.Height - Map.sprPortraitMiddle.Height * Scale), (int)(TextboxWidth * Scale), (int)(Map.sprPortraitMiddle.Height * Scale)), null, Color.White, 0f, Vector2.Zero,
                SpriteEffects.None, 1f);
            g.Draw(Map.sprPortraitEnd, new Vector2((Map.sprPortraitStart.Width + TextboxWidth) * Scale - 3 * Scale, (int)(Constants.Height - Map.sprPortraitEnd.Height * Scale)), null, Color.White, 0f, Vector2.Zero, Scale, SpriteEffects.None, 1f);
            g.DrawString(Map.fntFinlanderFont, SpeakerName, new Vector2(370 * Scale, Constants.Height - 230 * Scale), Color.White);
            if (QuoteRevealed)
            {
                Text.Draw(g, new Vector2(350 * Scale, Constants.Height - 170 * Scale));
            }

            if (PlayingQuote.HasPortrait)
            {
                PlayingQuote.DrawPortrait(g, new Rectangle(24, Constants.Height - 264, 228, 256), SpriteEffects.None);
                return;
            }

            if (Speaker == null)
            {
                return;
            }

            g.End();
            g.Begin();

            Matrix Projection = Matrix.CreateOrthographicOffCenter(0, Constants.Width, Constants.Height, 0, 300, -300);
            // DirectX 11 leaves UseHalfPixelOffset off. The XNA -0.5 shift samples each tile on a texel edge.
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
            else
            {
                AnimatedModelTransparent ActiveModel = Speaker.GamePiece.Unit3DModel;
                if (ActiveModel != null)
                {
                    ActiveModel.Draw3D(g.GraphicsDevice, Matrix.CreateRotationZ(MathHelper.ToRadians(180)) * Matrix.CreateRotationY(MathHelper.ToRadians(180)) * Matrix.CreateScale(7f) * Matrix.CreateTranslation(150, 2000, 0), Projection, Matrix.Identity);
                }
            }
            g.End();
            g.Begin();
        }
    }
}
