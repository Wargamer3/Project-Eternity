using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelInteract : ActionPanelScrollingMenu
    {
        readonly List<InteractTarget> ListInteractionTarget;
        readonly InteractTarget Single;

        public ActionPanelInteract(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, List<InteractTarget> ListInteractionTarget)
            : base("Interact", Owner, MapManager, ListActionMenuChoice)
        {
            if (ListInteractionTarget != null)
            {
                this.ListInteractionTarget = ListInteractionTarget;
            }
            else
            {
                this.ListInteractionTarget = new List<InteractTarget>();
            }
            Place();
        }

        public ActionPanelInteract(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, InteractTarget Single)
            : base(GetMenuTitle(Single, "Interact"), Owner, MapManager, ListActionMenuChoice)
        {
            this.Single = Single;
            Place();
        }

        // Right of the orders of the character, which the cursor of the world writes under its hints.
        void Place()
        {
            BaseMenuX = 360;
            BaseMenuY = 140;
        }

        internal static string GetMenuTitle(InteractTarget Target, string DefaultTitle)
        {
            if (Target == null || string.IsNullOrEmpty(Target.Label))
            {
                return DefaultTitle;
            }
            return Target.Label;
        }

        public override void OnSelect()
        {
            ClearChoices();
            if (Single != null)
            {
                FillActions(Single);
            }
            else if (ListInteractionTarget != null)
            {
                for (int T = 0; T < ListInteractionTarget.Count; T++)
                {
                    AddChoiceToCurrentPanel(new ActionPanelInteractTarget(Owner, MapManager, ListActionMenuChoice, ListInteractionTarget[T]));
                }
            }
        }

        void FillActions(InteractTarget Target)
        {
            if (Target == null)
            {
                return;
            }

            if (Target.GroundWeapon != null)
            {
                AddChoiceToCurrentPanel(new ActionPanelPickUpGroundWeapon(Owner, MapManager, ListActionMenuChoice, Target.PickingCharacter, Target.GroundWeapon));
            }
            foreach (CharacterCapability OfferedCapability in Target.ListCapability)
            {
                AddChoiceToCurrentPanel(new ActionPanelInteractCapability(Owner, MapManager, ListActionMenuChoice, Target, OfferedCapability));
            }

            // The body of another player is not offered.
            if (Target.Person != null && Target.Person.AI.AIControlled && Target.Person != Owner.Session.InformationCharacter)
            {
                AddChoiceToCurrentPanel(new ActionPanelInteractControl(Owner, MapManager, ListActionMenuChoice, Target.Person));
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            if (Single != null)
            {
                return new ActionPanelInteract(Owner, MapManager, ListActionMenuChoice, Single);
            }

            return new ActionPanelInteract(Owner, MapManager, ListActionMenuChoice, ListInteractionTarget);
        }
    }

    public class ActionPanelInteractTarget : ActionPanelLifeSimPlayer
    {
        readonly InteractTarget Target;

        public ActionPanelInteractTarget(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, InteractTarget Target)
            : base(ActionPanelInteract.GetMenuTitle(Target, "Something"), Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Target = Target;
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelInteract(Owner, MapManager, ListActionMenuChoice, Target));
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelInteractTarget(Owner, MapManager, ListActionMenuChoice, Target);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public sealed class ActionPanelPickUpGroundWeapon : ActionPanelLifeSimPlayer
    {
        private readonly PlayerCharacter Character;
        private readonly DroppedWeapon Drop;

        public ActionPanelPickUpGroundWeapon(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, PlayerCharacter Character, DroppedWeapon Drop)
            : base("Pick Up Weapon", Owner, MapManager, Panels, true)
        {
            this.Character = Character;
            this.Drop = Drop;
        }

        public override void OnSelect()
        {
            if (LifeOrder.PickUpGroundWeapon(Character, Drop))
            {
                Owner.Session.PracticeNote = Character.Name + " picks up " + Drop.Weapon.Name + ".";
            }
            else
            {
                Owner.Session.PracticeNote = "That weapon is no longer within reach or cannot be carried.";
            }
            CloseMenus();
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelPickUpGroundWeapon(Owner, MapManager, ListActionMenuChoice, Character, Drop);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    /// <summary>
    /// Selects a person for the cursor of the world. A player who controls a character takes the person instead.
    /// </summary>
    public class ActionPanelInteractControl : ActionPanelLifeSimPlayer
    {
        private readonly PlayerCharacter Person;

        public ActionPanelInteractControl(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, PlayerCharacter Person)
            : base("Control", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Person = Person;
        }

        public override void OnSelect()
        {
            if (Owner.Session.Controlled == null)
            {
                Owner.Session.LifeSelection = Person;
                CloseMenus();
                return;
            }

            AddToPanelListAndSelect(new ActionPanelTakeCharacter(Owner, MapManager, ListActionMenuChoice, Person));
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelInteractControl(Owner, MapManager, ListActionMenuChoice, Person);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
