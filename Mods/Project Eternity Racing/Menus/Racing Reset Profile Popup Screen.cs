using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The profile options' ResetProfile pop-up, RESET PROFILE, with its warning and its taller band, centred at 0.5387 of the screen and opening to
    /// 0.3102 of its height. Yes deletes the player's profile, its options, race records, career and garage, as InitNewPlayerProfile starts a new
    /// one; the options take the new profile's defaults and the menus' sounds their volumes, and the pop-up closes the profile and options scenes
    /// with it, back to the main menu. No keeps the profile.
    /// </summary>
    public sealed class RacingResetProfilePopupScreen : GameScreen
    {
        private const string TitleText = "RESET PROFILE";
        private const string WarningText = "This will delete all saved progress.  Are you sure?";
        private const string ProfileFolder = "User data/Profiles/Racing/";

        private readonly RacingOptionsScreen OptionsScreen;
        private readonly RacingProfileOptionsScreen ProfileScreen;
        private readonly RacingMenuArt Art;
        private readonly RacingMenuSounds Sounds;
        private readonly RacingOptions Options;
        private RacingMenuConfirmPopup Popup;

        public RacingResetProfilePopupScreen(RacingOptionsScreen OptionsScreen, RacingProfileOptionsScreen ProfileScreen, RacingMenuArt Art, RacingMenuSounds Sounds,
            RacingOptions Options)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.OptionsScreen = OptionsScreen;
            this.ProfileScreen = ProfileScreen;
            this.Art = Art;
            this.Sounds = Sounds;
            this.Options = Options;
        }

        public override void Load()
        {
            RacingMenuCurve BandHeightCurve = new RacingMenuCurve().AddUserKey(-0.00161f, 0f, 1.0111f).AddKey(0.34839f, 0.3102f);
            Rectangle WarningBox = new Rectangle(234, 291, 812, 96);
            Popup = new RacingMenuConfirmPopup(Art, Sounds, TitleText, WarningText, 0.5387f, BandHeightCurve, 0.321525f, 0.55411f, 0.615725f, WarningBox);
            Popup.Open();
        }

        public override void Update(GameTime gameTime)
        {
            Popup.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            if (!Popup.IsClosed())
            {
                return;
            }

            RemoveScreen(this);
            if (!Popup.IsYesChosen)
            {
                return;
            }

            string ProfilePath = ContentPaths.GetUserPath(ProfileFolder);
            if (Directory.Exists(ProfilePath))
            {
                Directory.Delete(ProfilePath, true);
            }

            Options.CopyOptions(new RacingOptions());
            Sounds.ApplyVolumes(Options);
            RemoveScreen(ProfileScreen);
            RemoveScreen(OptionsScreen);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Popup.Draw(g);
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
