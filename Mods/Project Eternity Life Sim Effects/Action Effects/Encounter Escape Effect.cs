using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterEscapeEffect : ActionEffect
    {
        public enum CheckTypes { Unarmed, Acrobatics, Athletics }

        private CheckTypes _Check;
        private string _UnarmedAttackPath = "";
        private string _CooldownKey = "";
        private Weapon UnarmedAttack;
        private string LoadedAttackPath;

        public EncounterEscapeEffect()
            : base("Encounter Escape")
        {
        }

        private EscapeManeuver CreateManeuver()
        {
            if (!string.IsNullOrWhiteSpace(_UnarmedAttackPath) && _UnarmedAttackPath != LoadedAttackPath)
            {
                UnarmedAttack = new Weapon(_UnarmedAttackPath, null);
                UnarmedAttack.EnsureTraits();
                LoadedAttackPath = _UnarmedAttackPath;
            }

            return new EscapeManeuver(_Check, _CooldownKey, UnarmedAttack);
        }

        /// <summary>
        /// A basic action can be used as part of an activity, so the encounter says what it costs now.
        /// </summary>
        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;

            return Encounter != null && ManeuverUser.Combat.ActionsLeft >= Encounter.GetActionCost(ManeuverUser, Capability) && CreateManeuver().CanUse(ManeuverUser);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, ManeuverUser, Capability, CreateManeuver(), Encounter.GetActionCost(ManeuverUser, Capability)));
        }

        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;

            EncounterManeuverAI.QueueAIManeuver(Params, CreateManeuver(), Params.Owner.Combat.CombatEncounter.GetActionCost(Params.Owner, Capability));
        }

        public override bool PreviewForAI()
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            EscapeManeuver Escape = CreateManeuver();
            PlayerCharacter Obstacle = Params.ActivationContext.Target;
            if (Escape.CanUse(ManeuverUser) && Obstacle != null && Escape.CanTarget(ManeuverUser.Combat.CombatEncounter.Fight, ManeuverUser, Obstacle))
            {
                Params.AIActionPreview.ExpectedEscapePercent = Escape.GetAIEscapePercent(ManeuverUser, Obstacle);
            }

            return true;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(Convert.ToByte(_Check));
            BW.Write(_UnarmedAttackPath);
            BW.Write(_CooldownKey);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterEscapeEffect { _Check = (CheckTypes)BR.ReadByte(), _UnarmedAttackPath = BR.ReadString(), _CooldownKey = BR.ReadString() };
        }

        #region Properties

        [Category("Escape")]
        [Description("Attack or skill modifier used for this Escape option.")]
        [DefaultValue(CheckTypes.Unarmed)]
        public CheckTypes Check
        {
            get
            {
                return _Check;
            }
            set
            {
                _Check = value;
            }
        }

        [Category("Escape")]
        [Description("Unarmed weapon asset used to calculate the default Escape modifier.")]
        [DefaultValue("")]
        public string UnarmedAttackPath
        {
            get
            {
                return _UnarmedAttackPath;
            }
            set
            {
                _UnarmedAttackPath = value;
            }
        }

        [Category("Escape")]
        [Description("Shared identifier that prevents any Escape option from being repeated on a critical failure.")]
        [DefaultValue("")]
        public string CooldownKey
        {
            get
            {
                return _CooldownKey;
            }
            set
            {
                _CooldownKey = value;
            }
        }

        #endregion
    }
}
