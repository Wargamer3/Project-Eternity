using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Keeps the portraits of the characters loaded for the whole match, so a character who speaks again reads no file.
    /// </summary>
    public sealed class QuotePortraits
    {
        private readonly SorcererStreetMap Map;
        private readonly List<QuotePlayback> ListLoadedPortrait;

        public QuotePortraits(SorcererStreetMap Map)
        {
            this.Map = Map;
            ListLoadedPortrait = new List<QuotePlayback>();
        }

        public void Preload(Player Speaker)
        {
            if (!ActionPanelDialogPhase.CanShowQuotes(Map) || !ActionPanelDialogPhase.CanSpeak(Speaker))
            {
                return;
            }

            foreach (QuoteSet CharacterQuotes in Speaker.Inventory.Character.Character.ArrayBaseQuoteSet)
            {
                foreach (QuoteSetMap MapQuotes in CharacterQuotes.ListMapQuote)
                {
                    foreach (QuoteSetVersus OpponentQuotes in MapQuotes.ListQuoteVersus)
                    {
                        PreloadPortraits(OpponentQuotes.ListQuote);
                    }
                }
            }
        }

        private void PreloadPortraits(List<CharacterQuote> ListQuote)
        {
            foreach (CharacterQuote PreloadedQuote in ListQuote)
            {
                if (!IsPortraitLoaded(PreloadedQuote))
                {
                    LoadPortrait(PreloadedQuote).LoadResources(GameScreen.GraphicsDevice);
                }
            }
        }

        private bool IsPortraitLoaded(CharacterQuote SpokenQuote)
        {
            foreach (QuotePlayback LoadedPortrait in ListLoadedPortrait)
            {
                if (UsesPortrait(LoadedPortrait, SpokenQuote))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool UsesPortrait(QuotePlayback LoadedPortrait, CharacterQuote SpokenQuote)
        {
            return LoadedPortrait.SourcePortraitPath == SpokenQuote.PortraitPath && LoadedPortrait.SourceAnimationPath == SpokenQuote.AnimationPath;
        }

        private QuotePlayback LoadPortrait(CharacterQuote SpokenQuote)
        {
            QuotePlayback NewPortrait = new QuotePlayback(Map.Content, SpokenQuote.PortraitPath, SpokenQuote.AnimationPath, Map.DicDialogueTimelineByType);
            ListLoadedPortrait.Add(NewPortrait);
            return NewPortrait;
        }

        public QuotePlayback StartPortrait(CharacterQuote SpokenQuote)
        {
            foreach (QuotePlayback LoadedPortrait in ListLoadedPortrait)
            {
                if (UsesPortrait(LoadedPortrait, SpokenQuote))
                {
                    LoadedPortrait.Restart();
                    return LoadedPortrait;
                }
            }

            return LoadPortrait(SpokenQuote);
        }

        public void Unload()
        {
            foreach (QuotePlayback LoadedPortrait in ListLoadedPortrait)
            {
                LoadedPortrait.Unload();
            }

            ListLoadedPortrait.Clear();
        }
    }
}
