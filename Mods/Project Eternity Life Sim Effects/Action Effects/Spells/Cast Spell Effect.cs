using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Casts a spell the capability names. The spell's own data and skill chain say what it reaches and what it does.
    /// The capability's action cost is the actions spent on the spell; a spell cast with a choice of actions also offers the others its skills do something with.
    /// </summary>
    public sealed class CastSpellEffect : ActionEffect
    {
        private string _SpellPath = "";
        // The spell at SpellPath, loaded with the capability.
        private Spell LoadedSpell;

        public CastSpellEffect()
            : base("Cast Spell")
        {
        }

        // A spell another spell of the owner grants while it lasts, as a breath of smoke after eating fire, is cast through that spell.
        private CastableSpell CreateCastableSpell()
        {
            ActiveSpell GrantingSpell = Params.Owner.ActiveSpells.GetGrantingSpell(LoadedSpell.RelativePath);
            if (GrantingSpell != null)
            {
                return new CastableSpell(Params.Owner, LoadedSpell, GrantingSpell);
            }

            return new CastableSpell(Params.Owner, LoadedSpell);
        }

        private CastSpellManeuver CreateManeuver(CharacterCapability Capability)
        {
            return new CastSpellManeuver(CreateCastableSpell(), Capability.ActionCost);
        }

        // The spell with the option the AI casts it with: the first one the spell offers, or the one that heals most for a treatment. It amps a psi cantrip while it has a
        // Focus Point, as it spends the most actions.
        // Used on a section of a barrier, a spell that can target one is cast at it.
        private CastableSpell CreateAICastableSpell()
        {
            CastableSpell SpellToCast = CreateCastableSpell();
            if (SpellToCast.GetDuplication() != null)
            {
                return DuplicatedSpellAI.GetBestDuplicateAI(Params, SpellToCast);
            }

            if (SpellToCast.CanAmp())
            {
                SpellToCast = SpellToCast.CreateAmped();
            }

            List<string> ListCastChoice = SpellToCast.GetCastChoices();
            if (ListCastChoice.Count > 0)
            {
                SpellToCast = SpellToCast.CreateWithChoice(TreatmentAI.GetBestChoiceAI(SpellToCast, ListCastChoice));
            }

            if (Params.ActivationContext.HasDestination && SpellToCast.NeedsDestination())
            {
                SpellToCast = SpellToCast.CreateWithDestination(Params.ActivationContext.Destination);
            }

            return SpellAimAI.CreateAimedAI(Params, SpellToCast);
        }

        // In an encounter, the spell needs its actions, and a spell cast in minutes cannot be cast, nor a reaction spell with a trigger, cast when that happens
        // (CharacterReaction). One without costs a reaction instead. Outside one, a spell can be cast that does something there (OutsideSpellCast), and one that travels
        // when a town is within its distance.
        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter SpellUser = Params.Owner;
            if (SpellUser.Combat.CombatEncounter == null)
            {
                CastableSpell SpellToCast = CreateCastableSpell();
                return CanTravel(SpellToCast) || OutsideSpellCast.GetCastWays(Params.RootMapContainer, SpellToCast).Count > 0;
            }

            return LoadedSpell.CastingTime != Spell.CastingTimes.Minutes
                && (LoadedSpell.CastingTime != Spell.CastingTimes.Reaction || CharacterReaction.IsWithoutTrigger(LoadedSpell))
                && SpellUser.Combat.ActionsLeft >= SpellUser.Combat.GetDiscountedActionCost(Capability) && CreateManeuver(Capability).CanUse(SpellUser);
        }

        private static bool CanTravel(CastableSpell SpellToCast)
        {
            int DistanceFeet = SpellToCast.GetTravelDistanceFeet();
            return DistanceFeet > 0 && SpellToCast.CanCast() && SpellToCast.CanBeginCasting() && SpellToCast.CanSetOut() && WorldTravel.GetTownsWithin(SpellToCast.SpellUser, DistanceFeet).Count > 0;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter SpellUser = Params.Owner;
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            CastableSpell SpellToCast = CreateCastableSpell();
            if (Encounter == null)
            {
                if (CanTravel(SpellToCast))
                {
                    OpenTravelTowns(Capability, SpellToCast);
                    return;
                }

                ActionPanelSpellCastOutsideEncounter.OpenCastWays(Params.User, Params.RootMapContainer, Capability.Name + "    Choose an option", false,
                    OutsideSpellCast.GetCastWays(Params.RootMapContainer, SpellToCast));
                return;
            }

            new SpellCastMenu(Params.User, Params.RootMapContainer, Encounter, SpellUser, Capability).Open(SpellToCast);
        }

        // The AI casts a spell with a choice of actions with those it expects the most from, the fewest for as much, as a heal that gives one ally more with 2 actions than with 3.
        // It casts one it can't estimate with as many as it can: more actions make the spell stronger.
        private int GetAIActionsSpent(CharacterCapability Capability, CastableSpell SpellToCast)
        {
            List<int> ListActionsSpent = SpellCastMenu.GetActionsSpentChoices(Params.Owner, Capability, SpellToCast);
            int BestActions = ListActionsSpent[ListActionsSpent.Count - 1];
            if (ListActionsSpent.Count == 1)
            {
                return BestActions;
            }

            AIActionPreview CapabilityPreview = Params.AIActionPreview;
            int BestWorth = 0;
            foreach (int ActionsSpent in ListActionsSpent)
            {
                AIActionPreview ActionsPreview = new AIActionPreview();
                Params.AIActionPreview = ActionsPreview;
                SpellCastAIPreview.PreviewSpellCastAI(Params, SpellToCast, new CastSpellManeuver(SpellToCast, ActionsSpent), ActionsSpent);
                int Worth = ActionsPreview.ExpectedHealing + ActionsPreview.ExpectedDamage + ActionsPreview.ExpectedDamageAvoided + ActionsPreview.ExpectedAddedStrikeDamage;
                if (Worth > BestWorth)
                {
                    BestWorth = Worth;
                    BestActions = ActionsSpent;
                }
            }

            Params.AIActionPreview = CapabilityPreview;
            return BestActions;
        }

        // The towns the spell can take its user to, one line each.
        private void OpenTravelTowns(CharacterCapability Capability, CastableSpell SpellToCast)
        {
            List<ActionPanel> ListTownPanel = new List<ActionPanel>();
            foreach (TownRecord DestinationTown in WorldTravel.GetTownsWithin(Params.Owner, SpellToCast.GetTravelDistanceFeet()))
            {
                ListTownPanel.Add(new ActionPanelSpellTravelTown(Params.User, Params.RootMapContainer, Params.User.ActionHolder, SpellToCast, DestinationTown));
            }

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelExplorationChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Capability.Name + "    Choose a town",
                ListTownPanel));
        }

        // The AI does not cast a spell that needs a destination it would choose, unless the activation gives one, nor one whose barrier it found no place for.
        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            CastableSpell SpellToCast = CreateAICastableSpell();
            bool LacksDestination = SpellToCast.NeedsDestination() && !Params.ActivationContext.HasDestination;
            if (LacksDestination || (SpellToCast.Placement == null && SpellToCast.NeedsPlacement()))
            {
                return;
            }

            int ActionsSpent = GetAIActionsSpent(Capability, SpellToCast);
            int ActionCost = Params.Owner.Combat.GetDiscountedActionCost(Capability);
            // A duplicate costs the actions of the spell that duplicates it.
            if (SpellToCast.Part == null)
            {
                ActionCost += ActionsSpent - Capability.ActionCost;
            }

            EncounterManeuverAI.QueueAIManeuverAt(Params, new CastSpellManeuver(SpellToCast, ActionsSpent), SpellAimAI.GetTargetAI(Params, SpellToCast, ActionsSpent), ActionCost);
        }

        /// <summary>
        /// Tells the AI what the spell does, as Spell Cast AI Preview estimates it.
        /// </summary>
        public override bool PreviewForAI()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            CastableSpell SpellToCast = CreateAICastableSpell();
            if (SpellToCast.Placement == null && SpellToCast.NeedsPlacement())
            {
                return true;
            }

            int ActionsSpent = GetAIActionsSpent(Capability, SpellToCast);
            if (Params.ActivationContext.HasDestination && SpellToCast.NeedsDestination())
            {
                if (new CastSpellManeuver(SpellToCast, ActionsSpent).CanUse(Params.Owner))
                {
                    Params.AIActionPreview.ExpectedMoveUnits = Vector3.Distance(Params.Owner.Position, Params.ActivationContext.Destination);
                }

                return true;
            }

            return SpellCastAIPreview.PreviewSpellCastAI(Params, SpellToCast, new CastSpellManeuver(SpellToCast, ActionsSpent), ActionsSpent);
        }

        // The menus list an action with the other actions of its user instead of with its spells.
        public override void OnEquip()
        {
            if (LoadedSpell.IsAction())
            {
                Params.Owner.Combat.HasClassActions = true;
            }
            else
            {
                Params.Owner.Combat.AddSpellCapability(Params.ActivationContext.ActivatedAction, LoadedSpell);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            CastSpellEffect LoadedEffect = new CastSpellEffect();
            LoadedEffect._SpellPath = BR.ReadString();
            LoadedEffect.LoadedSpell = new Spell(LoadedEffect._SpellPath);

            return LoadedEffect;
        }

        #region Properties

        [Category("Spell")]
        [Description("Path of the spell under Life Sim/Spells, without the extension.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }
            set
            {
                _SpellPath = value;
            }
        }

        #endregion
    }
}
