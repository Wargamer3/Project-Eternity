using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class AttackActionEffect : ActionEffect
    {
        public LifeSimManualSkillTargetType TargetType;
        public List<BaseEffect> ListEffect;

        public AttackActionEffect()
            : base("Attack")
        {
        }

        public AttackActionEffect(BinaryReader BR)
            : this()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override void OnEquip()
        {
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            //Pretend TargetType would launch this menu
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelAttackFreeCam(Params, ActionToExecute));
            //TargetType.AddAndExecuteEffect(null, null, null);
        }

        public override void ActivateAutomatedAction()
        {
            Params.Owner.Orders.ListCurrentAIObjectiveStep.Add(new AutomatedActionAttack(Params));
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new AttackActionEffect(BR);
        }
    }

    public class ActionPanelAttackFreeCam : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "AttackFreeCam";

        protected readonly LifeSimCharacterParams Params;
        private readonly CharacterCapability ActionToExecute;

        private Camera3D Camera;
        private PlayerCharacter HoverCharacter;

        public ActionPanelAttackFreeCam(LifeSimCharacterParams Params, CharacterCapability ActionToExecute)
            : base(PanelName, Params.User, Params.RootMapContainer, Params.User.ActionHolder, true)
        {
            this.Params = Params;
            this.ActionToExecute = ActionToExecute;

            Camera = new LifeSimFreeCamera(GameScreen.GraphicsDevice, Owner);
        }

        public override void OnSelect()
        {
            Owner.Camera = Camera;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            LifeSimMap Grid = Owner.Cursor.ActiveMap;
            PlayerCharacter FoundCharacter;
            if (Grid == null)
            {
                FoundCharacter = null;
            }
            else
            {
                FoundCharacter = Grid.MoveCursorAndGetCharacterUnderMouse();
            }

            if (FoundCharacter != null)
            {
                HoverCharacter = FoundCharacter;
            }

            if (HoverCharacter != null && HoverCharacter != Params.Owner && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                Params.ActivationContext.ActivatedAction = ActionToExecute;
                Params.ActivationContext.User = Params.Owner;
                Params.ActivationContext.Target = HoverCharacter;

                if (Params.Owner.AI.TurnBased)
                {
                    OverworldEncounter Encounter;
                    if (Params.RootMapContainer == null)
                    {
                        Encounter = null;
                    }
                    else
                    {
                        Encounter = Params.RootMapContainer.Encounters.Current;
                    }
                    if (Encounter == null)
                    {
                        Params.Owner.Logs.AddLog("Cannot Strike outside the active encounter.");
                    }
                    else
                    {
                        // A refused Strike writes why in the fight's logs, the owner's among them.
                        Encounter.TryStrike(Params.Owner, HoverCharacter);
                    }

                    CloseTargeting();
                    Camera.Update(gameTime);
                    return;
                }

                Params.Owner.Orders.ListCurrentAIObjectiveStep.Add(Params.Owner.Navigation.PlanPath(Params.CurrentMapInfo, HoverCharacter.Position, true));

                foreach (ActionEffect ActionEffectToActivate in ActionToExecute.ListActionEffect)
                {
                    ActionEffectToActivate.ActivateAutomatedAction();
                }

                CloseTargeting();
            }

            Camera.Update(gameTime);
        }

        // The panel under the menus takes the view back from this one's camera.
        private void CloseTargeting()
        {
            CloseMenus();
            ListActionMenuChoice.Last().OnSelect();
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
            return new ActionPanelAttackFreeCam(Params, ActionToExecute);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (HoverCharacter != null)
            {
                ActionPanelViewCharacter.DrawPreview(g, HoverCharacter);
            }
        }
    }

    public class AutomatedActionAttack : LifeSimStep
    {
        private readonly LifeSimCharacterParams Params;

        public AutomatedActionAttack(LifeSimCharacterParams Params)
            : base("Attack", Params.Owner, 0.3)
        {
            this.Params = Params;
        }

        protected override void OnFinished()
        {
            string Result;
            LifeSimCombatOperations.TryBeginRealTimeStrike(Params.Owner, Params.ActivationContext.Target, 0.3, out Result);
        }

        protected override AutomatedAction Copy()
        {
            return new AutomatedActionAttack(Params);
        }
    }
}
