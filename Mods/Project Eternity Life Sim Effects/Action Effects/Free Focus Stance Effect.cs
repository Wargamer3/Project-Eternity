using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Now and then, the character enters a one-action stance cast as a focus spell of the casting source without spending a Focus Point.
    /// This capability pays its own cost in place of the cost of the stance.
    /// </summary>
    public sealed class FreeFocusStanceEffect : ActionEffect
    {
        private string _CastingSource = "";
        private string _CooldownKey = "";
        private int _CooldownMinutes = 1;

        public FreeFocusStanceEffect()
            : base("Free Focus Stance")
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter SpellUser = Params.Owner;

            return SpellUser.Combat.CombatEncounter != null && GetStanceChoices(SpellUser, Capability).Count > 0;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter SpellUser = Params.Owner;
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            List<ActionPanel> ListStanceChoice = new List<ActionPanel>();
            foreach (CharacterCapability StanceCapability in GetStanceChoices(SpellUser, Capability))
            {
                ListStanceChoice.Add(new ActionPanelOverworldEncounterFreeStance(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, SpellUser,
                    Capability, StanceCapability, _CooldownKey, _CooldownMinutes));
            }

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, SpellUser, Capability.Name + "    Choose a stance", ListStanceChoice));
        }

        /// <summary>
        /// The one-action stances of the casting source the spell user can enter now, or none while the capability is on cooldown.
        /// </summary>
        private List<CharacterCapability> GetStanceChoices(PlayerCharacter SpellUser, CharacterCapability Capability)
        {
            List<CharacterCapability> ListStanceChoice = new List<CharacterCapability>();
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            if (string.IsNullOrEmpty(_CastingSource) || SpellUser.Combat.HasAbilityCooldown(_CooldownKey) || !Encounter.CanPayForStance(SpellUser, Capability))
            {
                return ListStanceChoice;
            }

            foreach (CharacterCapability StanceCapability in Encounter.GetEnterableStances(SpellUser, false))
            {
                CastableSpell StanceSpell = SpellUser.Combat.GetKnownStance(StanceCapability).StanceSpell;
                if (StanceCapability.ActionCost == 1 && StanceSpell != null && StanceSpell.GetSourceName() == _CastingSource)
                {
                    ListStanceChoice.Add(StanceCapability);
                }
            }

            return ListStanceChoice;
        }

        /// <summary>
        /// Enters the stance without a Focus Point and starts the time before the capability can be used again.
        /// </summary>
        public static bool EnterFreeStance(OverworldEncounter Encounter, PlayerCharacter SpellUser, CharacterCapability PayingCapability, CharacterCapability StanceCapability,
            string CooldownKey, int CooldownMinutes)
        {
            if (!Encounter.UseStanceWithoutFocusPoint(SpellUser, PayingCapability, StanceCapability))
            {
                return false;
            }

            SpellUser.Combat.StartAbilityCooldown(CooldownKey, CooldownMinutes * 10, CooldownMinutes / 60d);
            return true;
        }

        /// <summary>
        /// Enters the stance the encounter would choose for a free stance: one whose attack reaches the nearest hostile, or else the first.
        /// </summary>
        public override void ActivateAutomatedAction()
        {
            PlayerCharacter SpellUser = Params.Owner;
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            List<CharacterCapability> ListStanceChoice = GetStanceChoices(SpellUser, Params.ActivationContext.ActivatedAction);
            if (ListStanceChoice.Count == 0)
            {
                return;
            }

            CharacterCapability StanceCapability = Encounter.ChooseStanceAI(SpellUser, ListStanceChoice);
            SpellUser.Orders.ListCurrentAIObjectiveStep.Add(new CombatFreeStanceStep(SpellUser, Encounter, Params.ActivationContext.ActivatedAction, StanceCapability, _CooldownKey,
                _CooldownMinutes));
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_CastingSource);
            BW.Write(_CooldownKey);
            BW.Write(_CooldownMinutes);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new FreeFocusStanceEffect { _CastingSource = BR.ReadString(), _CooldownKey = BR.ReadString(), _CooldownMinutes = BR.ReadInt32() };
        }

        #region Properties

        [Category("Stance")]
        [Description("Focus spellcasting source whose one-action stances this action can cast.")]
        [DefaultValue("")]
        public string CastingSource
        {
            get
            {
                return _CastingSource;
            }

            set
            {
                _CastingSource = value;
            }
        }

        [Category("Frequency")]
        [Description("Cooldown key shared by the menu choices that use the same ability.")]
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

        [Category("Frequency")]
        [Description("The minutes before the capability can be used again.")]
        [DefaultValue(1)]
        public int CooldownMinutes
        {
            get
            {
                return _CooldownMinutes;
            }

            set
            {
                _CooldownMinutes = value;
            }
        }

        #endregion
    }
}
