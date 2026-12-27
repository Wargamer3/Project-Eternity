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
            return DistanceFeet > 0 && SpellToCast.CanCast() && SpellToCast.CanBeginCasting() && WorldTravel.GetTownsWithin(SpellToCast.SpellUser, DistanceFeet).Count > 0;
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

            int ActionCost = SpellUser.Combat.GetDiscountedActionCost(Capability);
            if (SpellToCast.NeedsDestination())
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterSpellDestination(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                    Encounter, SpellUser, Capability, SpellToCast, ActionCost));
                return;
            }

            // A barrier with options, as the metal of a wall, is placed once its option is chosen (ActionPanelOverworldEncounterSpellCastChoice).
            if (SpellToCast.NeedsPlacement() && SpellToCast.GetCastChoices().Count == 0)
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterSpellBarrier(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                    Encounter, SpellUser, Capability, SpellToCast, ActionCost));
                return;
            }

            List<CastableSpell> ListWayCast = SpellToCast.CreateForEachWay();
            List<string> ListCastChoice = SpellToCast.GetCastChoices();
            List<int> ListActionsSpent = GetActionsSpentChoices(Capability, SpellToCast);
            bool CanAmp = SpellToCast.CanAmp();
            if (ListWayCast.Count == 1 && ListCastChoice.Count == 0 && ListActionsSpent.Count == 1 && !CanAmp && !SpellToCast.CanCastAtGuessedSpace(ListActionsSpent[0])
                && !CanCastAtSection(Encounter, SpellToCast, ListActionsSpent[0]))
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(ActionPanelOverworldEncounterSpellTargets.CreateTargetPanel(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                    Encounter, SpellUser, Capability, SpellToCast, ListActionsSpent[0], ActionCost));
                return;
            }

            string Prompt = Capability.Name + "    Choose an option";
            if (ListActionsSpent.Count > 1 || ListWayCast.Count > 1)
            {
                Prompt = Capability.Name + "    Choose how to cast it";
            }

            bool HasOptions = ListCastChoice.Count > 0;
            if (!HasOptions)
            {
                ListCastChoice.Add(string.Empty);
            }

            // The actions the spell is cast with cost its user as many, less what makes the cast quicker.
            int Discount = Capability.ActionCost - ActionCost;
            List<ActionPanel> ListChoicePanel = new List<ActionPanel>();
            foreach (CastableSpell WayCast in ListWayCast)
            {
                foreach (int ActionsSpent in ListActionsSpent)
                {
                    List<string> ListOfferedChoice = WayCast.GetCastChoices(ActionsSpent);
                    if (ListOfferedChoice.Count == 0 && !HasOptions)
                    {
                        ListOfferedChoice.Add(string.Empty);
                    }

                    foreach (string CastChoice in ListOfferedChoice)
                    {
                        ListChoicePanel.Add(new ActionPanelOverworldEncounterSpellCastChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, SpellUser,
                            Capability, WayCast.CreateWithChoice(CastChoice), ActionsSpent, ActionsSpent - Discount));
                    }
                }
            }

            AddGuessedSpaceChoices(ListChoicePanel, Encounter, Capability, SpellToCast, ListActionsSpent, ListCastChoice, Discount);
            AddSectionChoices(ListChoicePanel, Encounter, Capability, SpellToCast, ListActionsSpent, ListCastChoice, Discount);

            // The amp may offer its own options, such as the size of an amped cone.
            if (CanAmp)
            {
                CastableSpell AmpedSpell = SpellToCast.CreateAmped();
                List<string> ListAmpedChoice = AmpedSpell.GetCastChoices();
                if (ListAmpedChoice.Count == 0)
                {
                    ListAmpedChoice.Add(string.Empty);
                }

                foreach (int ActionsSpent in ListActionsSpent)
                {
                    foreach (string CastChoice in ListAmpedChoice)
                    {
                        ListChoicePanel.Add(new ActionPanelOverworldEncounterSpellCastChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, SpellUser,
                            Capability, AmpedSpell.CreateWithChoice(CastChoice), ActionsSpent, ActionsSpent - Discount));
                    }
                }

                AddGuessedSpaceChoices(ListChoicePanel, Encounter, Capability, AmpedSpell, ListActionsSpent, ListAmpedChoice, Discount);
            }

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, SpellUser, Prompt, ListChoicePanel));
        }

        // A line for each way to cast a spell attack at one creature at a guessed space instead, for a creature its user can't detect.
        private void AddGuessedSpaceChoices(List<ActionPanel> ListChoicePanel, OverworldEncounter Encounter, CharacterCapability Capability, CastableSpell SpellToCast,
            List<int> ListActionsSpent, List<string> ListCastChoice, int Discount)
        {
            foreach (int ActionsSpent in ListActionsSpent)
            {
                foreach (string CastChoice in ListCastChoice)
                {
                    CastableSpell ChosenSpell = SpellToCast.CreateWithChoice(CastChoice);
                    if (ChosenSpell.CanCastAtGuessedSpace(ActionsSpent))
                    {
                        ListChoicePanel.Add(new ActionPanelOverworldEncounterSpellSpace(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, Params.Owner,
                            Capability, ChosenSpell, ActionsSpent, ActionsSpent - Discount));
                    }
                }
            }
        }

        // A spell that can target an object can be cast at a section of a spell's barrier in its reach, as a wall of force to disintegrate.
        private void AddSectionChoices(List<ActionPanel> ListChoicePanel, OverworldEncounter Encounter, CharacterCapability Capability, CastableSpell SpellToCast,
            List<int> ListActionsSpent, List<string> ListCastChoice, int Discount)
        {
            foreach (int ActionsSpent in ListActionsSpent)
            {
                foreach (string CastChoice in ListCastChoice)
                {
                    CastableSpell ChosenSpell = SpellToCast.CreateWithChoice(CastChoice);
                    if (CanCastAtSection(Encounter, ChosenSpell, ActionsSpent))
                    {
                        ListChoicePanel.Add(new ActionPanelOverworldEncounterSpellSection(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, Params.Owner,
                            Capability, ChosenSpell, ActionsSpent, ActionsSpent - Discount));
                    }
                }
            }
        }

        private bool CanCastAtSection(OverworldEncounter Encounter, CastableSpell SpellToCast, int ActionsSpent)
        {
            return SpellToCast.CanTargetBarrierSection(ActionsSpent) && BarrierSpellCast.GetTargets(Encounter.Fight, SpellToCast, ActionsSpent).Count > 0;
        }

        // The numbers of actions the spell can be cast with: those of the spell its skills do something with and its user has left to pay, from the capability's.
        private List<int> GetActionsSpentChoices(CharacterCapability Capability, CastableSpell SpellToCast)
        {
            PlayerCharacter SpellUser = Params.Owner;
            int Discount = Capability.ActionCost - SpellUser.Combat.GetDiscountedActionCost(Capability);
            List<int> ListActionsSpent = new List<int>();
            ListActionsSpent.Add(Capability.ActionCost);
            for (int A = LoadedSpell.MinActions; A <= LoadedSpell.MaxActions; A++)
            {
                if (A != Capability.ActionCost && A - Discount <= SpellUser.Combat.ActionsLeft && SpellToCast.CanCastWithActions(A))
                {
                    ListActionsSpent.Add(A);
                }
            }

            ListActionsSpent.Sort();
            return ListActionsSpent;
        }

        // The AI casts a spell with a choice of actions with those it expects the most from, the fewest for as much, as a heal that gives one ally more with 2 actions than with 3.
        // It casts one it can't estimate with as many as it can: more actions make the spell stronger.
        private int GetAIActionsSpent(CharacterCapability Capability, CastableSpell SpellToCast)
        {
            List<int> ListActionsSpent = GetActionsSpentChoices(Capability, SpellToCast);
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
            int ActionCost = ActionsSpent - Capability.ActionCost + Params.Owner.Combat.GetDiscountedActionCost(Capability);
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
