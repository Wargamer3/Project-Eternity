using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Only used by the player, will never update the input manager once it's set
    /// </summary>
    public abstract class ActionPanelLifeSimPlayer : BattleMapActionPanel
    {

        protected readonly NavMapGameManager MapManager;

        protected readonly PlayerOverseer Owner;
        protected override PlayerInput ActiveInputManager => Owner.ActiveInputManager;

        protected bool PointerMiss { get; private set; }
        public bool HasTarget => !PointerMiss;
        protected bool PointerAiming { get; private set; }

        public ActionPanelLifeSimPlayer(string Name, PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, bool CanCancel = true)
            : base(Name, ListActionMenuChoice, CanCancel)
        {
            this.MapManager = MapManager;
            this.Owner = Owner;

            BaseMenuX = 40;
            BaseMenuY = 120;
            UpdateFinalMenuPosition();
        }

        protected bool OpenDungeonSpells()
        {
            if ((Owner.Session == null || Owner.Session.InDungeon != true) || !Owner.SpellPressed())
            {
                return false;
            }

            PlayerCharacter Character;

            PartyMember SelectedPartyMember = MapManager.Home.Run().Party.Find(Owner.Session.PartyId);

            if (SelectedPartyMember != null)
            {
                Character = SelectedPartyMember.Body;
            }
            else
            {
                Character = null;
            }
            if ((Character != null && Character.DungeonMind != null))
            {
                AddToPanelListAndSelect(new ActionPanelDungeonSpells(Owner, MapManager, ListActionMenuChoice, Character.DungeonMind));
            }

            Owner.EndKeys();
            return true;
        }

        protected void ClearPointerAim()
        {
            PointerMiss = false;
            PointerAiming = false;
        }

        protected bool ReadPointerTarget(int? ConstructionFloor, bool Solids, out ChunkSurfaceHit Hit)
        {
            Hit = new ChunkSurfaceHit();
            MouseState Now = Mouse.GetState();
            bool DirectionalInput = ActiveInputManager.InputUpHold() || ActiveInputManager.InputDownHold() || ActiveInputManager.InputLeftHold() || ActiveInputManager.InputRightHold();
            bool Requested = Owner.CursorInput.Update(Now, DirectionalInput);
            if (DirectionalInput)
            {
                ClearPointerAim();
                return false;
            }

            if (!Requested || Now.RightButton == ButtonState.Pressed || Owner.Camera == null || GameScreen.GraphicsDevice == null)
            {
                return false;
            }

            PointerMiss = !MapCursor.TryScreenRay(GameScreen.GraphicsDevice.Viewport, Owner.Camera.View, Owner.Camera.Projection, new Vector2(Now.X, Now.Y), out Ray Ray, out float Distance)
                || !PickPointerTarget(Ray, Distance, ConstructionFloor, Solids, out Hit);
            PointerAiming = true;
            return !PointerMiss;
        }

        protected virtual bool PickPointerTarget(Ray Ray, float Distance, int? ConstructionFloor, bool Solids, out ChunkSurfaceHit Hit)
        {
            return MapCursor.TryPick(MapManager.UpdatedMaps, Ray, Distance, ConstructionFloor, Solids, out Hit);
        }

        // Terrain-style tools leave Solids off so props and trees never stop them from reaching the ground.
        protected bool PointCursor(int? ConstructionFloor = null, bool Solids = false)
        {
            if (!ReadPointerTarget(ConstructionFloor, Solids, out ChunkSurfaceHit Hit))
            {
                return false;
            }

            Owner.Cursor.Place(Hit.Chunk, Hit.LocalPosition);
            return true;
        }

        protected override void OnCancelPanel()
        {
            MapManager.sndCancel.Play();
        }
    }
    public abstract class ActionPanelLifeSimCharacter : BattleMapActionPanel
    {
        protected override PlayerInput ActiveInputManager => Owner.SharedMapContex.User.ActiveInputManager;

        protected readonly NavMapGameManager MapManager;

        protected readonly PlayerCharacter Owner;

        public ActionPanelLifeSimCharacter(string Name, PlayerCharacter Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, bool CanCancel = true)
            : base(Name, ListActionMenuChoice, CanCancel)
        {
            this.Owner = Owner;
            this.MapManager = MapManager;
        }

        protected override void OnCancelPanel()
        {
            MapManager.sndCancel.Play();
        }
    }
}
