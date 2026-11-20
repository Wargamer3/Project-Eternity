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
    public class PlayerOverseer
    {
        private readonly NavMapGameManager MapManager;

        public List<PlayerCharacter> ListControlledCharacter;
        private KnowledgeContainer Knowledge;
        public Camera3D Camera;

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

        const double EncounterNoticeDuration = 4d;
        OverworldEncounter ObservedEncounter;
        bool EncounterNoticeShown;
        double EncounterNoticeRemaining;
        bool InLocalEncounter;

        readonly List<GamepadInput> Pads;
        readonly ProjectEternity.GameScreens.BattleMapScreen.KeyboardInput Keyboard;

        public PlayerOverseer(NavMapGameManager MapManager, MapInfo CurrentMapInfo)
        {
            CursorInput = new CursorInput();
            Pads = new List<GamepadInput>();
            Keyboard = new ProjectEternity.GameScreens.BattleMapScreen.KeyboardInput();
            this.MapManager = MapManager;

            Session = new PlaySession();
            Session.User = this;
            Session.Home = MapManager.Home;
            ListControlledCharacter = Session.Assigned;
            ActiveInputManager = Keyboard;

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
            Session.ToggleAssigned(CharacterToControl);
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

        public bool TakeToolKeys(ActionPanel Current)
        {
            if (KeyPressed(Keys.O))
            {
                MapManager.PushScreen(new OptionMenu());
                EndKeys();
                return true;
            }

            if (KeyPressed(Keys.F1))
            {
                Session.ApplyKey(Keys.F1);
                if (Session.AdminOpen)
                {
                    ActionHolder.AddToPanelListAndSelect(new ActionPanelAdminMenu(this, MapManager, ActionHolder));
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

        public bool SpellPressed()
        {
            if (KeyPressed(Keys.C))
            {
                return true;
            }

            for (int P = 0; P < Pads.Count; P++)
            {
                if (Pads[P].SpellPressed())
                {
                    return true;
                }
            }

            return false;
        }

        public bool JumpPressed()
        {
            if (KeyPressed(Keys.Space))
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
            if ((Session != null && Session.SynchronizeDungeonReturn(MapManager.Home.Dungeon) == true))
            {
                List<ActionPanel> ListPanels = ActionHolder.GetActionPanels();
                for (int P = ListPanels.Count - 1; P >= 0; P--)
                {
                    if (ListPanels[P] is ActionPanelDungeonSpells)
                    {
                        ActionHolder.Remove(ListPanels[P]);
                    }
                }
        
                if (ActionHolder.HasMainPanel)
                {
                    ActionPanel Root = ActionHolder.GetMainPanel();
                    if (Root is ActionPanelLifeCursor)
                    {
                        Root.OnSelect();
                    }
                    else if (Root is ActionPanelThirdPersonControlCharacter CharacterPanel)
                    {
                        CharacterPanel.FrameCharacter();
                    }
                }
            }
        
            UpdateEncounterNotice(MapManager.Encounters.Current, gameTime.ElapsedGameTime.TotalSeconds);
        
            if (KeyPressed(Keys.F9))
            {
                MapManager.ShowColliders = !MapManager.ShowColliders;
            }
        
        
            if (ActionHolder.HasSubPanels)
            {
                ActionHolder.Last().Update(gameTime);
            }
            else if (ActionHolder.HasMainPanel)
            {
                ActionHolder.GetMainPanel().Update(gameTime);
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            Viewport Previous = g.GraphicsDevice.Viewport;
            if (Pane.Width > 0 && Pane.Height > 0)
            {
                g.GraphicsDevice.Viewport = new Viewport(Pane);
            }
            if (ActionHolder.HasMainPanel)
            {
                ActionHolder.GetMainPanel().Draw(g);
            }
            if (ActionHolder.HasSubPanels)
            {
                ActionHolder.Last().Draw(g);
            }

            DrawWorldCursor(g);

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
            DrawEncounterNotice(g);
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
            if (Encounter != null && Session != null && !Session.InDungeon)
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
                EncounterNoticeShown = true;
            }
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
            if ((Session != null && Session.InDungeon == true))
            {
                if (Session.View == CameraStyle.Life && ActivePanel is ActionPanelLifeCursor DungeonPanel && DungeonPanel.HasTarget)
                {
                    MapManager.DrawCursorColumn(g, Camera, Session.DungeonCursorPosition);
                }
                return;
            }
            if (CursorInput.UsingMouse)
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
