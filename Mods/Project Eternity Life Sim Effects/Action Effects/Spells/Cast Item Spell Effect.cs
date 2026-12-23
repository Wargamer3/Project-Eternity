using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Casts the spell of the item the capability names, from a source of the caster whose tradition has the spell: the spell of a scroll or a wand at the item's rank,
    /// or one spell of a staff's list at its rank. An item without daily uses is used up; one with daily uses spends one, or is overcharged once they are spent;
    /// a staff spends charges, or one charge and a spell slot for a spontaneous caster.
    /// The spell takes its own actions: a spell cast with a choice of actions offers each of them.
    /// </summary>
    public sealed class CastItemSpellEffect : ActionEffect
    {
        public CastItemSpellEffect()
            : base("Cast Item Spell")
        {
        }

        private CastableSpell CreateCastableSpell(CharacterCapability Capability)
        {
            return new CastableSpell(Params.Owner, Capability.SourceItemSpell, string.Empty, Capability.SourceItem, Capability.SourceItemSpellRank, false);
        }

        // The ways the spell user can pay for the cast: the item's own way, and one charge with a spell slot for a spontaneous caster casting from a staff.
        private List<CastableSpell> CreateCastWays(CharacterCapability Capability)
        {
            List<CastableSpell> ListCastWay = new List<CastableSpell>();
            CastableSpell ItemCast = CreateCastableSpell(Capability);
            if (ItemCast.CanCast())
            {
                ListCastWay.Add(ItemCast);
            }

            CastableSpell SlotCast = new CastableSpell(Params.Owner, Capability.SourceItemSpell, string.Empty, Capability.SourceItem, Capability.SourceItemSpellRank, true);
            if (SlotCast.CanSpendSpellSlotWithItem() && SlotCast.CanCast())
            {
                ListCastWay.Add(SlotCast);
            }

            return ListCastWay;
        }

        // The ways to cast the spell of the item outside a fight, for each way to pay for it.
        private List<OutsideSpellCast> GetOutsideCastWays(CharacterCapability Capability)
        {
            List<OutsideSpellCast> ListOutsideWay = new List<OutsideSpellCast>();
            foreach (CastableSpell CastWay in CreateCastWays(Capability))
            {
                ListOutsideWay.AddRange(OutsideSpellCast.GetCastWays(Params.RootMapContainer, CastWay));
            }

            return ListOutsideWay;
        }

        private static int GetLeastActions(CharacterCapability Capability)
        {
            return Capability.SourceItemSpell.MinActions;
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter SpellUser = Params.Owner;
            // A reaction spell is cast when its trigger happens, which an item's spell doesn't offer.
            if (Capability.SourceItem == null || Capability.SourceItemSpell == null || !Capability.SourceItem.CanBeActivatedToday()
                || Capability.SourceItemSpell.CastingTime == Spell.CastingTimes.Reaction)
            {
                return false;
            }

            if (SpellUser.Combat.CombatEncounter == null)
            {
                return GetOutsideCastWays(Capability).Count > 0;
            }

            foreach (CastableSpell CastWay in CreateCastWays(Capability))
            {
                if (SpellUser.Combat.ActionsLeft >= GetLeastActions(Capability) && new CastSpellManeuver(CastWay, GetLeastActions(Capability)).CanUse(SpellUser))
                {
                    return true;
                }
            }

            return false;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter SpellUser = Params.Owner;
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            Spell StoredSpell = Capability.SourceItemSpell;
            bool Overcharges = Capability.SourceItem.NeedsOvercharge();
            string Prompt = Capability.Name + "    Choose how to cast it";
            if (Overcharges)
            {
                Prompt = "Overcharge " + Capability.SourceItem.Name + ": it breaks, or is destroyed on a failed DC 10 flat check";
            }

            if (Encounter == null)
            {
                ActionPanelSpellCastOutsideEncounter.OpenCastWays(Params.User, Params.RootMapContainer, Prompt, Overcharges, GetOutsideCastWays(Capability));
                return;
            }

            List<CastableSpell> ListCastWay = CreateCastWays(Capability);
            CastableSpell SpellToCast = ListCastWay[0];
            if (SpellToCast.NeedsPlacement())
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterSpellBarrier(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                    Encounter, SpellUser, Capability, SpellToCast, StoredSpell.MinActions));
                return;
            }

            List<string> ListCastChoice = SpellToCast.GetCastChoices();
            if (ListCastChoice.Count == 0 && StoredSpell.MinActions == StoredSpell.MaxActions && !Overcharges && ListCastWay.Count == 1
                && !SpellToCast.CanCastAtGuessedSpace(StoredSpell.MinActions))
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(ActionPanelOverworldEncounterSpellTargets.CreateTargetPanel(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                    Encounter, SpellUser, Capability, SpellToCast, StoredSpell.MinActions, StoredSpell.MinActions));
                return;
            }

            if (ListCastChoice.Count == 0)
            {
                ListCastChoice.Add(string.Empty);
            }

            List<ActionPanel> ListChoicePanel = new List<ActionPanel>();
            foreach (CastableSpell CastWay in ListCastWay)
            {
                for (int A = StoredSpell.MinActions; A <= StoredSpell.MaxActions && A <= SpellUser.Combat.ActionsLeft; A++)
                {
                    foreach (string CastChoice in ListCastChoice)
                    {
                        ListChoicePanel.Add(new ActionPanelOverworldEncounterSpellCastChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, SpellUser,
                            Capability, CastWay.CreateWithChoice(CastChoice), A, A));
                    }

                    // A spell attack at one creature can also be cast at a space guessed for a creature its user can't detect.
                    foreach (string CastChoice in ListCastChoice)
                    {
                        CastableSpell ChosenSpell = CastWay.CreateWithChoice(CastChoice);
                        if (ChosenSpell.CanCastAtGuessedSpace(A))
                        {
                            ListChoicePanel.Add(new ActionPanelOverworldEncounterSpellSpace(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, SpellUser,
                                Capability, ChosenSpell, A, A));
                        }
                    }
                }
            }

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, SpellUser, Prompt, ListChoicePanel));
        }

        // The AI casts the spell with the fewest actions it takes and the first option it offers.
        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            CastableSpell SpellToCast = CreateCastableSpell(Capability);
            List<string> ListCastChoice = SpellToCast.GetCastChoices();
            if (ListCastChoice.Count > 0)
            {
                SpellToCast = SpellToCast.CreateWithChoice(ListCastChoice[0]);
            }

            SpellToCast = SpellAimAI.CreateAimedAI(Params, SpellToCast);
            if (SpellToCast.Placement == null && SpellToCast.NeedsPlacement())
            {
                return;
            }

            EncounterManeuverAI.QueueAIManeuver(Params, new CastSpellManeuver(SpellToCast, GetLeastActions(Capability)), GetLeastActions(Capability));
        }

        // The AI does not risk an item: overcharging one is worth nothing to it.
        public override bool PreviewForAI()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            if (Capability.SourceItem == null || Capability.SourceItemSpell == null || Capability.SourceItem.NeedsOvercharge())
            {
                return true;
            }

            CastableSpell SpellToCast = SpellAimAI.CreateAimedAI(Params, CreateCastableSpell(Capability));
            if (SpellToCast.Placement == null && SpellToCast.NeedsPlacement())
            {
                return true;
            }

            return SpellCastAIPreview.PreviewSpellCastAI(Params, SpellToCast, new CastSpellManeuver(SpellToCast, GetLeastActions(Capability)), GetLeastActions(Capability));
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new CastItemSpellEffect();
        }
    }
}
