using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// An activity such as Flurry of Maneuvers: two unarmed Strikes of the character, where one or both are replaced by a maneuver among the listed basic actions.
    /// </summary>
    public sealed class EncounterStrikeReplacementEffect : ActionEffect
    {
        private string _ManeuverPaths = "";
        private bool _DefersAttackPenalty;
        private string _StrikeActivity = "";
        private bool _Flourish;
        private bool _AllowsEquippedWeapon;

        public EncounterStrikeReplacementEffect()
            : base("Encounter Strike Replacement")
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;
            if (Encounter == null || !Encounter.CanStartActivity(ManeuverUser, Capability))
            {
                return false;
            }

            return OverworldEncounter.CanUseStrikePair(ManeuverUser, Capability.ActionCost, OverworldEncounter.GetStrikePair(ManeuverUser, GetBasePair(ManeuverUser), false));
        }

        /// <summary>
        /// With a melee weapon that can replace the unarmed Strikes of the pair, the player chooses between the weapon and the unarmed Strikes.
        /// </summary>
        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;
            UnarmedStrikePair BasePair = GetBasePair(ManeuverUser);
            List<CharacterCapability> ListManeuverCapability = GetManeuverCapabilities(Encounter);
            ActionPanel SequencePanel = new ActionPanelOverworldEncounterStrikeReplacement(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, ManeuverUser, Capability, ListManeuverCapability, _DefersAttackPenalty, _StrikeActivity, BasePair, false);

            if (OverworldEncounter.GetEquippedMeleeStrikePairWeapon(ManeuverUser, BasePair) == null
                || !OverworldEncounter.CanUseStrikePair(ManeuverUser, Capability.ActionCost, OverworldEncounter.GetStrikePair(ManeuverUser, BasePair, true)))
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(SequencePanel);
                return;
            }

            List<ActionPanel> ListSequenceChoice = new List<ActionPanel>();
            ListSequenceChoice.Add(SequencePanel);
            ListSequenceChoice.Add(new ActionPanelOverworldEncounterStrikeReplacement(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, ManeuverUser, Capability, ListManeuverCapability, _DefersAttackPenalty, _StrikeActivity, BasePair, true));

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, ManeuverUser, Capability.Name + "    Choose the Strikes", ListSequenceChoice));
        }

        /// <summary>
        /// The pair with the unarmed attack of the maneuver user, before the stance and the weapon in hand replace its attack.
        /// </summary>
        private UnarmedStrikePair GetBasePair(PlayerCharacter ManeuverUser)
        {
            return new UnarmedStrikePair(ManeuverUser.Combat.UnarmedAttack, _Flourish, _AllowsEquippedWeapon, string.Empty, string.Empty);
        }

        /// <summary>
        /// The basic actions every combatant has at the listed paths, in the order they are listed.
        /// </summary>
        private List<CharacterCapability> GetManeuverCapabilities(OverworldEncounter Encounter)
        {
            List<CharacterCapability> ListManeuverCapability = new List<CharacterCapability>();
            foreach (string ManeuverPath in _ManeuverPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                ListManeuverCapability.Add(Encounter.GetSharedCapability(ManeuverPath));
            }

            return ListManeuverCapability;
        }

        public override void ActivateAutomatedAction()
        {
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ManeuverPaths);
            BW.Write(_DefersAttackPenalty);
            BW.Write(_StrikeActivity);
            BW.Write(_Flourish);
            BW.Write(_AllowsEquippedWeapon);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterStrikeReplacementEffect
            {
                _ManeuverPaths = BR.ReadString(),
                _DefersAttackPenalty = BR.ReadBoolean(),
                _StrikeActivity = BR.ReadString(),
                _Flourish = BR.ReadBoolean(),
                _AllowsEquippedWeapon = BR.ReadBoolean(),
            };
        }

        #region Properties

        [Category("Maneuver Sequence")]
        [Description("Shared encounter capability paths separated by |. These are the maneuvers that can replace a Strike.")]
        [DefaultValue("")]
        public string ManeuverPaths
        {
            get
            {
                return _ManeuverPaths;
            }
            set
            {
                _ManeuverPaths = value;
            }
        }

        [Category("Maneuver Sequence")]
        [Description("Use the attack count from before the sequence for both rolls. Both attacks still count for subsequent actions.")]
        [DefaultValue(false)]
        public bool DefersAttackPenalty
        {
            get
            {
                return _DefersAttackPenalty;
            }
            set
            {
                _DefersAttackPenalty = value;
            }
        }

        [Category("Strikes")]
        [Description("Name of the activity a Strike that is not replaced counts as, such as Flurry of Blows. Traits that name that activity apply to the Strike.")]
        [DefaultValue("")]
        public string StrikeActivity
        {
            get
            {
                return _StrikeActivity;
            }
            set
            {
                _StrikeActivity = value;
            }
        }

        [Category("Strikes")]
        [Description("Uses the turn's flourish and shares its limit with other flourish actions.")]
        [DefaultValue(false)]
        public bool Flourish
        {
            get
            {
                return _Flourish;
            }
            set
            {
                _Flourish = value;
            }
        }

        [Category("Strikes")]
        [Description("Lets a weapon replace the unarmed attack of the Strikes: a melee weapon in hand that a feat of the character allows, or the ranged weapon of the active stance.")]
        [DefaultValue(false)]
        public bool AllowsEquippedWeapon
        {
            get
            {
                return _AllowsEquippedWeapon;
            }
            set
            {
                _AllowsEquippedWeapon = value;
            }
        }

        #endregion
    }
}
