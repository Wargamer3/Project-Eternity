using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The race HUD of one view, for the ship it watches, as the original opens its RaceHud scene for each player. Each widget is drawn in its own
    /// batch, moved to its place in a split view; the opponents' labels follow the view's camera within the view. A split screen shows the radar
    /// map once, across the middle of the screen, as its split place, which no player moves, puts it: the first view draws it.
    /// </summary>
    public class RaceViewHud
    {
        private static readonly RaceHudWidgetPlacement ClockPlacement = new RaceHudWidgetPlacement(0.15f, 0.74f, 0.08f, 0.15f, 0.74f, 0.08f);
        private static readonly RaceHudWidgetPlacement PointsPlacement = new RaceHudWidgetPlacement(0.13f, 0.08f, 0.28f, 0.13f, 0.09f, 0.01f);
        private static readonly RaceHudWidgetPlacement MapPlacement = new RaceHudWidgetPlacement(0.21f, 0.07f, 0.56f, 0.24f, 0.09f, 0.5733f);
        private static readonly RaceHudWidgetPlacement SpeedPlacement = new RaceHudWidgetPlacement(0.1687f, 0.72f, 0.63f, 0.1487f, 0.72f, 0.385f);
        private static readonly RaceHudWidgetPlacement WeaponPlacement = new RaceHudWidgetPlacement(0.114f, 0.795f, 0.622f, 0.104f, 0.795f, 0.371f);

        private readonly RaceView View;
        private readonly RaceStandings Standings;
        private readonly RacingOptions Options;
        private readonly RaceClockHud ClockHud;
        private readonly SpeedDisplayHud SpeedHud;
        private readonly WeaponHud HeldWeaponHud;
        private readonly RaceAlertsHud AlertsHud;
        private readonly CombatPointsHud PointsHud;
        private readonly MiniMapHud MapHud;
        private readonly UserNamesHud NamesHud;
        private readonly StartCountdownHud CountdownHud;
        private readonly RaceStartMessageHud StartMessageHud;
        /// <summary>
        /// The vampire or knockout race's messages, null in the other modes.
        /// </summary>
        private readonly VampireRaceHud ActiveVampireRaceHud;
        private readonly KnockoutRaceHud ActiveKnockoutRaceHud;

        /// <param name="ActiveVampireRace">The vampire race, or null in the other modes.</param>
        /// <param name="ActiveKnockoutRace">The knockout race, or null in the other modes.</param>
        public RaceViewHud(RaceView View, RaceStandings Standings, RaceWeapons Weapons, RaceHudArt HudArt, RacingOptions Options, RacingMap.RaceModes RaceMode,
            RaceTrackScenery TrackScenery, RaceTrackLayout Layout, Texture2D sprTrackPicture, VampireRace ActiveVampireRace, KnockoutRace ActiveKnockoutRace)
        {
            this.View = View;
            this.Standings = Standings;
            this.Options = Options;
            ClockHud = new RaceClockHud(Standings);
            SpeedHud = new SpeedDisplayHud();
            HeldWeaponHud = new WeaponHud();
            AlertsHud = new RaceAlertsHud(ActiveKnockoutRace);
            PointsHud = new CombatPointsHud(HudArt);
            MapHud = new MiniMapHud(Standings, Weapons.MiniMapBlasts, TrackScenery, Layout, sprTrackPicture);
            NamesHud = new UserNamesHud(Standings);
            CountdownHud = new StartCountdownHud(Standings.Countdown);
            StartMessageHud = new RaceStartMessageHud(RaceMode);
            ActiveVampireRaceHud = null;
            if (ActiveVampireRace != null)
            {
                ActiveVampireRaceHud = new VampireRaceHud(ActiveVampireRace, Standings, Weapons);
            }

            ActiveKnockoutRaceHud = null;
            if (ActiveKnockoutRace != null)
            {
                ActiveKnockoutRaceHud = new KnockoutRaceHud(ActiveKnockoutRace, Standings);
            }

            ApplyOptions();
        }

        /// <summary>
        /// The speed display's unit and the opponents' labels follow the player's options, as the original's SetHUDDisplays gives them to the widgets.
        /// The radar map and the alerts read the options as they draw.
        /// </summary>
        public void ApplyOptions()
        {
            SpeedHud.SetSpeedUnit(Options.SpeedUnit);
            NamesHud.SetOpponentLabels(Options.OpponentLabel);
        }

        /// <summary>
        /// Call after the standings' update.
        /// </summary>
        public void UpdateProgress(float DeltaTime)
        {
            RaceProgress WatchedProgress = Standings.GetRaceProgress(View.WatchedShip);
            StartMessageHud.Update(DeltaTime);
            ClockHud.Update(DeltaTime, WatchedProgress);
            SpeedHud.Update(DeltaTime, WatchedProgress);
            AlertsHud.Update(DeltaTime, WatchedProgress);
            PointsHud.Update(DeltaTime, WatchedProgress);
        }

        /// <summary>
        /// Call after the knockout race's update.
        /// </summary>
        public void UpdateKnockoutRace(float DeltaTime)
        {
            if (ActiveKnockoutRaceHud != null)
            {
                ActiveKnockoutRaceHud.Update(DeltaTime, View.WatchedShip);
            }
        }

        /// <summary>
        /// Call after the ships and the weapons have moved.
        /// </summary>
        public void UpdateNames(float DeltaTime)
        {
            NamesHud.Update(DeltaTime, Standings.GetRaceProgress(View.WatchedShip), View.Camera, View.GetHudBounds());
        }

        /// <summary>
        /// Call after the vampire race's update, while the race is on.
        /// </summary>
        public void UpdateVampireRace(float DeltaTime)
        {
            if (ActiveVampireRaceHud != null)
            {
                ActiveVampireRaceHud.Update(DeltaTime, View.WatchedShip);
            }
        }

        /// <summary>
        /// Draws in sprite batches of its own: call it between batches.
        /// </summary>
        public void Draw(CustomSpriteBatch g, RaceHudArt HudArt, float MaterialTime)
        {
            RaceProgress WatchedProgress = Standings.GetRaceProgress(View.WatchedShip);
            if (ActiveVampireRaceHud != null)
            {
                HudArt.Begin(g, MaterialTime, View.GetSceneLabelTransform(RaceHudLayout.ReferenceHeight / 3f));
                ActiveVampireRaceHud.Draw(g, HudArt.RegularFont, View.WatchedShip);
                g.End();
            }

            if (ActiveKnockoutRaceHud != null)
            {
                HudArt.Begin(g, MaterialTime, View.GetSceneLabelTransform(RaceHudLayout.ReferenceHeight / 3f));
                ActiveKnockoutRaceHud.Draw(g, HudArt.RegularFont, View.WatchedShip);
                g.End();
            }

            HudArt.Begin(g, MaterialTime, Matrix.Identity);
            NamesHud.Draw(g, HudArt);
            g.End();

            HudArt.Begin(g, MaterialTime, View.GetSceneLabelTransform(RaceHudLayout.ReferenceHeight / 5f));
            StartMessageHud.Draw(g, HudArt.RegularFont);
            g.End();

            if (Options.IsMiniMapOn && View.ViewIndex == 0)
            {
                HudArt.Begin(g, MaterialTime, View.GetWidgetTransform(MapPlacement));
                MapHud.Draw(g, HudArt, WatchedProgress);
                g.End();
            }

            HudArt.Begin(g, MaterialTime, View.GetWidgetTransform(ClockPlacement));
            ClockHud.Draw(g, HudArt, WatchedProgress);
            g.End();

            HudArt.Begin(g, MaterialTime, View.GetSceneLabelTransform(RaceClockHud.LapsToGoCenterY));
            ClockHud.DrawLapsToGo(g, HudArt, WatchedProgress);
            g.End();

            HudArt.Begin(g, MaterialTime, View.GetWidgetTransform(SpeedPlacement));
            SpeedHud.Draw(g, HudArt, WatchedProgress);
            g.End();

            HudArt.Begin(g, MaterialTime, View.GetWidgetTransform(WeaponPlacement));
            HeldWeaponHud.Draw(g, HudArt, WatchedProgress);
            g.End();

            if (Options.IsAlertsOn)
            {
                HudArt.Begin(g, MaterialTime, View.GetSceneLabelTransform(RaceAlertsHud.MessageCenterY));
                AlertsHud.Draw(g, HudArt, WatchedProgress);
                g.End();
            }

            HudArt.Begin(g, MaterialTime, View.GetWidgetTransform(PointsPlacement));
            PointsHud.Draw(g, HudArt, WatchedProgress);
            g.End();

            HudArt.Begin(g, MaterialTime, View.GetSceneLabelTransform(StartCountdownHud.LabelCenterY));
            CountdownHud.Draw(g, HudArt);
            g.End();
        }
    }
}
