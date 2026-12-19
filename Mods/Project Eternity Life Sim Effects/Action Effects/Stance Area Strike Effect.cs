using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StanceAreaStrikeEffect : ActionEffect
    {
        private string _StancePath = "";
        private int _ConeFeet = 30;
        private int _LineFeet = 60;
        private int _LineWidthFeet = 5;

        public StanceAreaStrikeEffect()
            : base("Stance Area Strike")
        {
        }

        private StanceAreaStrike CreateAreaStrike()
        {
            return new StanceAreaStrike(_StancePath, _ConeFeet, _LineFeet, _LineWidthFeet);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Striker = Params.Owner;

            return Striker.Combat.CombatEncounter != null && CreateAreaStrike().CanUse(Striker, Capability);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldAreaStrike(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Params.Owner.Combat.CombatEncounter, Params.Owner, Capability, CreateAreaStrike()));
        }

        /// <summary>
        /// The AI aims at the target of the activation; the shape is chosen here.
        /// </summary>
        public override void ActivateAutomatedAction()
        {
            PlayerCharacter Striker = Params.Owner;
            StanceAreaStrike AreaStrike = CreateAreaStrike();
            Vector3 AimPosition = CombatFrame.PositionSeenBy(Striker, Params.ActivationContext.Target);
            AreaStrikeShapes AreaShape = ChooseAIAreaShape(AreaStrike, AimPosition, out _);

            Striker.Orders.ListCurrentAIObjectiveStep.Add(new CombatAreaStrikeStep(Striker, Striker.Combat.CombatEncounter, Params.ActivationContext.ActivatedAction, AreaStrike, AreaShape, AimPosition));
        }

        /// <summary>
        /// Tells the AI how many hostile characters the area hits when aimed at the target of the activation. An area that also hits another character counts as none.
        /// </summary>
        public override bool PreviewForAI()
        {
            PlayerCharacter Striker = Params.Owner;
            StanceAreaStrike AreaStrike = CreateAreaStrike();
            if (!AreaStrike.CanUse(Striker, Params.ActivationContext.ActivatedAction))
            {
                return true;
            }

            ChooseAIAreaShape(AreaStrike, CombatFrame.PositionSeenBy(Striker, Params.ActivationContext.Target), out int HostileTargetCount);
            Params.AIActionPreview.ExpectedHostileTargetCount = HostileTargetCount;

            return true;
        }

        /// <summary>
        /// The shape that hits the most characters when aimed at the position, among the shapes that hit only hostile characters.
        /// </summary>
        private AreaStrikeShapes ChooseAIAreaShape(StanceAreaStrike AreaStrike, Vector3 AimPosition, out int HostileTargetCount)
        {
            PlayerCharacter Striker = Params.Owner;
            AreaStrikeShapes[] ArrayShape = new AreaStrikeShapes[] { AreaStrikeShapes.Cone, AreaStrikeShapes.Line };
            AreaStrikeShapes BestShape = AreaStrikeShapes.Cone;
            HostileTargetCount = 0;
            foreach (AreaStrikeShapes AreaShape in ArrayShape)
            {
                List<PlayerCharacter> ListTarget = AreaStrike.GetTargets(Striker, AreaShape, AimPosition);
                if (ListTarget.Count > HostileTargetCount && AreAllHostile(ListTarget))
                {
                    HostileTargetCount = ListTarget.Count;
                    BestShape = AreaShape;
                }
            }

            return BestShape;
        }

        private bool AreAllHostile(List<PlayerCharacter> ListTarget)
        {
            PlayerCharacter Striker = Params.Owner;
            foreach (PlayerCharacter AreaTarget in ListTarget)
            {
                if (!Striker.Combat.CombatEncounter.Fight.Relations.IsHostile(Striker, AreaTarget))
                {
                    return false;
                }
            }

            return true;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_StancePath);
            BW.Write(_ConeFeet);
            BW.Write(_LineFeet);
            BW.Write(_LineWidthFeet);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new StanceAreaStrikeEffect
            {
                _StancePath = BR.ReadString(),
                _ConeFeet = BR.ReadInt32(),
                _LineFeet = BR.ReadInt32(),
                _LineWidthFeet = BR.ReadInt32()
            };
        }

        #region Properties

        [Category("Settings")]
        [Description("Capability path for the stance whose Strike this action uses.")]
        [DefaultValue("")]
        public string StancePath
        {
            get
            {
                return _StancePath;
            }
            set
            {
                _StancePath = value;
            }
        }

        [Category("Settings")]
        [Description("Maximum reach of the cone in feet.")]
        [DefaultValue(30)]
        public int ConeFeet
        {
            get
            {
                return _ConeFeet;
            }
            set
            {
                _ConeFeet = value;
            }
        }

        [Category("Settings")]
        [Description("Maximum length of the line in feet.")]
        [DefaultValue(60)]
        public int LineFeet
        {
            get
            {
                return _LineFeet;
            }
            set
            {
                _LineFeet = value;
            }
        }

        [Category("Settings")]
        [Description("Width of the line in feet.")]
        [DefaultValue(5)]
        public int LineWidthFeet
        {
            get
            {
                return _LineWidthFeet;
            }
            set
            {
                _LineWidthFeet = value;
            }
        }

        #endregion
    }
}
