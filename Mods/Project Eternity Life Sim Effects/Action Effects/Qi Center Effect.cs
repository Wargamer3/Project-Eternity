using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Qi Center: once per minute, the character enters a one-action stance cast as a focus spell of the casting source without spending a Focus Point.
    /// This capability pays its own cost in place of the cost of the stance.
    /// </summary>
    public sealed class QiCenterEffect : ActionEffect
    {
        private const int CooldownRounds = 10;
        private const double CooldownHours = 1d / 60d;
        private string _CastingSource = "";
        private string _CooldownKey = "";

        public QiCenterEffect()
            : base("Qi Center")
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
                ListStanceChoice.Add(new ActionPanelOverworldEncounterQiCenterStance(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, SpellUser,
                    Capability, StanceCapability, _CooldownKey));
            }

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, SpellUser, Capability.Name + "    Choose a stance", ListStanceChoice));
        }

        /// <summary>
        /// The one-action stances of the casting source the spell user can enter now, or none while Qi Center is on cooldown.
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
        /// Enters the stance without a Focus Point and starts the minute before Qi Center can be used again.
        /// </summary>
        public static bool EnterQiCenterStance(OverworldEncounter Encounter, PlayerCharacter SpellUser, CharacterCapability QiCenterCapability, CharacterCapability StanceCapability,
            string CooldownKey)
        {
            if (!Encounter.UseStanceWithoutFocusPoint(SpellUser, QiCenterCapability, StanceCapability))
            {
                return false;
            }

            SpellUser.Combat.StartAbilityCooldown(CooldownKey, CooldownRounds, CooldownHours);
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
            SpellUser.Orders.ListCurrentAIObjectiveStep.Add(new CombatQiCenterStep(SpellUser, Encounter, Params.ActivationContext.ActivatedAction, StanceCapability, _CooldownKey));
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_CastingSource);
            BW.Write(_CooldownKey);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new QiCenterEffect { _CastingSource = BR.ReadString(), _CooldownKey = BR.ReadString() };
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
        [Description("Cooldown key shared by menu choices using the same once-per-minute ability.")]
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
