using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Input;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class DungeonSeedEditor
    {
        // What a new drawing begins with.
        public enum Sheets { Seed, Empty }

        readonly NavMapGameManager Manager;
        public readonly DungeonRun Run;
        // Null for a drawn dungeon, which may not be ready to be built.
        internal DungeonFloor FirstFloor;
        // What the dungeon will be like once it is regenerated.
        internal DungeonTheme ChosenTheme;
        internal string SeedText;
        internal bool EditingSeed;
        internal bool Confirming;
        // Chooses what the drawing begins with, or confirms that it can go.
        public bool ChoosingDrawing;
        internal string Message = "";
        // What the pending regeneration replaces, listed while it waits for confirmation.
        internal readonly List<string> ListScope;

        internal DungeonSeedEditor(NavMapGameManager Manager, DungeonRun Run)
        {
            this.Manager = Manager;
            this.Run = Run;
            ListScope = new List<string>();
            Refresh();
        }

        internal string CurrentSeed()
        {
            return Run.Seed.ToString();
        }

        internal void Refresh()
        {
            DungeonFloor Floor = null;
            if (Run.Drawing == null)
            {
                Floor = Run.Visit(0);
            }

            if (FirstFloor != Floor)
            {
                FirstFloor = Floor;
                Reset();
            }
        }

        internal void Reset()
        {
            EditingSeed = false;
            Confirming = false;
            ChoosingDrawing = false;
            ChosenTheme = Run.Theme;
            SeedText = CurrentSeed();
            Message = "";
            ListScope.Clear();
        }

        public bool CanStartDrawing()
        {
            if (Run.FloorOf.Count > 0)
            {
                ChoosingDrawing = false;
                Message = "Someone is still in this dungeon.";
                return false;
            }

            return true;
        }

        // The dungeon goes on from the floors its seed gave, or from nothing.
        public void StartDrawing(Sheets FirstSheet)
        {
            WorldStream.DungeonPlaces.SendOutside(Run);
            DungeonDrawing NewDrawing = new DungeonDrawing();
            if (FirstSheet == Sheets.Seed)
            {
                NewDrawing = DungeonTracing.Trace(Run);
            }
            else
            {
                NewDrawing.ListFloor.Add(new DungeonDrawnFloor());
            }

            Run.SetDrawing(NewDrawing);
            Refresh();
        }

        void ForgetDrawing()
        {
            WorldStream.DungeonPlaces.SendOutside(Run);
            Run.SetDrawing(null);
            Refresh();
            Message = "This entrance has the dungeon of its seed again.";
        }

        internal void Command(EditorButton Button)
        {
            switch (Button.Control)
            {
                case EditorControls.DungeonTheme:
                    Confirming = false;
                    Message = "";
                    ListScope.Clear();
                    ChosenTheme = DungeonTheme.GetThemes()[Button.Value];
                    break;

                case EditorControls.Seed:
                    Confirming = false;
                    Message = "";
                    ListScope.Clear();
                    EditingSeed = Button.Value == 0;
                    if (EditingSeed)
                    {
                        SeedText = "";
                    }
                    else
                    {
                        SeedText = Random.Shared.Next().ToString();
                    }
                    break;

                case EditorControls.DrawDungeon:
                    // Value 1 is the Cancel half of the row.
                    ChoosingDrawing = Button.Value == 0;
                    break;

                case EditorControls.ForgetDrawing:
                    ForgetDrawing();
                    break;

                case EditorControls.SeedDigit:
                    Digit(Button.Value);
                    break;

                case EditorControls.RegenerateDungeon:
                    // Value 1 is the Cancel half of the confirmation row.
                    if (Button.Value == 1)
                    {
                        Reset();
                        break;
                    }
                    if (!int.TryParse(SeedText, out int Seed))
                    {
                        break;
                    }
                    if (!Confirming)
                    {
                        Confirming = true;
                        DescribeScope(Seed);
                        Message = "Review what regeneration replaces, then confirm. Any other button cancels.";
                        break;
                    }
                    Run.Regenerate(ChosenTheme, Seed);
                    Refresh();
                    foreach (PlayerOverseer Player in Manager.ListLocalPlayer)
                    {
                        if (Player.Session.InDungeon && Run.CellX.TryGetValue(Player.Session.PartyId, out int X))
                        {
                            Player.Session.DungeonAimTarget = null;
                            Player.Session.DungeonAimX = X;
                            Player.Session.DungeonAimY = Run.CellY[Player.Session.PartyId];
                            DungeonView.Frame(Player.Camera, Run, Player.Session.PartyId);
                        }
                    }
                    Confirming = false;
                    ListScope.Clear();
                    Message = "Dungeon regenerated with seed " + Seed + ".";
                    break;

            }
        }

        // Lists what regenerating this entrance's dungeon with NewSeed replaces, before anything changes.
        void DescribeScope(int NewSeed)
        {
            int OpenedChests = 0;
            int DefeatedMonsters = 0;
            int FreedCaptives = 0;
            foreach (DungeonFloor ExploredFloor in Run.Floors.Values)
            {
                foreach (DungeonObject Chest in ExploredFloor.Objects)
                {
                    if (Chest.Opened)
                    {
                        OpenedChests++;
                    }
                }
                foreach (DungeonSpawn Occupant in ExploredFloor.Spawns)
                {
                    if (Occupant.Kind == DungeonPersonKind.Monster && IsDefeated(Occupant))
                    {
                        DefeatedMonsters++;
                    }
                    else if (Occupant.Kind == DungeonPersonKind.Captive && Occupant.Freed)
                    {
                        FreedCaptives++;
                    }
                }
            }

            ListScope.Clear();
            if (ChosenTheme != Run.Theme)
            {
                ListScope.Add(Run.Theme.Name + " becomes " + ChosenTheme.Name);
            }

            if (NewSeed != Run.Seed)
            {
                ListScope.Add("Seed " + Run.Seed + " becomes " + NewSeed + ": new layout");
            }
            else if (ChosenTheme == Run.Theme && Run.GenerationVersion != DungeonGenerator.Version)
            {
                ListScope.Add("Same seed, newer generator: new layout");
            }
            else if (ChosenTheme == Run.Theme)
            {
                ListScope.Add("Same seed: same layout, contents reset");
            }

            ListScope.Add("Explored floors replaced: " + Run.Floors.Count + " of " + Run.FloorCount);
            ListScope.Add("Opened chests refilled: " + OpenedChests);
            ListScope.Add("Defeated monsters back: " + DefeatedMonsters);
            ListScope.Add("Freed captives back: " + FreedCaptives);
            ListScope.Add("Party members sent to the entrance: " + Run.FloorOf.Count);
            ListScope.Add("Other entrances keep their dungeons.");
            ListScope.Add("This cannot be undone.");
        }

        // The saved HP of a spawn is its body's HP when it has one.
        static bool IsDefeated(DungeonSpawn Occupant)
        {
            if (Occupant.Body != null)
            {
                return Occupant.Body.CurrentHP <= 0;
            }

            return Occupant.HP <= 0;
        }

        internal void ReadSeed(KeyboardState KeysNow, KeyboardState Last)
        {
            foreach (Keys Key in KeysNow.GetPressedKeys())
            {
                if (Last.IsKeyDown(Key))
                {
                    continue;
                }
                if (Key >= Keys.D0 && Key <= Keys.D9)
                {
                    Digit(Key - Keys.D0);
                }
                else if (Key >= Keys.NumPad0 && Key <= Keys.NumPad9)
                {
                    Digit(Key - Keys.NumPad0);
                }
                else if (Key == Keys.OemMinus || Key == Keys.Subtract)
                {
                    Digit(12);
                }
                else if (Key == Keys.Back)
                {
                    Digit(10);
                }
                else if (Key == Keys.Enter)
                {
                    Digit(11);
                }
            }
        }

        void Digit(int Value)
        {
            if (Value == 10)
            {
                if (SeedText.Length > 0)
                {
                    SeedText = SeedText.Substring(0, SeedText.Length - 1);
                }
            }
            else if (Value == 11)
            {
                if (int.TryParse(SeedText, out int Seed))
                {
                    SeedText = Seed.ToString();
                    EditingSeed = false;
                }
            }
            else if (Value == 12)
            {
                if (SeedText.StartsWith("-"))
                {
                    SeedText = SeedText.Substring(1);
                }
                else
                {
                    SeedText = "-" + SeedText;
                }
            }
            else if (int.TryParse(SeedText + Value, out int Next))
            {
                SeedText = Next.ToString();
            }
        }
    }
}
