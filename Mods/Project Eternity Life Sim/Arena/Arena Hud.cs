using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The match on screen: the controls, each team's points and eggs, the state of each outpost, the watched body's health,
    // egg or return to base, its deployable and the enemies its team's radars see, the winner, and a crosshair.
    public static class ArenaHud
    {
        public static void Draw(CustomSpriteBatch g, ArenaSession Session, PlayerCharacter Watched)
        {
            ArenaMatch Match = Session.Match;
            TextHelper.DrawText(g, "Left click / LB swing | WASD move | Shift run | Space jump | Hold RMB look/strafe | V eyes/behind | Z/X choose/place", new Vector2(40, 20), Color.LightGray);
            string Scores = string.Empty;
            foreach (ArenaTeam ActiveTeam in Match.ListTeam)
            {
                Scores += ActiveTeam.Name + " " + ActiveTeam.Points + "/" + Match.PointsToWin + " (" + ActiveTeam.Eggs + " eggs)    ";
            }

            TextHelper.DrawText(g, Scores, new Vector2(40, 48), Color.White);
            if (Match.ListOutpost.Count > 0)
            {
                string Outposts = "Outposts:";
                foreach (ArenaOutpost ActiveOutpost in Match.ListOutpost)
                {
                    Outposts += "  " + ActiveOutpost.Area.Name + " (" + GetOutpostState(Match, ActiveOutpost) + ")";
                }

                TextHelper.DrawText(g, Outposts, new Vector2(40, 72), Color.White);
            }

            if (Watched != null && Match.Fight.IsFighting(Watched))
            {
                ArenaFighter WatchedFighter = Match.Fight.GetFighter(Watched);
                if (WatchedFighter.IsDead())
                {
                    int Seconds = (int)System.Math.Ceiling(WatchedFighter.RespawnRemaining);
                    TextHelper.DrawText(g, "Down - back in base in " + Seconds + " s", new Vector2(40, 96), Color.Gold);
                }
                else
                {
                    string Status = WatchedFighter.Team + "  " + WatchedFighter.Weapon.Name + "  HP " + Watched.CurrentHP + "/" + Watched.MaxHP;
                    if (Watched.Costume != null)
                    {
                        Status = WatchedFighter.Team + "  " + Watched.Costume.Name + "  " + WatchedFighter.Weapon.Name + "  HP " + Watched.CurrentHP + "/" + Watched.MaxHP;
                    }

                    if (WatchedFighter.CarriesEgg)
                    {
                        Status += "  Carrying an egg: walk into an empty outpost";
                    }

                    TextHelper.DrawText(g, Status, new Vector2(40, 96), Color.White);
                    string Abilities = string.Empty;
                    for (int A = 0; A < WatchedFighter.ListAbility.Count; A++)
                    {
                        ArenaAbility ShownAbility = WatchedFighter.ListAbility[A];
                        string Key = "R";
                        if (A == 1)
                        {
                            Key = "G";
                        }

                        string Readiness = "ready";
                        if (!ShownAbility.IsReady())
                        {
                            Readiness = (int)System.Math.Ceiling(ShownAbility.CooldownRemaining) + " s";
                        }

                        Abilities += Key + ": " + ShownAbility.Capability.Name + " " + Readiness + "    ";
                    }

                    if (Abilities.Length > 0)
                    {
                        TextHelper.DrawText(g, Abilities, new Vector2(40, 120), Color.White);
                    }

                    if (Session.HasDeployables())
                    {
                        ArenaDeployable Selected = Session.GetSelectedDeployable(WatchedFighter);
                        TextHelper.DrawText(g, "X: place " + Selected.Name + " (" + Selected.Cost + " points)", new Vector2(40, 144), Color.White);
                    }

                    string Revealed = GetRevealedEnemies(Match, WatchedFighter);
                    if (Revealed.Length > 0)
                    {
                        TextHelper.DrawText(g, "Radar: " + Revealed, new Vector2(40, 168), Color.Orange);
                    }
                }
            }

            int CenterX = g.GraphicsDevice.Viewport.Width / 2;
            int CenterY = g.GraphicsDevice.Viewport.Height / 2;
            if (Match.HasWinner())
            {
                TextHelper.DrawTextMiddleAligned(g, Match.GetWinner().Name + " wins the match", new Vector2(CenterX, CenterY - 80), Color.Gold);
            }

            if (GameScreen.sprPixel != null)
            {
                // The crosshair.
                g.Draw(GameScreen.sprPixel, new Rectangle(CenterX - 5, CenterY, 11, 1), Color.White);
                g.Draw(GameScreen.sprPixel, new Rectangle(CenterX, CenterY - 5, 1, 11), Color.White);
            }
        }

        // The enemies a radar of the fighter's team sees, with how far they are, in meters.
        static string GetRevealedEnemies(ArenaMatch Match, ArenaFighter Viewer)
        {
            string Revealed = string.Empty;
            Vector3 ViewerPosition = ArenaGround.GetWorldPosition(Viewer.Character);
            foreach (ArenaFighter ActiveFighter in Match.Fight.ListFighter)
            {
                if (!ActiveFighter.SeenByEnemyRadar || ActiveFighter.Team == Viewer.Team)
                {
                    continue;
                }

                float Meters = Vector3.Distance(ArenaGround.GetWorldPosition(ActiveFighter.Character), ViewerPosition) / PracticeMath.UnitsPerMeter;
                Revealed += ActiveFighter.Character.Name + " " + (int)Meters + " m    ";
            }

            return Revealed;
        }

        static string GetOutpostState(ArenaMatch Match, ArenaOutpost Outpost)
        {
            if (Outpost.HasEgg())
            {
                string Egg = Outpost.GetEggTeam().Name + " egg " + (int)System.Math.Ceiling(Outpost.HatchRemaining) + " s";
                if (Match.IsContested(Outpost))
                {
                    Egg += ", contested";
                }

                return Egg;
            }

            if (Outpost.IsEmpty())
            {
                return "empty";
            }

            if (Outpost.HasGuardian())
            {
                PlayerCharacter Guardian = Outpost.GetGuardian().Character;
                return Outpost.GetHolder().Name + ", guardian " + Guardian.CurrentHP + "/" + Guardian.MaxHP;
            }

            return Outpost.GetHolder().Name;
        }
    }
}
