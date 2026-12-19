using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The admin menu opened inside a dungeon: the floor's seed, the characters on it and its baked light, over the party's own camera.
    public sealed class ActionPanelDungeonEditor : ActionPanelAdminMenu
    {
        readonly WorldEditorUI UI;
        readonly WorldEditorInput Input;
        readonly DungeonAdmin Dungeon;

        public ActionPanelDungeonEditor(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Holder)
            : base(Owner, MapManager, Holder, false)
        {
            UI = new WorldEditorUI();
            Input = new WorldEditorInput();
            Dungeon = new DungeonAdmin(Owner, MapManager);
        }

        public override void OnSelect()
        {
            Input.Open(Owner);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Dungeon.Floor() == null)
            {
                Play();
                return;
            }

            ControllerHelper Pad = Owner.GetEditorPad();
            MouseState MouseNow = Mouse.GetState();
            KeyboardState KeysNow = Keyboard.GetState();
            Input.ChooseDevice(Owner, Pad, MouseNow, KeysNow);
            if (Input.IsPadActive())
            {
                ReadControllerFrame(gameTime, Pad);
            }
            else if (Owner.OwnsKeyboard)
            {
                ReadFrame(MouseNow, KeysNow);
            }
            Owner.EndKeys();
        }

        // The pad reads like the mouse; B is Escape and the shoulder buttons change tabs.
        void ReadControllerFrame(GameTime Time, ControllerHelper Pad)
        {
            MouseState MouseNow = Input.ReadPadPointer(Pad, Owner.Pane, Time);
            KeyboardState KeysNow = new KeyboardState();
            if (Pad.IsButtonDown(Buttons.B))
            {
                KeysNow = new KeyboardState(Keys.Escape);
            }
            else if (MouseNow.LeftButton == ButtonState.Released && Input.PreviousMouse.LeftButton == ButtonState.Released)
            {
                int Step = 0;
                if (Pad.IsButtonPressed(Buttons.RightShoulder))
                {
                    Step++;
                }
                if (Pad.IsButtonPressed(Buttons.LeftShoulder))
                {
                    Step--;
                }
                if (Step != 0)
                {
                    Dungeon.Tab(Convert.ToInt32(Dungeon.Page) + Step);
                    UI.First = 0;
                }
            }
            ReadFrame(MouseNow, KeysNow);
        }

        void ReadFrame(MouseState MouseNow, KeyboardState KeysNow)
        {
            ReadCommands(MouseNow, KeysNow);
            Input.EndFrame(MouseNow, KeysNow);
        }

        void ReadCommands(MouseState MouseNow, KeyboardState KeysNow)
        {
            DungeonFloor Floor = Dungeon.Floor();
            if (Floor == null || Input.Pressed(KeysNow, Keys.F1) || (Input.Pressed(KeysNow, Keys.Escape) && !Dungeon.Back()))
            {
                Play();
                return;
            }

            Input.PlacePointer(MouseNow, Owner.Pane);
            if (Dungeon.Seeds.EditingSeed)
            {
                Dungeon.Seeds.ReadSeed(KeysNow, Input.PreviousKeys);
            }

            Layout(Floor);
            bool ControlHeld = KeysNow.IsKeyDown(Keys.LeftControl) || KeysNow.IsKeyDown(Keys.RightControl);
            if (Dungeon.Page == DungeonAdmin.Pages.Floor && ControlHeld && Input.Pressed(KeysNow, Keys.Z))
            {
                Dungeon.FloorTools.StepHistory(false);
            }
            if (Dungeon.Page == DungeonAdmin.Pages.Floor && ControlHeld && Input.Pressed(KeysNow, Keys.Y))
            {
                Dungeon.FloorTools.StepHistory(true);
            }
            int Wheel = Math.Sign(MouseNow.ScrollWheelValue - Input.PreviousMouse.ScrollWheelValue);
            if (Wheel != 0 && Dungeon.Page == DungeonAdmin.Pages.Characters)
            {
                if (Input.Pointer.X < UI.View.X)
                {
                    UI.First -= Wheel * 3;
                }
                else if (Input.Pointer.X >= UI.View.Right)
                {
                    Dungeon.Inspector.First -= Wheel * 3;
                }
            }

            if (MouseNow.LeftButton != ButtonState.Pressed || Input.PreviousMouse.LeftButton == ButtonState.Pressed)
            {
                return;
            }

            EditorButton Button = UI.At(Input.Pointer);
            if (Button == null)
            {
                if (Dungeon.Page == DungeonAdmin.Pages.Floor)
                {
                    ClickFloor(Floor);
                }
                return;
            }

            if (Button.Control == EditorControls.Play)
            {
                Play();
                return;
            }

            if (Button.Control == EditorControls.Tab)
            {
                UI.First = 0;
            }
            Dungeon.Command(Button, Floor);
        }

        // A click on the floor plan or in the view picks the cell for the Floor page's tool.
        void ClickFloor(DungeonFloor Floor)
        {
            Point Cell;
            if (UI.GetPlanCell(Input.Pointer, out Cell))
            {
                Dungeon.FloorTools.ClickCell(Cell);
                return;
            }
            if (!UI.View.Contains(Input.Pointer) || Owner.Camera == null)
            {
                return;
            }
            Viewport Pane = LocalPane();
            Vector3 Near = Pane.Unproject(new Vector3(Input.Pointer.X, Input.Pointer.Y, 0f), Owner.Camera.Projection, Owner.Camera.View, Matrix.Identity);
            Vector3 Far = Pane.Unproject(new Vector3(Input.Pointer.X, Input.Pointer.Y, 1f), Owner.Camera.Projection, Owner.Camera.View, Matrix.Identity);
            Vector3 Direction = Far - Near;
            float Distance = Direction.Length();
            Direction.Normalize();
            if (DungeonView.Pick(Floor, new Ray(Near, Direction), Distance, out Cell))
            {
                Dungeon.FloorTools.ClickCell(Cell);
            }
        }

        Viewport LocalPane()
        {
            return new Viewport(0, 0, Owner.Pane.Width, Owner.Pane.Height);
        }

        void Layout(DungeonFloor Floor)
        {
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(GameScreen.GraphicsDevice);
            Dungeon.Seeds.Refresh();
            Dungeon.FloorTools.Refresh(Floor);
            Point Units = UI.BeginScaledLayout(Owner.Pane.Width, Owner.Pane.Height);
            UI.LayoutDungeon(Units.X, Units.Y, Dungeon, Floor, Resources.DungeonLight.Status(Floor), MapManager.Home.Funds);
            UI.EndScaledLayout();
        }

        void Play()
        {
            OnCancelPanel();
            RemoveFromPanelList(this);
        }

        public override void Draw(CustomSpriteBatch Batch)
        {
            DungeonFloor Floor = Dungeon.Floor();
            if (Floor == null || Owner.Camera == null)
            {
                return;
            }

            MapManager.DrawChunks(Batch, Owner.Camera, null, null, Owner.Session);
            MapManager.BeginOverlay(Batch);
            Matrix PreviousScale = Batch.Scale;
            Batch.End();
            Batch.Scale = Matrix.Identity;
            Batch.Begin();
            Layout(Floor);
            if (Dungeon.Page == DungeonAdmin.Pages.Floor)
            {
                Dungeon.FloorTools.DrawMarks(Batch, LocalPane(), Owner.Camera.View, Owner.Camera.Projection, UI.View);
            }
            UI.Draw(Batch, Input.Pointer);
            Input.DrawPadPointer(Batch, UI.View, true);
            Batch.End();
            Batch.Scale = PreviousScale;
            Batch.Begin();
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelDungeonEditor(Owner, MapManager, ListActionMenuChoice);
        }
    }
}
