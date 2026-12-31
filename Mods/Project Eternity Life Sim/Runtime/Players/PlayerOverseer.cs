using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    [FirstUpdateMethods(nameof(Update), nameof(UpdateEncounterNotice))]
    public class PlayerOverseer
    {
        private readonly NavMapGameManager MapManager;

        public List<PlayerCharacter> ListControlledCharacter;
        private KnowledgeContainer Knowledge;
        public Camera3D Camera;
        // The view of the fight the player drives its character in. Null outside of one.
        private ActionCamera ActionView;
        FightCamera FightView;
        bool WheelUsedByMenu;
        // A right press that moves less than this before release is a click that cancels; more is a drag that turns the camera.
        const float RightClickDragLimit = 6f;
        // The band along the pane's edges where the mouse pans the fight view.
        const int FightEdgePixels = 12;
        float RightDragPixels;
        bool RightClicked;
        ActionPanel RightPressedPanel;

        public PlayerInput ActiveInputManager;
        public ActionPanelHolder ActionHolder;

        public PlayerCharacter ActiveControlledCharacter;
        public readonly WorldCursor Cursor;
        public readonly CursorInput CursorInput;
        public PlaySession Session;
        public Rectangle Pane;
        public int SeatIndex = 1;
        public ZoneDraft ZoneDraft;
        public bool OwnsKeyboard;
        WorldSlot EditedWorld;
        WorldEditHistory EditorHistory;

        const double EncounterNoticeDuration = 4d;
        // The foes of a fight in real time are already on their way.
        const double RealTimeEncounterNoticeDuration = 1.5d;
        const int WaitingLogHeight = 480;
        OverworldEncounter ObservedEncounter;
        bool EncounterNoticeShown;
        double EncounterNoticeRemaining;
        bool InLocalEncounter;
        // The line shown for a few seconds at the bottom of the player's view.
        private string ShownMessage = string.Empty;
        private double ShownMessageRemaining;
        private string PendingCharacterSavePartyId;
        private bool ReportPendingCharacterSave;

        readonly List<GamepadInput> Pads;
        readonly PaneKeyboardInput Keyboard;
        private PlayerInput _deviceInput;

        public PlayerOverseer(NavMapGameManager MapManager, MapInfo CurrentMapInfo)
        {
            CursorInput = new CursorInput();
            Pads = new List<GamepadInput>();
            Keyboard = new PaneKeyboardInput(this);
            this.MapManager = MapManager;

            Session = new PlaySession();
            Session.User = this;
            Session.Home = MapManager.Home;
            ListControlledCharacter = Session.Assigned;
            ActiveInputManager = Keyboard;
            _deviceInput = ActiveInputManager;

            Cursor = new WorldCursor(CurrentMapInfo, HomeCursor(CurrentMapInfo));

            Knowledge = new KnowledgeContainer();

            ActionHolder = new ActionPanelHolder();
            Session.View = CameraStyle.Life;

            ActionHolder.AddToPanelListAndSelect(new ActionPanelLifeCursor(this, MapManager, ActionHolder));
        }

        public void OfferJoin()
        {
            if (Session == null || !string.IsNullOrEmpty(Session.PartyId))
            {
                return;
            }

            ActionHolder.AddToPanelListAndSelect(new ActionPanelJoinParty(this, MapManager, ActionHolder));
        }

        static Vector3 HomeCursor(MapInfo Here)
        {
            LifeSimMap Map;
            if (Here == null || Here.MapMapContainer == null)
            {
                Map = null;
            }
            else
            {
                Map = Here.MapMapContainer.ActiveMap as LifeSimMap;
            }
            if (Map == null || Map.MapSize.X <= 0 || Map.MapSize.Y <= 0)
            {
                return Vector3.Zero;
            }

            float TileX;
            if (Map.TileSize.X > 0)
            {
                TileX = Map.TileSize.X;
            }
            else
            {
                TileX = 32f;
            }
            float TileY;
            if (Map.TileSize.Y > 0)
            {
                TileY = Map.TileSize.Y;
            }
            else
            {
                TileY = TileX;
            }
            float X = Map.MapSize.X * TileX * 0.5f;
            float Y = Map.MapSize.Y * TileY * 0.5f;
            return new Vector3(X, HeightField.View(Here, X, Y, 0), Y);
        }

        public void ControlCharacter(PlayerCharacter CharacterToControl)
        {
            if (!Session.Assigned.Contains(CharacterToControl))
            {
                Session.ToggleAssigned(CharacterToControl);
            }
            Session.TakeCharacter(CharacterToControl);
            ActionHolder.AddToPanelListAndSelect(new ActionPanelThirdPersonControlCharacter(this, CharacterToControl, MapManager, ActionHolder));
        }

        public void CyclePlayPanel(ActionPanel Current)
        {
            if (Session == null || Current == null)
            {
                return;
            }

            Session.ToggleView();
            ActionPanel Next = null;
            if (Session.View == CameraStyle.Life)
            {
                if (!(Current is ActionPanelLifeCursor))
                {
                    Next = new ActionPanelLifeCursor(this, MapManager, ActionHolder);
                }
            }
            else if (Session.View == CameraStyle.Eyes || Session.View == CameraStyle.Orbit)
            {
                if (!(Current is ActionPanelThirdPersonControlCharacter))
                {
                    PlayerCharacter Who;

                    if (Session.Controlled != null)
                    {
                        Who = Session.Controlled;
                    }
                    else
                    {
                        Who = Session.LifeSelection;
                    }
                    if (Who == null)
                    {
                        return;
                    }

                    Next = new ActionPanelThirdPersonControlCharacter(this, Who, MapManager, ActionHolder);
                }
            }

            if (Next == null)
            {
                return;
            }

            ActionHolder.Remove(Current);
            ActionHolder.AddToPanelListAndSelect(Next);
        }

        // No menu covers the view: the player drives the character or follows it from above.
        public bool IsPlayingInWorld()
        {
            if (!ActionHolder.HasMainPanel)
            {
                return false;
            }

            ActionPanel Top = ActionHolder.Last();
            return Top is ActionPanelLifeCursor || Top is ActionPanelThirdPersonControlCharacter || Top is ActionPanelTopDownControlCharacter;
        }

        public void OpenPracticeMenu()
        {
            if (Session == null || Session.Practice == null || !ActionHolder.HasMainPanel)
            {
                return;
            }

            ActionPanel Top;
            if (ActionHolder.HasSubPanels)
            {
                Top = ActionHolder.Last();
            }
            else
            {
                Top = ActionHolder.GetMainPanel();
            }
            if (!(Top is ActionPanelLifeCursor))
            {
                return;
            }

            ActionHolder.AddToPanelListAndSelect(new ActionPanelPracticeMenu(this, MapManager, ActionHolder));
        }

        public void ClosePracticeMenus()
        {
            if (!ActionHolder.HasMainPanel)
            {
                return;
            }

            List<ActionPanel> ListPanels = ActionHolder.GetActionPanels();
            for (int P = ListPanels.Count - 1; P >= 0; P--)
            {
                if (IsPracticePanel(ListPanels[P]))
                {
                    ActionHolder.Remove(ListPanels[P]);
                }
            }
        }

        static bool IsPracticePanel(ActionPanel Panel)
        {
            return Panel is ActionPanelPracticeMenu || Panel is ActionPanelPracticeStride || Panel is ActionPanelPracticeStrike || Panel is ActionPanelPracticeEndTurn
                || Panel is ActionPanelPracticeLog || Panel is ActionPanelPracticeLeave;
        }

        internal WorldEditHistory GetWorldEditHistory()
        {
            if (EditorHistory == null || EditedWorld != WorldStream.Slot)
            {
                EditedWorld = WorldStream.Slot;
                EditorHistory = new WorldEditHistory();
            }
            return EditorHistory;
        }

        public bool TakeToolKeys(ActionPanel Current)
        {
            if (KeyPressed(Keys.O))
            {
                MapManager.PushScreen(new LifeSimOptionMenu());
                EndKeys();
                return true;
            }

            if (KeyPressed(Keys.F1) || EditorPressed())
            {
                Session.ApplyKey(Keys.F1);
                if (Session.AdminOpen)
                {
                    ActionHolder.AddToPanelListAndSelect(ActionPanelAdminMenu.Open(this, MapManager, ActionHolder));
                }

                EndKeys();
                return true;
            }

            if (KeyPressed(Keys.V))
            {
                if (Session.Fighting || Session.View == CameraStyle.TopDown)
                {
                    EndKeys();
                    return true;
                }

                ClosePracticeMenus();
                ActionPanel Root;
                if (ActionHolder.HasMainPanel)
                {
                    Root = ActionHolder.GetMainPanel();
                }
                else
                {
                    Root = Current;
                }
                CyclePlayPanel(Root);
                EndKeys();
                return true;
            }

            if (KeyPressed(Keys.L))
            {
                OpenControlledLog();
                EndKeys();
                return true;
            }

            if (SheetPressed(Microsoft.Xna.Framework.Input.Keyboard.GetState()))
            {
                OpenControlledSheet();
                EndKeys();
                return true;
            }

            if (BuildPressed())
            {
                Session.ApplyKey(Keys.Escape);
                if (Session.BuildOpen)
                {
                    ActionHolder.AddToPanelListAndSelect(new ActionPanelBuildMenu(this, MapManager, ActionHolder));
                }

                EndKeys();
                return true;
            }

            return false;
        }

        // The controlled character's sheet: its portrait and traits, then actions, inventory, proficiencies, feats and biography with left
        // and right. Escape or B closes it.
        public void OpenControlledSheet()
        {
            PlayerCharacter Who = Session.Controlled;
            if (Who == null)
            {
                return;
            }

            ActionHolder.AddToPanelListAndSelect(new ActionPanelViewCharacter(this, Who, MapManager, ActionHolder));
        }

        // The controlled character's own log: what it did, saw and fought, readable at any time of normal play. During a fight, the fight's log instead.
        public void OpenControlledLog()
        {
            PlayerCharacter Who = Session.Controlled;
            if (Who == null)
            {
                return;
            }

            OverworldEncounter Encounter = Who.Combat.CombatEncounter;
            if (Encounter != null)
            {
                ActionHolder.AddToPanelListAndSelect(new ActionPanelViewLogs(this, MapManager, ActionHolder, Who, Encounter.Fight.Record, null, ActionPanelViewLogs.LogViews.Results));
                return;
            }

            ActionHolder.AddToPanelListAndSelect(new ActionPanelViewLogs(this, MapManager, ActionHolder, Who, null, null, ActionPanelViewLogs.LogViews.Journal));
        }

        public void Bind(List<LocalDevice> Devices, ControllerHelper[] Helpers)
        {
            OwnsKeyboard = false;
            Pads.Clear();
            List<PlayerInput> ListSources = new List<PlayerInput>();
            if (Devices != null)
            {
                for (int D = 0; D < Devices.Count; D++)
                {
                    if (Devices[D] == LocalDevice.Keyboard)
                    {
                        OwnsKeyboard = true;
                        ListSources.Add(Keyboard);
                        continue;
                    }

                    int Index = (int)Devices[D] - (int)LocalDevice.Pad1;
                    if (Index < 0 || Helpers == null || Index >= Helpers.Length || !Helpers[Index].IsConnected)
                    {
                        continue;
                    }

                    GamepadInput Pad = new GamepadInput(Helpers[Index]);
                    Pads.Add(Pad);
                    ListSources.Add(Pad);
                }
            }

            if (ListSources.Count == 0)
            {
                ActiveInputManager = Keyboard;
            }
            else if (ListSources.Count == 1)
            {
                ActiveInputManager = ListSources[0];
            }
            else
            {
                ActiveInputManager = new CombinedInput(ListSources);
            }
            _deviceInput = ActiveInputManager;
        }

        public bool KeyPressed(Keys Key)
        {
            return KeyPressed(Key, Microsoft.Xna.Framework.Input.Keyboard.GetState());
        }

        public bool KeyPressed(Keys Key, KeyboardState Now)
        {
            return OwnsKeyboard && PlayInput.Pressed(Key, Now);
        }

        public void EndKeys()
        {
            EndKeys(Microsoft.Xna.Framework.Input.Keyboard.GetState());
        }

        public bool IsMouseInPane()
        {
            return Pane.Contains(MouseHelper.MouseStateCurrent.X, MouseHelper.MouseStateCurrent.Y);
        }

        public bool IsPaneClicked()
        {
            return IsMouseInPane() && MouseHelper.InputLeftButtonPressed();
        }

        // The mouse wheel is over a menu this frame: it does not zoom the fight view.
        public void EndWheel()
        {
            WheelUsedByMenu = true;
        }

        public void EndKeys(KeyboardState Now)
        {
            if (OwnsKeyboard)
            {
                PlayInput.EndFrame(Now);
            }

            for (int P = 0; P < Pads.Count; P++)
            {
                Pads[P].Remember();
            }
        }

        internal ControllerHelper GetEditorPad()
        {
            ControllerHelper Connected = null;
            foreach (GamepadInput Device in Pads)
            {
                if (Device.Pad != null && Device.Pad.IsConnected)
                {
                    Connected = Device.Pad;
                    if (WorldEditorController.IsUsing(Connected))
                    {
                        return Connected;
                    }
                }
            }
            return Connected;
        }

        internal bool EditorPressed()
        {
            ControllerHelper Pad = GetEditorPad();
            return Pad != null && Pad.IsButtonPressed(Buttons.Back);
        }

        public bool BuildPressed()
        {
            if (KeyPressed(Keys.Escape))
            {
                return true;
            }

            for (int P = 0; P < Pads.Count; P++)
            {
                if (Pads[P].BuildPressed())
                {
                    return true;
                }
            }

            return false;
        }

        // C on the keyboard or the right shoulder button opens the controlled character's sheet.
        public bool SheetPressed(KeyboardState Held)
        {
            if (KeyPressed(Keys.C, Held))
            {
                return true;
            }

            for (int P = 0; P < Pads.Count; P++)
            {
                if (Pads[P].SheetPressed())
                {
                    return true;
                }
            }

            return false;
        }

        public bool JumpPressed()
        {
            return JumpPressed(Microsoft.Xna.Framework.Input.Keyboard.GetState());
        }

        public bool JumpPressed(KeyboardState Held)
        {
            // A replay can replace the controls while the physical devices are still assigned.
            if (ActiveInputManager != _deviceInput)
            {
                return false;
            }
            if (KeyPressed(Keys.Space, Held))
            {
                return true;
            }

            for (int P = 0; P < Pads.Count; P++)
            {
                if (Pads[P].JumpPressed())
                {
                    return true;
                }
            }

            return false;
        }

        // A swing in an arena match: the left mouse button or the left shoulder.
        // An ability of the arena class: R or the pad's B for the first, G or the right stick for the second.
        public bool AbilityPressed(int Slot, KeyboardState Held)
        {
            if (ActiveInputManager != _deviceInput)
            {
                return false;
            }

            Keys AbilityKey = Keys.R;
            if (Slot == 1)
            {
                AbilityKey = Keys.G;
            }

            if (KeyPressed(AbilityKey, Held))
            {
                return true;
            }

            for (int P = 0; P < Pads.Count; P++)
            {
                if (Pads[P].AbilityPressed(Slot))
                {
                    return true;
                }
            }

            return false;
        }

        // Z, or up on the pad's directional pad, chooses the next arena deployable.
        public bool NextDeployablePressed(KeyboardState Held)
        {
            if (ActiveInputManager != _deviceInput)
            {
                return false;
            }

            if (KeyPressed(Keys.Z, Held))
            {
                return true;
            }

            for (int P = 0; P < Pads.Count; P++)
            {
                if (Pads[P].NextDeployablePressed())
                {
                    return true;
                }
            }

            return false;
        }

        // X, or the pad's left stick, puts the chosen arena deployable down.
        public bool DeployPressed(KeyboardState Held)
        {
            if (ActiveInputManager != _deviceInput)
            {
                return false;
            }

            if (KeyPressed(Keys.X, Held))
            {
                return true;
            }

            for (int P = 0; P < Pads.Count; P++)
            {
                if (Pads[P].DeployPressed())
                {
                    return true;
                }
            }

            return false;
        }

        // Ctrl, or the pad's right stick pushed in: the character crouches, and slides when it runs.
        public bool CrouchHeld(KeyboardState Held)
        {
            if (OwnsKeyboard && (Held.IsKeyDown(Keys.LeftControl) || Held.IsKeyDown(Keys.RightControl)))
            {
                return true;
            }

            // In a match of the arena, the sticks of the pad push for something else.
            if (MapManager.Arena != null)
            {
                return false;
            }

            foreach (GamepadInput Pad in Pads)
            {
                if (Pad.CrouchHeld())
                {
                    return true;
                }
            }

            return false;
        }

        // Shift, or the pad's left stick pushed in.
        public bool RunHeld(KeyboardState Held)
        {
            if (OwnsKeyboard && (Held.IsKeyDown(Keys.LeftShift) || Held.IsKeyDown(Keys.RightShift)))
            {
                return true;
            }

            if (MapManager.Arena != null)
            {
                return false;
            }

            foreach (GamepadInput Pad in Pads)
            {
                if (Pad.RunHeld())
                {
                    return true;
                }
            }

            return false;
        }

        // X, or B on the pad, rolls the character.
        public bool RollPressed(KeyboardState Held)
        {
            if (ActiveInputManager != _deviceInput)
            {
                return false;
            }

            if (KeyPressed(Keys.X, Held))
            {
                return true;
            }

            foreach (GamepadInput Pad in Pads)
            {
                if (Pad.RollPressed() && !Pad.CrouchHeld())
                {
                    return true;
                }
            }

            return false;
        }

        // Z, or B on the pad while the character crouches, lays it down or gets it up.
        public bool LieDownPressed(KeyboardState Held)
        {
            if (ActiveInputManager != _deviceInput)
            {
                return false;
            }

            if (KeyPressed(Keys.Z, Held))
            {
                return true;
            }

            foreach (GamepadInput Pad in Pads)
            {
                if (Pad.RollPressed() && Pad.CrouchHeld())
                {
                    return true;
                }
            }

            return false;
        }

        // T, or the pad's left shoulder while the character crouches, sits it on the ground, then lays it on its back.
        public bool RestPressed(KeyboardState Held)
        {
            if (ActiveInputManager != _deviceInput)
            {
                return false;
            }

            if (KeyPressed(Keys.T, Held))
            {
                return true;
            }

            foreach (GamepadInput Pad in Pads)
            {
                if (Pad.TakeCoverPressed() && Pad.CrouchHeld())
                {
                    return true;
                }
            }

            return false;
        }

        // F, or the pad's left shoulder, takes cover behind a wall and leaves it.
        public bool TakeCoverPressed(KeyboardState Held)
        {
            if (ActiveInputManager != _deviceInput)
            {
                return false;
            }

            if (KeyPressed(Keys.F, Held))
            {
                return true;
            }

            foreach (GamepadInput Pad in Pads)
            {
                if (Pad.TakeCoverPressed() && !Pad.CrouchHeld())
                {
                    return true;
                }
            }

            return false;
        }

        // Whether the jump is held down, for a flight that rises while it is.
        public bool JumpHeld(KeyboardState Held)
        {
            if (ActiveInputManager != _deviceInput)
            {
                return false;
            }

            if (OwnsKeyboard && Held.IsKeyDown(Keys.Space))
            {
                return true;
            }

            for (int P = 0; P < Pads.Count; P++)
            {
                if (Pads[P].JumpHeld())
                {
                    return true;
                }
            }

            return false;
        }

        public bool AttackPressed()
        {
            if (ActiveInputManager != _deviceInput)
            {
                return false;
            }

            if (MouseHelper.InputLeftButtonPressed())
            {
                return true;
            }

            for (int P = 0; P < Pads.Count; P++)
            {
                if (Pads[P].AttackPressed())
                {
                    return true;
                }
            }

            return false;
        }

        // The player drives its character in an action fight, seen from behind it.
        public ActionCamera StartActionView(PlayerCharacter Fighter)
        {
            // It goes on with another character of its group: the view already follows it.
            if (ActionView != null)
            {
                return ActionView;
            }

            ActionView = new ActionCamera(MapManager, Fighter, Camera, Session.View);
            Camera = ActionView.Camera;
            Session.View = CameraStyle.Orbit;
            return ActionView;
        }

        // The player leaves the character it drives in an action fight to the AI, and goes on with another one of its group, in the fight and after it.
        public void DriveInFight(PlayerCharacter NextFighter)
        {
            Session.TakeCharacter(NextFighter);
            Session.View = CameraStyle.Orbit;
            ActiveControlledCharacter = NextFighter;
            foreach (ActionPanel OpenPanel in ActionHolder.GetActionPanels())
            {
                if (OpenPanel is ActionPanelThirdPersonControlCharacter)
                {
                    ActionHolder.Remove(OpenPanel);
                    ActionHolder.AddToPanelListAndSelect(new ActionPanelThirdPersonControlCharacter(this, NextFighter, MapManager, ActionHolder));
                    // It looks through a camera of its own once the fight is over.
                    ActionView.CameraBeforeFight = Camera;
                }
            }

            ActionView.Follow(NextFighter);
            Camera = ActionView.Camera;
        }

        public bool IsInActionFight()
        {
            return ActionView != null;
        }

        // The fight is over: the player gets back the view it had, which goes to its place from where the fight was seen.
        public void EndActionView()
        {
            if (ActionView == null)
            {
                return;
            }

            Camera = ActionView.CameraBeforeFight;
            Camera.CameraPosition3D = ActionView.Camera.CameraPosition3D;
            Camera.LookAtTarget = ActionView.Camera.LookAtTarget;
            // The fight ends before the turn of the player to update, when nothing is placed from where it stands yet.
            WorldAnchor.Push(MapManager.ViewChunk(this));
            WorldAnchor.Look(Camera);
            WorldAnchor.Pop();
            Session.View = ActionView.ViewBeforeFight;
            ActionView = null;
        }

        // The commands of an action fight held or pressed this frame.
        public ActionInput ReadActionInput(KeyboardState Held)
        {
            ActionInput Input = new ActionInput();
            if (ActiveInputManager != _deviceInput)
            {
                return Input;
            }

            // The keys chosen to move, and the letters under the hand that leaves the mouse to the other.
            if (ActiveInputManager.InputLeftHold() || (OwnsKeyboard && Held.IsKeyDown(Keys.A)))
            {
                Input.Move.X = -1f;
            }
            else if (ActiveInputManager.InputRightHold() || (OwnsKeyboard && Held.IsKeyDown(Keys.D)))
            {
                Input.Move.X = 1f;
            }

            if (ActiveInputManager.InputUpHold() || (OwnsKeyboard && Held.IsKeyDown(Keys.W)))
            {
                Input.Move.Y = 1f;
            }
            else if (ActiveInputManager.InputDownHold() || (OwnsKeyboard && Held.IsKeyDown(Keys.S)))
            {
                Input.Move.Y = -1f;
            }

            if (OwnsKeyboard)
            {
                Input.Sprints = Held.IsKeyDown(Keys.LeftShift) || Held.IsKeyDown(Keys.RightShift);
                Input.Attacks = MouseHelper.InputLeftButtonPressed();
                Input.Guards = MouseHelper.InputRightButtonHold();
                Input.Dodges = KeyPressed(Keys.Space, Held);
                Input.SwitchesTarget = KeyPressed(Keys.Tab, Held);
                Input.OpensShortcuts = KeyPressed(Keys.K, Held);
                Input.TakesStairs = KeyPressed(Keys.Enter, Held);
                if (KeyPressed(Keys.Q, Held))
                {
                    Input.CharacterStep = -1;
                }
                else if (KeyPressed(Keys.E, Held))
                {
                    Input.CharacterStep = 1;
                }

                Input.PartyOrder = ReadPartyOrder(Held);
                for (int S = 0; S < ActionShortcuts.SlotCount; S++)
                {
                    if (KeyPressed(Keys.D1 + S, Held) || KeyPressed(Keys.NumPad1 + S, Held))
                    {
                        Input.Shortcut = S;
                    }
                }
            }

            foreach (GamepadInput Pad in Pads)
            {
                Pad.ReadActionInput(Input);
            }

            return Input;
        }

        // What the pads of the player ask of a wheel of choices this frame. Nothing while a replay plays for the player.
        public WheelInput ReadWheelInput()
        {
            WheelInput Input = new WheelInput();
            if (ActiveInputManager != _deviceInput)
            {
                return Input;
            }

            foreach (GamepadInput Pad in Pads)
            {
                Pad.ReadWheelInput(Input);
            }

            return Input;
        }

        public bool HasPad()
        {
            return Pads.Count > 0;
        }

        // The player with a pad wants to choose what its wheel holds.
        public bool ShortcutChoicePressed()
        {
            if (ActiveInputManager != _deviceInput)
            {
                return false;
            }

            foreach (GamepadInput Pad in Pads)
            {
                if (Pad.ShortcutChoicePressed())
                {
                    return true;
                }
            }

            return false;
        }

        // The keys around the hand that moves the character.
        private ActionOrders.Orders ReadPartyOrder(KeyboardState Held)
        {
            if (KeyPressed(Keys.F, Held))
            {
                return ActionOrders.Orders.AttackTarget;
            }

            if (KeyPressed(Keys.R, Held))
            {
                return ActionOrders.Orders.StayClose;
            }

            if (KeyPressed(Keys.C, Held))
            {
                return ActionOrders.Orders.FallBack;
            }

            if (KeyPressed(Keys.V, Held))
            {
                return ActionOrders.Orders.FightFreely;
            }

            return ActionOrders.Orders.None;
        }

        public bool PausePressed()
        {
            if (KeyPressed(Keys.P))
            {
                return true;
            }

            for (int P = 0; P < Pads.Count; P++)
            {
                if (Pads[P].PausePressed())
                {
                    return true;
                }
            }

            return false;
        }

        public bool PreviousPressed()
        {
            if (KeyPressed(Keys.Q))
            {
                return true;
            }

            for (int P = 0; P < Pads.Count; P++)
            {
                if (Pads[P].PreviousPressed())
                {
                    return true;
                }
            }

            return false;
        }

        public bool NextPressed()
        {
            if (KeyPressed(Keys.E))
            {
                return true;
            }

            for (int P = 0; P < Pads.Count; P++)
            {
                if (Pads[P].NextPressed())
                {
                    return true;
                }
            }

            return false;
        }

        public void Update(GameTime gameTime)
        {
            UpdateEncounterNotice(MapManager.Encounters.GetFollowedEncounter(this), gameTime.ElapsedGameTime.TotalSeconds);
            ShownMessageRemaining = Math.Max(0d, ShownMessageRemaining - gameTime.ElapsedGameTime.TotalSeconds);
            if (KeyPressed(Keys.F9))
            {
                MapManager.ShowColliders = !MapManager.ShowColliders;
            }

            if (KeyPressed(Keys.F8))
            {
                MapManager.ShowPassTimings = !MapManager.ShowPassTimings;
            }
        
        
            TrackRightClick();
            if (ActionHolder.HasSubPanels)
            {
                UpdateOpenPanel(gameTime);
            }
            else if (ActionHolder.HasMainPanel)
            {
                ActionHolder.GetMainPanel().Update(gameTime);
            }

            UpdateFightCamera(gameTime);
        }

        // The open menu belongs to this player, so the input of this player closes it and not that of the whole machine.
        void UpdateOpenPanel(GameTime gameTime)
        {
            ActionPanel OpenPanel = ActionHolder.Last();
            if (OpenPanel.CanCancel && CancelPressed())
            {
                MapManager.sndCancel.Play();
                OpenPanel.CancelPanel();
            }
            else
            {
                OpenPanel.DoUpdate(gameTime);
            }

            EndKeys();
        }

        // The wheel zooms the view of the pane under the mouse, unless a menu of the player used it this frame.
        int GetFightZoom()
        {
            bool WheelUsed = WheelUsedByMenu;
            WheelUsedByMenu = false;
            if (WheelUsed || !IsMouseInPane())
            {
                return 0;
            }

            return MouseHelper.InputMouseWheelValue();
        }

        // The middle button grabs the ground and drags the fight view.
        Vector2 GetFightDrag()
        {
            if (MouseHelper.MouseStateCurrent.MiddleButton != ButtonState.Pressed || MouseHelper.MouseStateLast.MiddleButton != ButtonState.Pressed)
            {
                return Vector2.Zero;
            }

            return new Vector2(MouseHelper.MouseStateCurrent.X - MouseHelper.MouseStateLast.X, MouseHelper.MouseStateCurrent.Y - MouseHelper.MouseStateLast.Y);
        }

        // The mouse at an edge of the pane, or W, A, S and D, pan the fight view; the encounter menus use the arrows.
        // The edge only pans while the game window has the focus: a mouse left by another window must not carry the view away.
        Vector2 GetFightPan()
        {
            Vector2 Pan = Vector2.Zero;
            if (!OwnsKeyboard && Pads.Count > 0)
            {
                return Pan;
            }

            int MouseX = MouseHelper.MouseStateCurrent.X;
            int MouseY = MouseHelper.MouseStateCurrent.Y;
            if (MouseHelper.WindowActive && Pane.Contains(MouseX, MouseY))
            {
                if (MouseX < Pane.Left + FightEdgePixels)
                {
                    Pan.X -= 1f;
                }
                else if (MouseX >= Pane.Right - FightEdgePixels)
                {
                    Pan.X += 1f;
                }
                if (MouseY < Pane.Top + FightEdgePixels)
                {
                    Pan.Y += 1f;
                }
                else if (MouseY >= Pane.Bottom - FightEdgePixels)
                {
                    Pan.Y -= 1f;
                }
            }

            KeyboardState Held = Microsoft.Xna.Framework.Input.Keyboard.GetState();
            if (Held.IsKeyDown(Keys.D))
            {
                Pan.X += 1f;
            }
            if (Held.IsKeyDown(Keys.A))
            {
                Pan.X -= 1f;
            }
            if (Held.IsKeyDown(Keys.W))
            {
                Pan.Y += 1f;
            }
            if (Held.IsKeyDown(Keys.S))
            {
                Pan.Y -= 1f;
            }
            return Pan;
        }

        // A right press released without moving the mouse is a click; one that moved it turned the camera.
        // The click is for the panel that was open at the press: the panel under one that the press closed stays open.
        void TrackRightClick()
        {
            RightClicked = false;
            if (MouseHelper.InputRightButtonPressed())
            {
                RightDragPixels = 0f;
                RightPressedPanel = ActionHolder.Last();
            }
            else if (MouseHelper.InputRightButtonHold())
            {
                RightDragPixels += Math.Abs(MouseHelper.MouseStateCurrent.X - MouseHelper.MouseStateLast.X) + Math.Abs(MouseHelper.MouseStateCurrent.Y - MouseHelper.MouseStateLast.Y);
            }

            if (MouseHelper.InputRightButtonReleased() && RightDragPixels < RightClickDragLimit && ActionHolder.Last() == RightPressedPanel && IsMouseInPane())
            {
                RightClicked = true;
            }
        }

        // Escape or the cancel key for the player at the keyboard, a pad's cancel, or a right click in the pane. A right drag only turns the camera.
        public bool CancelPressed()
        {
            if (OwnsKeyboard && (KeyPressed(Keys.Escape) || KeyboardHelper.InputCancelPressed()))
            {
                return true;
            }

            // A replay can replace the controls while the physical devices are still assigned.
            if (ActiveInputManager != _deviceInput && ActiveInputManager.InputCancelPressed())
            {
                return true;
            }

            for (int P = 0; P < Pads.Count; P++)
            {
                if (Pads[P].InputCancelPressed())
                {
                    return true;
                }
            }

            return RightClicked;
        }

        // A turn-based fight is watched from above with the life camera, following the combatant whose turn it is.
        // The previous camera comes back once the fight ends.
        void UpdateFightCamera(GameTime gameTime)
        {
            bool Fighting = Session != null && Session.Fighting && GameScreen.GraphicsDevice != null;
            if (!Fighting)
            {
                if (FightView != null)
                {
                    Camera = FightView.CameraBeforeFight;
                    FightView = null;
                }

                return;
            }

            if (FightView == null)
            {
                FightView = new FightCamera(GameScreen.GraphicsDevice, this, Camera);
            }

            Camera = FightView.Camera;
            PlayerCharacter WatchedFighter = Session.Controlled;
            OverworldEncounter Encounter = MapManager.Encounters.GetFollowedEncounter(this);
            if (Encounter != null && !Encounter.RealTime && Encounter.Fight.Acting != null)
            {
                WatchedFighter = Encounter.Fight.Acting;
            }
            FightView.Update(WatchedFighter, (float)gameTime.ElapsedGameTime.TotalSeconds, GetFightPan(), GetFightDrag(), GetFightZoom(), Pane.Height);
        }

        public string UpdateCharacterSave(bool SaveDue, bool ManualSave)
        {
            if (!SaveDue && string.IsNullOrEmpty(PendingCharacterSavePartyId))
            {
                return string.Empty;
            }
            if (Session == null || string.IsNullOrEmpty(Session.PartyId))
            {
                PendingCharacterSavePartyId = null;
                ReportPendingCharacterSave = false;
                if (ManualSave)
                {
                    return "No character joined.";
                }
                return string.Empty;
            }

            if (PendingCharacterSavePartyId != Session.PartyId)
            {
                PendingCharacterSavePartyId = null;
                ReportPendingCharacterSave = false;
            }
            if (SaveDue)
            {
                PendingCharacterSavePartyId = Session.PartyId;
                ReportPendingCharacterSave |= ManualSave;
            }
            if (PendingCharacterSavePartyId == null)
            {
                return string.Empty;
            }

            string PendingMessage = string.Empty;
            if (ManualSave)
            {
                PendingMessage = "Character save queued until you can save in the overworld.";
            }
            PartyMember Member = MapManager.Home.Party.Find(Session.PartyId);
            if (Member == null || Member.Body == null)
            {
                return PendingMessage;
            }
            PlayerCharacter Character = Member.Body;
            if (Character.SceneHold != null || Character.Combat.CombatEncounter != null || Character.Combat.InPractice || Character.Combat.Dying || Character.Life.Away.Busy)
            {
                return PendingMessage;
            }

            MapInfo Here = Character.SharedMapContex.CurrentMapInfo;
            WorldSlot Slot = WorldStream.Slot;
            if (Here == null || Slot == null || !Slot.Holds(Here.ChunkX, Here.ChunkZ)
                || !WorldStream.ByCoord.TryGetValue(WorldStream.Key(Here.ChunkX, Here.ChunkZ), out MapInfo Overworld) || Overworld != Here)
            {
                return PendingMessage;
            }
            bool ReportSuccess = ReportPendingCharacterSave;
            PendingCharacterSavePartyId = null;
            ReportPendingCharacterSave = false;
            if (!CharacterSave.Save(Character, CharacterSave.GetWorldName(Slot), Here, out string Message))
            {
                Character.Logs.AddLog(Message);
                return Message;
            }
            if (ReportSuccess)
            {
                return Message;
            }
            return string.Empty;
        }

        public void ShowMessage(string Message)
        {
            ShownMessage = Message;
            ShownMessageRemaining = 4d;
        }

        public void Draw(CustomSpriteBatch g)
        {
            Viewport Previous = g.GraphicsDevice.Viewport;
            if (Pane.Width > 0 && Pane.Height > 0)
            {
                g.GraphicsDevice.Viewport = new Viewport(Pane);
            }
            ActionPanel ForegroundPanel = null;
            if (ActionHolder.HasSubPanels)
            {
                ForegroundPanel = ActionHolder.Last();
            }
            // The admin menu and a scene draw the whole pane themselves.
            if (ForegroundPanel is ActionPanelAdminMenu || ForegroundPanel is ActionPanelPlayScene || ForegroundPanel is ActionPanelShowScene || ForegroundPanel is ActionPanelShowEditedScene)
            {
                ForegroundPanel.Draw(g);
                g.GraphicsDevice.Viewport = Previous;
                return;
            }
            bool ForegroundDrawsWorld = ForegroundPanel is ActionPanelThirdPersonControlCharacter || ForegroundPanel is ActionPanelTopDownControlCharacter || ForegroundPanel is ActionPanelFreeCam;
            if (ActionHolder.HasMainPanel && !ForegroundDrawsWorld)
            {
                ActionHolder.GetMainPanel().Draw(g);
            }
            // The logs fill the screen: nothing of the HUD is drawn over them.
            if (ForegroundPanel is ActionPanelViewLogs)
            {
                ForegroundPanel.Draw(g);
                g.GraphicsDevice.Viewport = Previous;
                return;
            }
            // What stands in the world goes under the menu.
            bool IsMenuOpen = ForegroundPanel != null && !ForegroundDrawsWorld;
            if (IsMenuOpen)
            {
                DrawWorldCursor(g);
                DrawHeadHealth(g);
            }
            if (ForegroundPanel != null)
            {
                ForegroundPanel.Draw(g);
            }
            if (!IsMenuOpen)
            {
                DrawWorldCursor(g);
                DrawHeadHealth(g);
            }
            if (Camera != null)
            {
                Viewport LocalPane = g.GraphicsDevice.Viewport;
                LocalPane.X = 0;
                LocalPane.Y = 0;
                SpeechBubbles.Draw(g, MapManager.fntMenuText, LocalPane, Camera.View, Camera.Projection, Camera.LookAtTarget);
            }
            if (ShownMessageRemaining > 0d)
            {
                TextHelper.DrawText(g, ShownMessage, new Vector2(40, g.GraphicsDevice.Viewport.Height - 76), Color.White);
            }

            if (MapManager.ShowColliders && Camera != null)
            {
                MapManager.DrawColliders(g, Camera);
            }

            if (NeedsPeek())
            {
                PlayerCharacter SelectedWho;

                if (Session == null)
                {
                    SelectedWho = null;
                }
                else
                {
                    SelectedWho = Session.InformationCharacter;
                }

                NeedsBar.Draw(g, SelectedWho);
            }

            if (Session != null && !ActionHolder.HasSubPanels && (Session.View == CameraStyle.Eyes || Session.View == CameraStyle.Orbit) && Session.Controlled != null)
            {
                NoiseBar.Draw(g, Session.Controlled, NeedsPeek());
            }

            DrawCameraReadout(g);
            if (MapManager.ShowPassTimings)
            {
                int TimingsX = Math.Max(8, Pane.Width - LifeSimPassTimings.BoxWidth - 8);
                int TimingsHeight = LifeSimRenderResources.Get(g.GraphicsDevice).PassTimings.Draw(g, TimingsX, 74);
                TownMass.FarCounts.Draw(g, TimingsX, 74 + TimingsHeight + 8);
            }

            DrawHealth(g);
            DrawEncounterNotice(g);
            DrawTurnAnnouncement(g);
            g.GraphicsDevice.Viewport = Previous;
        }

        void UpdateEncounterNotice(OverworldEncounter Encounter, double ElapsedSeconds)
        {
            EncounterNoticeRemaining = Math.Max(0d, EncounterNoticeRemaining - ElapsedSeconds);
            if (Encounter != ObservedEncounter)
            {
                ObservedEncounter = Encounter;
                EncounterNoticeShown = false;
            }

            InLocalEncounter = false;
            if (Encounter != null && Session != null)
            {
                InLocalEncounter = Session.Controlled != null && Encounter.Fight.Bodies.Contains(Session.Controlled);
                for (int A = 0; A < Session.Assigned.Count && !InLocalEncounter; A++)
                {
                    InLocalEncounter = Encounter.Fight.Bodies.Contains(Session.Assigned[A]);
                }
            }

            if (InLocalEncounter && !EncounterNoticeShown)
            {
                EncounterNoticeRemaining = EncounterNoticeDuration;
                if (Encounter.RealTime)
                {
                    EncounterNoticeRemaining = RealTimeEncounterNoticeDuration;
                }

                EncounterNoticeShown = true;
            }
        }

        // The hit points of every combatant of an encounter, above their heads.
        void DrawHeadHealth(CustomSpriteBatch g)
        {
            if (GameScreen.sprPixel == null || TextHelper.fntShadowFont == null || Session == null || Camera == null)
            {
                return;
            }

            foreach (OverworldEncounter SeenEncounter in MapManager.Encounters.ListEncounter)
            {
                HealthBars.DrawAboveHeads(g, SeenEncounter, Camera.View, Camera.Projection, Camera.LookAtTarget);
            }
        }

        // The controlled character's hit points, and those of every combatant in a list when the player fights in an encounter.
        void DrawHealth(CustomSpriteBatch g)
        {
            if (GameScreen.sprPixel == null || TextHelper.fntShadowFont == null || Session == null)
            {
                return;
            }

            if (Session.Controlled != null && Session.Controlled.MaxHP > 0)
            {
                HealthBars.DrawControlled(g, Session.Controlled);
            }
            if (InLocalEncounter && ObservedEncounter != null)
            {
                HealthBars.DrawRoster(g, ObservedEncounter, Session.Controlled);
                if (!HasEncounterPanel())
                {
                    DrawWaitingLog(g, ObservedEncounter);
                }
            }
        }

        // Between this player's turns no encounter panel is open, so the log and whose turn it is are drawn here.
        static void DrawWaitingLog(CustomSpriteBatch g, OverworldEncounter Encounter)
        {
            Skirmish Fight = Encounter.Fight;
            EncounterLogText.DrawHeader(g, "Round " + Fight.Round, 80);
            if (!Encounter.RealTime && Fight.Acting != null)
            {
                EncounterLogText.DrawHeader(g, Encounter.GetTurnName(Fight.Acting) + "'s turn, " + Fight.Acting.Combat.ActionsLeft + " actions left", 104);
            }
            EncounterLogText.Draw(g, Fight, 140, WaitingLogHeight);
        }

        bool HasEncounterPanel()
        {
            foreach (ActionPanel OpenPanel in ActionHolder.GetActionPanels())
            {
                if (OpenPanel is OverworldEncounterPanel || OpenPanel is ActionPanelOverworldEncounterSpectator)
                {
                    return true;
                }
            }

            return false;
        }

        // "Goblin Warrior 2 turn" across the screen while the encounter announces a new turn.
        void DrawTurnAnnouncement(CustomSpriteBatch g)
        {
            if (TextHelper.fntShadowFont == null || !InLocalEncounter || ObservedEncounter == null || !ObservedEncounter.AnnouncingTurn)
            {
                return;
            }

            string Text = ObservedEncounter.GetTurnName(ObservedEncounter.AnnouncedCombatant) + " turn";
            Vector2 TextSize = TextHelper.fntShadowFont.MeasureString(Text);
            int Width = g.GraphicsDevice.Viewport.Width;
            int Height = g.GraphicsDevice.Viewport.Height;
            float Scale = Math.Min(2f, (Width - 24f) / TextSize.X);
            Vector2 Size = TextSize * Scale;
            Vector2 Position = new Vector2((Width - Size.X) / 2f, Height * 0.35f);
            if (GameScreen.sprPixel != null)
            {
                g.Draw(GameScreen.sprPixel, new Rectangle((int)Position.X - 10, (int)Position.Y - 4, (int)Size.X + 20, (int)Size.Y + 8), new Color(0, 0, 0, 190));
            }

            TextHelper.DrawText(g, Text, Position, Color.White, Scale);
        }

        void DrawEncounterNotice(CustomSpriteBatch g)
        {
            if (TextHelper.fntShadowFont == null || (EncounterNoticeRemaining <= 0d && !InLocalEncounter))
            {
                return;
            }

            bool Announcing = EncounterNoticeRemaining > 0d;
            string Text;
            if (Announcing)
            {
                Text = "ENCOUNTER";
            }
            else
            {
                Text = "IN ENCOUNTER";
            }
            Vector2 TextSize = TextHelper.fntShadowFont.MeasureString(Text);
            int Width = g.GraphicsDevice.Viewport.Width;
            int Height = g.GraphicsDevice.Viewport.Height;
            float Scale;
            if (Announcing)
            {
                Scale = Math.Min(3f, (Width - 24f) / TextSize.X);
            }
            else
            {
                Scale = 1f;
            }
            Vector2 Size = TextSize * Scale;
            float Selectedy;

            if (Announcing)
            {
                Selectedy = Height * 0.2f;
                if (ObservedEncounter != null && ObservedEncounter.RealTime)
                {
                    // Over the foe that runs in, not across it.
                    Selectedy = Height * 0.06f;
                }
            }
            else
            {
                Selectedy = 12f;
            }

            Vector2 Position = new Vector2((Width - Size.X) / 2f, Selectedy);
            if (GameScreen.sprPixel != null)
            {
                g.Draw(GameScreen.sprPixel, new Rectangle((int)Position.X - 10, (int)Position.Y - 4, (int)Size.X + 20, (int)Size.Y + 8), new Color(0, 0, 0, 190));
            }

            Color SelectedTextColor;

            if (Announcing)
            {
                SelectedTextColor = Color.OrangeRed;
            }
            else
            {
                SelectedTextColor = Color.White;
            }

            TextHelper.DrawText(g, Text, Position, SelectedTextColor, Scale);
        }

        void DrawWorldCursor(CustomSpriteBatch g)
        {
            if (Camera == null || !ActionHolder.HasMainPanel)
            {
                return;
            }

            ActionPanel MainPanel = ActionHolder.GetMainPanel();
            ActionPanel ActivePanel;
            if (ActionHolder.HasSubPanels)
            {
                ActivePanel = ActionHolder.Last();
            }
            else
            {
                ActivePanel = MainPanel;
            }
            if (CursorInput.UsingMouse)
            {
                return;
            }
            if (ActivePanel is ActionPanelThirdPersonControlCharacter || ActivePanel is ActionPanelTopDownControlCharacter)
            {
                return;
            }
            if (!(MainPanel is ActionPanelLifeCursor) && !(MainPanel is ActionPanelFreeCam))
            {
                return;
            }

            if (ActivePanel is ActionPanelLifeSimPlayer PlayerPanel && !PlayerPanel.HasTarget)
            {
                return;
            }

            MapManager.DrawCursorColumn(g, Camera, Cursor.WorldPosition);
        }

        void DrawCameraReadout(CustomSpriteBatch g)
        {
            if (Camera == null || g == null)
            {
                return;
            }

            Vector3 Eye = Camera.CameraPosition3D;
            Vector3 At = Camera.LookAtTarget;
            Vector3 Delta = At - Eye;
            float Flat = (float)Math.Sqrt(Delta.X * Delta.X + Delta.Z * Delta.Z);
            float Pitch = MathHelper.ToDegrees((float)Math.Atan2(Delta.Y, Flat));
            float Yaw = MathHelper.ToDegrees((float)Math.Atan2(Delta.X, Delta.Z));
            string Line1 = "Cam  " + Eye.X.ToString("0.0") + "  " + Eye.Y.ToString("0.0") + "  " + Eye.Z.ToString("0.0");
            string Line2 = "At  " + At.X.ToString("0.0") + "  " + At.Y.ToString("0.0") + "  " + At.Z.ToString("0.0");
            string Line3 = "Yaw  " + Yaw.ToString("0.0") + "   Pitch  " + Pitch.ToString("0.0");
            int BoxW = 460;
            int BoxH = 58;
            int X = Math.Max(8, Pane.Width - BoxW - 8);
            int Y = 8;
            Texture2D Pixel = GameScreen.sprPixel;
            if (Pixel != null)
            {
                g.Draw(Pixel, new Rectangle(X - 6, Y - 4, BoxW, BoxH), new Color(0, 0, 0, 170));
            }

            TextHelper.DrawText(g, Line1, new Vector2(X, Y), Color.White);
            TextHelper.DrawText(g, Line2, new Vector2(X, Y + 16), Color.White);
            TextHelper.DrawText(g, Line3, new Vector2(X, Y + 32), Color.White);
        }

        public bool NeedsPeek()
        {
            return NeedsPeek(Microsoft.Xna.Framework.Input.Keyboard.GetState());
        }

        public bool NeedsPeek(KeyboardState Now)
        {
            bool Held = OwnsKeyboard && Now.IsKeyDown(Keys.Tab);
            for (int P = 0; P < Pads.Count; P++)
            {
                if (Pads[P].DPadUpHeld())
                {
                    Held = true;
                    break;
                }
            }

            if (!Held || !ActionHolder.HasMainPanel)
            {
                return false;
            }

            ActionPanel Top;
            if (ActionHolder.HasSubPanels)
            {
                Top = ActionHolder.Last();
            }
            else
            {
                Top = ActionHolder.GetMainPanel();
            }
            return Top is ActionPanelLifeCursor || Top is ActionPanelPracticeMenu || Top is ActionPanelPracticeStride || Top is ActionPanelThirdPersonControlCharacter
                || Top is ActionPanelTopDownControlCharacter || Top is ActionPanelFreeCam || Top is ActionPanelBuildCursor;
        }
    }
}
