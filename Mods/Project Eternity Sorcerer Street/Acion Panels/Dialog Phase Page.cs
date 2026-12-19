using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class DialogPhasePage
    {
        public readonly string SpeakerName;
        public readonly CharacterQuote Quote;

        public DialogPhasePage(string SpeakerName, CharacterQuote Quote)
        {
            this.SpeakerName = SpeakerName;
            this.Quote = Quote;
        }
    }
}
