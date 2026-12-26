using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum CameraStyle { Free, Eyes, Orbit, Life, TopDown, }

    public class PlaySession
    {
        public const string DefeatNote = "PARTY DEFEATED - Rescued to the surface at 1 HP. Rest or switch characters.";

        public readonly List<PlayerCharacter> Assigned;
        public bool AdminOpen;
        // The world editor the admin menu opened last, for RemoteControlServer, which checks it is still among the player's panels.
        public ActionPanelWorldEditor OpenedWorldEditor;
        public bool BuildOpen;
        public CameraStyle View = CameraStyle.Free;
        public CameraStyle ViewBeforeFight = CameraStyle.Eyes;
        public bool Fighting;
        public PlayerCharacter Controlled;
        public PlayerCharacter LifeSelection;
        public PracticeEncounter Practice;
        public string PracticeNote = "";
        public int TakeCount;
        int purse = 2000;
        public HouseholdState Home;
        public string HouseholdId = HouseholdState.Id;
        public bool InDungeon;
        internal DungeonRun EnteredDungeon;
        public int DungeonAimX;
        public int DungeonAimY;
        public Vector3 DungeonCursorPosition;
        public PlayerCharacter DungeonAimTarget;
        public int Seat;
        public string PartyId = "";
        public PlayerOverseer User;

        public bool Hop;
        public PlayerCharacter InformationCharacter
        {
            get
            {
                if (Controlled != null)
                {
                    return Controlled;
                }
                else
                {
                    return LifeSelection;
                }
            }
        }

        public int Funds
        {
            get
            {
                if (Home == null)
                {
                    return purse;
                }
                else
                {
                    return Home.Funds;
                }
            }

            set
            {
                if (Home == null)
                {
                    purse = value;
                }
                else
                {
                    Home.Funds = value;
                }
            }
        }

        public PlaySession()
        {
            Assigned = new List<PlayerCharacter>();
        }


        public bool SynchronizeDungeonReturn(DungeonRun Run)
        {
            if (!InDungeon || Run == null || Run.FloorOf.ContainsKey(PartyId))
            {
                return false;
            }
        
            InDungeon = false;
            DungeonAimTarget = null;
            DungeonAimX = 0;
            DungeonAimY = 0;
            DungeonCursorPosition = Vector3.Zero;
            Hop = false;
            if (Run.TakeRescueNotice(PartyId))
            {
                PracticeNote = DefeatNote;
            }
            else if (WorldStream.DungeonPlaces.GetPlaceOf(Controlled) != null)
            {
                PracticeNote = "";
            }
            else
            {
                PracticeNote = "Returned to the surface.";
            }
            return true;
        }

        public void ApplyKey(Keys Key)
        {
            if (Key == Keys.F1)
            {
                AdminOpen = !AdminOpen;
            }
            else if (Key == Keys.Escape)
            {
                BuildOpen = !BuildOpen;
            }
            else if (Key == Keys.Q)
            {
                SwitchAssigned(-1);
            }
            else if (Key == Keys.E)
            {
                SwitchAssigned(1);
            }
            else if (Key >= Keys.D1 && Key <= Keys.D9)
            {
                SelectSlot(Key - Keys.D1 + 1);
            }
            else if (Key >= Keys.NumPad1 && Key <= Keys.NumPad9)
            {
                SelectSlot(Key - Keys.NumPad1 + 1);
            }
            else if (Key == Keys.Space)
            {
                Jump();
            }
        }

        public void CloseAdmin()
        {
            AdminOpen = false;
        }

        public void CloseBuild()
        {
            BuildOpen = false;
        }

        public void TakeCharacter(PlayerCharacter Who)
        {
            if (Who == null || Who == Controlled)
            {
                return;
            }

            if (Controlled != null)
            {
                Controlled.AI.RemoveControl();
            }

            Who.AI.TakeControl(User);
            Controlled = Who;
            TakeCount++;
            if (!Fighting)
            {
                View = CameraStyle.Eyes;
            }
        }

        public void ReleaseCharacter()
        {
            if (Controlled != null)
            {
                Controlled.AI.RemoveControl();
            }

            Controlled = null;
            if (!Fighting)
            {
                View = CameraStyle.Life;
            }
        }

        public void ToggleView()
        {
            if (Fighting || View == CameraStyle.TopDown)
            {
                return;
            }

            if (View == CameraStyle.Eyes)
            {
                View = CameraStyle.Orbit;
                return;
            }

            if (View == CameraStyle.Orbit)
            {
                PlayerCharacter Who = Controlled;
                if (Who != null)
                {
                    Who.AI.RemoveControl();
                    LifeSelection = Who;
                }

                Controlled = null;
                View = CameraStyle.Life;
                return;
            }

            PlayerCharacter Next;

            if (LifeSelection != null)
            {
                Next = LifeSelection;
            }
            else
            {
                Next = Controlled;
            }
            if (Next == null)
            {
                return;
            }

            View = CameraStyle.Eyes;
            TakeCharacter(Next);
        }

        // Switches between the eyes and the orbit behind the body while keeping the body under control.
        public void ToggleFirstPerson()
        {
            if (View == CameraStyle.Eyes)
            {
                View = CameraStyle.Orbit;
            }
            else if (View == CameraStyle.Orbit)
            {
                View = CameraStyle.Eyes;
            }
        }

        public void SwitchAssigned(int Direction)
        {
            if (Assigned.Count == 0)
            {
                return;
            }

            int Index = Assigned.IndexOf(Controlled);
            if (Index < 0)
            {
                Index = 0;
            }
            else
            {
                Index += Direction;
                if (Index < 0)
                {
                    Index += Assigned.Count;
                }

                Index %= Assigned.Count;
            }

            for (int Tried = 0; Tried < Assigned.Count; Tried++)
            {
                if (TrySelectSlot(Index + 1))
                {
                    return;
                }
                Index = (Index + System.Math.Sign(Direction) + Assigned.Count) % Assigned.Count;
            }
        }

        public void SelectSlot(int OneBased)
        {
            TrySelectSlot(OneBased);
        }

        internal bool TrySelectSlot(int OneBased)
        {
            if (OneBased < 1 || OneBased > Assigned.Count)
            {
                return false;
            }
            PlayerCharacter Member = Assigned[OneBased - 1];
            if (User != null && !InDungeon)
            {
                if (Member.Movement.ResidentChunk == null)
                {
                    if (TownLife.Book == null || TownLife.Game == null || string.IsNullOrEmpty(Member.TownPersonId))
                    {
                        return false;
                    }
                    TownPerson Resident = TownLife.Book.Find(Member.TownPersonId);
                    if (Resident == null || Resident.Traveling || TownLife.BodyForPlacement(TownLife.Game, Resident) != Member || Member.Movement.ResidentChunk == null)
                    {
                        return false;
                    }
                }
                if (Member.SharedMapContex.User != null && Member.SharedMapContex.User != User)
                {
                    return false;
                }
            }
            TakeCharacter(Member);
            return true;
        }

        public bool ToggleAssigned(PlayerCharacter Who)
        {
            if (Who == null)
            {
                return false;
            }

            if (Assigned.Contains(Who))
            {
                Assigned.Remove(Who);
                return false;
            }

            Assigned.Add(Who);
            return true;
        }

        public bool Jump()
        {
            if (InDungeon)
            {
                Hop = true;
                return true;
            }

            if (Controlled == null)
            {
                return false;
            }

            if (Controlled.Movement.Parkour != null && Controlled.Movement.Parkour.IsActive)
            {
                Controlled.Movement.Parkour.Cancel("Released by player");
                return true;
            }
            if (Controlled.Movement.WallRun.Active)
            {
                return Controlled.Movement.Jump();
            }
            if (Controlled.Movement.StartParkour())
            {
                return true;
            }
            return Controlled.Movement.Jump();
        }

        public void BeginPractice(PlayerCharacter Who, FurnitureItem Dummy)
        {
            if (Who == null || Dummy == null)
            {
                return;
            }

            if (Practice != null && Practice.Fighter != null && Practice.Fighter != Who)
            {
                Practice.Fighter.AI.LeavePractice();
            }

            Practice = new PracticeEncounter(Who, Dummy);
            PracticeNote = "";
            Who.AI.EnterPractice();
            WatchFight(Who);
        }

        public void EndPractice()
        {
            PlayerCharacter Who;
            if (Practice == null)
            {
                Who = null;
            }
            else
            {
                Who = Practice.Fighter;
            }
            string Note;
            if (Practice == null)
            {
                Note = "";
            }
            else
            {
                Note = Practice.LastResult;
            }
            if (Who != null)
            {
                Who.AI.LeavePractice();
            }

            Practice = null;
            if (!string.IsNullOrEmpty(Note))
            {
                PracticeNote = Note;
            }

            WatchFight(Who);
            if (User != null)
            {
                User.ClosePracticeMenus();
            }
        }

        public void EndPracticeTurn()
        {
            if (Practice == null)
            {
                return;
            }

            if (PracticeMath.Busy(Practice.Fighter))
            {
                Practice.LastResult = "Still moving.";
                return;
            }

            Practice.EndTurn();
        }

        public void StrikePractice()
        {
            StrikePractice(null);
        }

        public void StrikePractice(string RequestedType)
        {
            if (Practice == null)
            {
                return;
            }

            int Natural = RandomHelper.Next(20) + 1;
            bool Down = Practice.Strike(Natural, RequestedType);
            if (Down)
            {
                EndPractice();
            }
        }

        public void WatchFight(PlayerCharacter Who)
        {
            if (Practice != null)
            {
                Who = Practice.Fighter;
            }

            // A player that drives its own character in a real-time fight keeps its view behind it (ActionPanelOverworldEncounterAction).
            bool Now = !InDungeon && HasFight(Who) && !ActionCombat.HasPlayer(Who);
            if (Now && !Fighting)
            {
                if (View == CameraStyle.Free)
                {
                    ViewBeforeFight = CameraStyle.Eyes;
                }
                else
                {
                    ViewBeforeFight = View;
                }
                View = CameraStyle.TopDown;
                if (Who != null)
                {
                    Who.AI.TurnBased = true;
                }

                Fighting = true;
            }
            else if (!Now && Fighting)
            {
                View = ViewBeforeFight;
                if (Who != null)
                {
                    Who.AI.TurnBased = false;
                }

                Fighting = false;
                ClearHidden(Who);
            }
        }

        public static bool HasFight(PlayerCharacter Who)
        {
            if (Who == null)
            {
                return false;
            }

            for (int A = 0; A < Who.Orders.ListAIObjective.Count; A++)
            {
                if (Who.Orders.ListAIObjective[A].IsFight)
                {
                    return true;
                }
            }

            return Who.Combat.IsInCombat;
        }

        public static void ClearHidden(PlayerCharacter Who)
        {
            if (Who == null || Who.SharedMapContex == null || Who.SharedMapContex.CurrentMapInfo == null)
            {
                if (Who != null)
                {
                    Who.Combat.HiddenFromBattle = false;
                }

                return;
            }

            MapInfo Stood = Who.SharedMapContex.CurrentMapInfo;
            if (Stood.People == null)
            {
                Who.Combat.HiddenFromBattle = false;
                return;
            }

            for (int P = 0; P < Stood.People.Count; P++)
            {
                if (Stood.People[P] != null)
                {
                    Stood.People[P].Combat.HiddenFromBattle = false;
                }
            }
        }
    }

    public static class CharacterPage
    {
        public static List<string> Lines(PlayerCharacter Who)
        {
            List<string> ListText = new List<string>();
            if (Who == null)
            {
                ListText.Add("Select a character in Life view or take direct control to see their information.");
                return ListText;
            }

            ListText.Add(Who.Name + "   Level: " + Who.Level + "   HP: " + Who.CurrentHP + "/" + Who.MaxHP);
            ListText.Add("STR: " + Who.STR);
            ListText.Add("DEX: " + Who.DEX);
            ListText.Add("CON: " + Who.CON);
            ListText.Add("INT: " + Who.INT);
            ListText.Add("WIS: " + Who.WIS);
            ListText.Add("CHA: " + Who.CHA);
            ListText.Add("Needs (100 = satisfied)");
            foreach (MotiveBar MotiveToDisplay in Motives.Bars(Who))
            {
                ListText.Add(MotiveToDisplay.Name + ": " + MotiveToDisplay.Fill + "/100");
            }

            ListText.Add("Personality");
            if (Who.AI.ListPersonality != null)
            {
                for (int P = 0; P < Who.AI.ListPersonality.Count; P++)
                {
                    ListText.Add(Who.AI.ListPersonality[P].Name);
                }
            }

            ListText.Add("Relationships");
            if (Who.DicRelationshipByCharacter != null)
            {
                foreach (KeyValuePair<PlayerCharacter, CharacterRelationship> RelationshipEntry in Who.DicRelationshipByCharacter)
                {
                    CharacterRelationship Bond = RelationshipEntry.Value;
                    string Other;
                    if (Bond.Other != null && !string.IsNullOrEmpty(Bond.Other.Name))
                    {
                        Other = Bond.Other.Name;
                    }
                    else
                    {
                        Other = "Someone";
                    }
                    ListText.Add(Other + " " + Bond.Status + " " + Bond.Mood + " " + (int)Bond.Progress);
                }
            }

            return ListText;
        }
    }

    public static class PlayInput
    {
        static KeyboardState Last;

        public static bool Pressed(Keys Key)
        {
            return Pressed(Key, Keyboard.GetState());
        }

        public static bool Pressed(Keys Key, KeyboardState Now)
        {
            return Now.IsKeyDown(Key) && Last.IsKeyUp(Key);
        }

        public static void EndFrame()
        {
            EndFrame(Keyboard.GetState());
        }

        public static void EndFrame(KeyboardState Now)
        {
            Last = Now;
        }
    }
}
