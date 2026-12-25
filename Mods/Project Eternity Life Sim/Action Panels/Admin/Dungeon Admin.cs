using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class DungeonAdmin
    {
        internal enum Pages { Dungeon, Floor, Characters, Lighting }
        internal Pages Page;
        internal readonly ResidentInspector Inspector;
        internal readonly List<PlayerCharacter> ListPeople;
        internal PlayerCharacter Selected;
        internal readonly DungeonSeedEditor Seeds;
        internal readonly DungeonFloorTools FloorTools;
        // This entrance's identity, its way back to the surface and the other entrances, under the seed.
        internal readonly List<string> ListEntranceLines;
        internal string Message = "";
        readonly PlayerOverseer Owner;
        readonly NavMapGameManager Manager;
        readonly DungeonRun Run;

        internal DungeonAdmin(PlayerOverseer Owner, NavMapGameManager Manager)
        {
            this.Owner = Owner;
            this.Manager = Manager;
            Run = Manager.Home.RunFor(Owner.Session);
            Inspector = new ResidentInspector(false);
            ListPeople = new List<PlayerCharacter>();
            Seeds = new DungeonSeedEditor(Manager, Run);
            FloorTools = new DungeonFloorTools(Run);
            ListEntranceLines = new List<string>();
        }

        internal DungeonFloor Floor()
        {
            if (Owner.Session.InDungeon && Run.FloorOf.TryGetValue(Owner.Session.PartyId, out int Index))
            {
                return Run.Visit(Index);
            }
            return null;
        }

        internal void Tab(int Index)
        {
            Pages[] ArrayPages = Enum.GetValues<Pages>();
            Page = ArrayPages[(Index + ArrayPages.Length) % ArrayPages.Length];
            FloorTools.Moving = false;
            Seeds.Reset();
            Message = "";
        }

        internal void Roster(DungeonFloor Floor)
        {
            ListPeople.Clear();
            foreach (PartyMember Member in Run.Party.Roster)
            {
                if (Member.Body != null && Run.FloorOf.TryGetValue(Member.Id, out int Depth) && Depth == Floor.Index)
                {
                    ListPeople.Add(Member.Body);
                }
            }
            foreach (DungeonSpawn Spawn in Floor.Spawns)
            {
                if (Spawn.Body != null && Spawn.HP > 0 && !ListPeople.Contains(Spawn.Body))
                {
                    ListPeople.Add(Spawn.Body);
                }
            }
            if (!ListPeople.Contains(Selected))
            {
                Selected = null;
            }
        }

        internal bool Back()
        {
            if (Seeds.EditingSeed || Seeds.Confirming)
            {
                Seeds.Reset();
                Message = "";
                return true;
            }
            if (Page == Pages.Characters && Selected != null)
            {
                Selected = null;
                return true;
            }
            if (Page == Pages.Floor && FloorTools.Moving)
            {
                FloorTools.Moving = false;
                FloorTools.Message = "";
                return true;
            }
            if (Page == Pages.Floor && FloorTools.HasSelection)
            {
                FloorTools.HasSelection = false;
                return true;
            }
            return false;
        }

        // Names this entrance by the start of its id, says whether the first floor leads back to the surface, and lists the other entrances
        // with their seeds, so it is plain which dungeon an edit or a regeneration touches.
        internal void GatherEntranceLines()
        {
            ListEntranceLines.Clear();
            ListEntranceLines.Add("Entrance " + GetShortId(Run.EntranceId));
            DungeonFloor FirstFloor = Run.Visit(0);
            DungeonCell Entry = FirstFloor.At(FirstFloor.EntryX, FirstFloor.EntryY);
            if (FirstFloor.EntryLeaves && Entry != null && Entry.Role == DungeonRole.StairUp)
            {
                ListEntranceLines.Add("Return: floor 1 stair up to its surface stair");
            }
            else
            {
                ListEntranceLines.Add("Return: floor 1 has no stair back to the surface");
            }
            HouseholdState Home = Manager.Home;
            int OtherCount = 0;
            foreach (KeyValuePair<Guid, DungeonRun> OpenEntrance in Home.Entrances.DicOpen)
            {
                if (OpenEntrance.Value == Run)
                {
                    continue;
                }
                if (OtherCount == 0)
                {
                    ListEntranceLines.Add("Other entrances keep their own dungeons:");
                }
                OtherCount++;
                DungeonRun OtherRun = OpenEntrance.Value;
                if (OtherRun.Drawing != null)
                {
                    ListEntranceLines.Add(GetShortId(OpenEntrance.Key) + "  drawn by hand, " + OtherRun.FloorCount + " floors");
                    continue;
                }

                ListEntranceLines.Add(GetShortId(OpenEntrance.Key) + "  seed " + OtherRun.Seed + ", " + OtherRun.Floors.Count + " floors, " + OtherRun.FloorOf.Count + " inside");
            }
            int ClosedCount = Home.Entrances.Count - Home.Entrances.DicOpen.Count;
            if (ClosedCount > 0)
            {
                ListEntranceLines.Add(ClosedCount + " more entrances saved, not opened yet");
            }
        }

        static string GetShortId(Guid Id)
        {
            return Id.ToString("N").Substring(0, 8);
        }

        internal void Command(EditorButton Button, DungeonFloor Floor)
        {
            switch (Button.Control)
            {
                case EditorControls.Tab:
                    Tab(Button.Value);
                    break;

                case EditorControls.Row:
                    Selected = ListPeople[Button.Value];
                    Inspector.Show(Selected, ResidentInspector.Pages.Sheet);
                    break;

                case EditorControls.InspectPage:
                    if (Button.Value == 0)
                    {
                        Selected = null;
                    }
                    else
                    {
                        Inspector.Show(Selected, Enum.GetValues<ResidentInspector.Pages>()[Button.Value]);
                    }
                    break;

                case EditorControls.InspectScroll:
                    Inspector.First += Button.Value * Inspector.Visible;
                    break;

                case EditorControls.InspectUse:
                    Message = Inspector.Use(Selected, Button.Value);
                    break;

                case EditorControls.DungeonTheme:
                case EditorControls.Seed:
                case EditorControls.SeedDigit:
                case EditorControls.RegenerateDungeon:
                    Seeds.Command(Button);
                    Message = "";
                    break;

                case EditorControls.DungeonVisit:
                    DungeonVisit.Start(Manager, Owner.Session, Run, Floor);
                    break;

                case EditorControls.Bake:
                    PictureOptions.BakedLight = true;
                    PictureOptions.Lamps = true;
                    LifeSimRenderResources.Get(GameScreen.GraphicsDevice).DungeonLight.Request(Floor, Button.Value);
                    break;

                case EditorControls.DungeonTool:
                    FloorTools.ChangeTool(Button.Value);
                    break;

                case EditorControls.DungeonHistory:
                    FloorTools.StepHistory(Button.Value > 0);
                    break;

                case EditorControls.DungeonGold:
                    FloorTools.ChangeGold(Button.Value);
                    break;

                case EditorControls.DungeonOpened:
                    FloorTools.ToggleOpened();
                    break;

                case EditorControls.DungeonHealth:
                    FloorTools.ChangeHealth(Button.Value);
                    break;

                case EditorControls.DungeonMove:
                    FloorTools.StartMove();
                    break;

                case EditorControls.DungeonDelete:
                    FloorTools.DeleteSelection();
                    break;

                case EditorControls.DungeonPartyHere:
                    FloorTools.MovePartyHere(Owner);
                    break;

                case EditorControls.DungeonPartyFloor:
                    FloorTools.MovePartyToFloor(Owner, Button.Value);
                    break;

                case EditorControls.DungeonLook:
                    FloorTools.LookAtSelection(Owner.Camera);
                    break;

                case EditorControls.DungeonCheck:
                    FloorTools.RunCheck();
                    break;

                case EditorControls.DungeonIssue:
                    FloorTools.SelectIssue(Button.Value, Owner.Camera);
                    break;

                case EditorControls.DungeonIssueScroll:
                    FloorTools.FirstIssue = Math.Max(0, FloorTools.FirstIssue + Button.Value);
                    break;

                case EditorControls.Save:
                    Seeds.Message = "";
                    Message = WorldStream.SaveWorld();
                    if (string.IsNullOrEmpty(Message))
                    {
                        Message = "World saved.";
                    }
                    break;
            }
        }

        internal Microsoft.Xna.Framework.Point PlayerCell()
        {
            return new Microsoft.Xna.Framework.Point(Run.CellX[Owner.Session.PartyId], Run.CellY[Owner.Session.PartyId]);
        }

    }
}
