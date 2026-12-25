using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Casts one of the spells of the character through an action that shapes it, as a blow that delivers it: the player chooses the spell, then its target. The skills of the action
    /// for the Shapes Spell moment say which spells it can cast and what it does with them, and those for the Spell Cast Check moment when it can be used.
    /// The capability's action cost pays for the whole action, whatever the spell takes.
    /// </summary>
    public sealed class CastShapedSpellEffect : ActionEffect
    {
        private string _ShapingPath = "";
        private ShapedSpellChoices.Sources _Source = ShapedSpellChoices.Sources.OwnCasts;
        private string _SpellKinds = "Cantrip|Slot|Focus|Innate";
        private int _MaximumActions = 2;
        private int _SlotRankLoss = 0;
        private int _JoinedRankLimit = 0;
        // The action at ShapingPath, loaded with the capability.
        private Spell LoadedAction;

        public CastShapedSpellEffect()
            : base("Cast Shaped Spell")
        {
        }

        private CastableSpell CreateShapingAction()
        {
            return new CastableSpell(Params.Owner, LoadedAction);
        }

        private ShapedSpellChoices CreateChoices()
        {
            return new ShapedSpellChoices(Params.Owner, CreateShapingAction(), _Source, _SpellKinds, _MaximumActions, _SlotRankLoss, _JoinedRankLimit);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter SpellUser = Params.Owner;
            return SpellUser.Combat.CombatEncounter != null && SpellUser.Combat.ActionsLeft >= SpellUser.Combat.GetDiscountedActionCost(Capability) && CreateShapingAction().CanCast()
                && CreateChoices().HasChoice();
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter SpellUser = Params.Owner;
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            int ActionCost = SpellUser.Combat.GetDiscountedActionCost(Capability);
            ShapedSpellChoices Choices = CreateChoices();
            ShapedSpellChoices SecondSpells = null;
            if (_JoinedRankLimit > 0)
            {
                SecondSpells = Choices;
            }

            List<ActionPanel> ListSpellPanel = new List<ActionPanel>();
            foreach (ShapedSpellChoice SpellChoice in Choices.GetChoices())
            {
                ListSpellPanel.Add(new ActionPanelOverworldEncounterShapedSpell(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, SpellUser, Capability, SpellChoice,
                    SecondSpells, ActionCost));
            }

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, SpellUser,
                Capability.Name + " (" + ActionCost + ")    Choose the spell", ListSpellPanel));
        }

        /// <summary>
        /// The AI casts the spell it expects the most from on the target, a cantrip or its strongest slot alike.
        /// </summary>
        public override bool PreviewForAI()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            if (!CanActivate(Capability))
            {
                return true;
            }

            ShapedSpellChoice BestChoice = ChooseSpellAI();
            if (BestChoice != null)
            {
                PreviewChoiceAI(BestChoice);
            }

            return true;
        }

        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            ShapedSpellChoice BestChoice = ChooseSpellAI();
            if (BestChoice == null)
            {
                return;
            }

            if (_JoinedRankLimit > 0)
            {
                List<ShapedSpellChoice> ListJoinedChoice = CreateChoices().GetJoinedChoices(BestChoice);
                if (ListJoinedChoice.Count > 0)
                {
                    BestChoice = ListJoinedChoice[0];
                }
            }

            EncounterManeuverAI.QueueAIManeuverAt(Params, new CastSpellManeuver(BestChoice.ShapedSpell, BestChoice.ActionsSpent), Params.ActivationContext.Target,
                Params.Owner.Combat.GetDiscountedActionCost(Capability));
        }

        // The spell worth the most against the target. Null when none reaches it.
        private ShapedSpellChoice ChooseSpellAI()
        {
            AIActionPreview CapabilityPreview = Params.AIActionPreview;
            ShapedSpellChoice BestChoice = null;
            int BestWorth = 0;
            foreach (ShapedSpellChoice SpellChoice in CreateChoices().GetChoices())
            {
                AIActionPreview ChoicePreview = new AIActionPreview();
                Params.AIActionPreview = ChoicePreview;
                PreviewChoiceAI(SpellChoice);
                int Worth = ChoicePreview.ExpectedDamage + ChoicePreview.ExpectedWeakening;
                if (Worth > BestWorth)
                {
                    BestWorth = Worth;
                    BestChoice = SpellChoice;
                }
            }

            Params.AIActionPreview = CapabilityPreview;
            return BestChoice;
        }

        private void PreviewChoiceAI(ShapedSpellChoice SpellChoice)
        {
            SpellCastAIPreview.PreviewSpellCastAI(Params, SpellChoice.ShapedSpell, new CastSpellManeuver(SpellChoice.ShapedSpell, SpellChoice.ActionsSpent), SpellChoice.ActionsSpent);
        }

        public override void OnEquip()
        {
            Params.Owner.Combat.HasClassActions = true;
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ShapingPath);
            BW.Write((byte)_Source);
            BW.Write(_SpellKinds);
            BW.Write(_MaximumActions);
            BW.Write(_SlotRankLoss);
            BW.Write(_JoinedRankLimit);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            CastShapedSpellEffect LoadedEffect = new CastShapedSpellEffect();
            LoadedEffect._ShapingPath = BR.ReadString();
            LoadedEffect._Source = (ShapedSpellChoices.Sources)BR.ReadByte();
            LoadedEffect._SpellKinds = BR.ReadString();
            LoadedEffect._MaximumActions = BR.ReadInt32();
            LoadedEffect._SlotRankLoss = BR.ReadInt32();
            LoadedEffect._JoinedRankLimit = BR.ReadInt32();
            LoadedEffect.LoadedAction = new Spell(LoadedEffect._ShapingPath);

            return LoadedEffect;
        }

        #region Properties

        [Category("Spell")]
        [Description("Path of the action under Life Sim/Spells, without the extension, whose skills for the Shapes Spell moment act on the spell.")]
        [DefaultValue("")]
        public string ShapingPath
        {
            get
            {
                return _ShapingPath;
            }

            set
            {
                _ShapingPath = value;
            }
        }

        [Category("Spell")]
        [Description("Where the spells come from: those the character can cast now, any spell it knows cast from its highest slot, or the scrolls it carries.")]
        [DefaultValue(ShapedSpellChoices.Sources.OwnCasts)]
        public ShapedSpellChoices.Sources Source
        {
            get
            {
                return _Source;
            }

            set
            {
                _Source = value;
            }
        }

        [Category("Spell")]
        [Description("The kinds of its own casts it can choose, separated by |: Cantrip, Slot, Focus, Innate or Granted.")]
        [DefaultValue("Cantrip|Slot|Focus|Innate")]
        public string SpellKinds
        {
            get
            {
                return _SpellKinds;
            }

            set
            {
                _SpellKinds = value;
            }
        }

        [Category("Spell")]
        [Description("The most actions the spell can take when it is cast as usual.")]
        [DefaultValue(2)]
        public int MaximumActions
        {
            get
            {
                return _MaximumActions;
            }

            set
            {
                _MaximumActions = value;
            }
        }

        [Category("Spell")]
        [Description("How many ranks lower than its highest slot the spell is cast, when it comes from there.")]
        [DefaultValue(0)]
        public int SlotRankLoss
        {
            get
            {
                return _SlotRankLoss;
            }

            set
            {
                _SlotRankLoss = value;
            }
        }

        [Category("Spell")]
        [Description("How high the ranks of two spells delivered together can add up to. 0 for an action that delivers one spell.")]
        [DefaultValue(0)]
        public int JoinedRankLimit
        {
            get
            {
                return _JoinedRankLimit;
            }

            set
            {
                _JoinedRankLimit = value;
            }
        }

        #endregion
    }
}
