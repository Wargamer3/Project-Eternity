using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Seek: a secret Perception check against the Stealth DC of the hidden and undetected creatures in a cone from the user or a burst it sees (EncounterSeek).
    // The user chooses the area, then the point.
    public sealed class EncounterSeekEffect : ActionEffect
    {
        public const string Name = "Encounter Seek";

        private int _ConeFeet = 30;
        private int _BurstFeet = 15;

        public EncounterSeekEffect()
            : base(Name)
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Seeker = Params.Owner;
            OverworldEncounter Encounter = Seeker.Combat.CombatEncounter;

            if (Encounter == null || !Encounter.CanAct(Seeker) || Seeker.Combat.ActionsLeft < Encounter.GetActionCost(Seeker, Capability))
            {
                return false;
            }

            // One that costs nothing is for once a round.
            return Capability.ActionCost > 0 || !Seeker.Combat.HasSpentOncePerRound(Capability.RelativePath, Encounter.Fight.Round);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter Seeker = Params.Owner;
            OverworldEncounter Encounter = Seeker.Combat.CombatEncounter;
            int ActionCost = Encounter.GetActionCost(Seeker, Capability);
            List<ActionPanel> ListAreaChoice = new List<ActionPanel>();
            ListAreaChoice.Add(new ActionPanelOverworldEncounterSeek(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, Seeker, Capability,
                EncounterSeek.Areas.Cone, _ConeFeet, ActionCost));
            ListAreaChoice.Add(new ActionPanelOverworldEncounterSeek(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, Seeker, Capability,
                EncounterSeek.Areas.Burst, _BurstFeet, ActionCost));

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, Seeker, Capability.Name + "    Choose the area to scan", ListAreaChoice));
        }

        // The AI Seeks a burst on the space it last knew the target of the activation in, a hostile it lost track of (EncounterGuessedSpace).
        public override void ActivateAutomatedAction()
        {
            PlayerCharacter Seeker = Params.Owner;
            PlayerCharacter LostHostile = Params.ActivationContext.Target;
            OverworldEncounter Encounter = Seeker.Combat.CombatEncounter;
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            if (Encounter == null || LostHostile == null || !Encounter.Fight.Awareness.HasLastKnownPlace(Seeker, LostHostile))
            {
                return;
            }

            Vector3 GuessedSpace = EncounterGuessedSpace.GetAIGuessedSpace(Encounter.Fight, Seeker, LostHostile);
            SpellDamageArea ScannedArea = EncounterSeek.CreateScannedArea(Seeker, EncounterSeek.Areas.Burst, _BurstFeet, GuessedSpace);
            Seeker.Orders.ListCurrentAIObjectiveStep.Add(new CombatSeekStep(Seeker, Encounter, Capability, Encounter.GetActionCost(Seeker, Capability), ScannedArea));
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ConeFeet);
            BW.Write(_BurstFeet);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterSeekEffect { _ConeFeet = BR.ReadInt32(), _BurstFeet = BR.ReadInt32() };
        }

        #region Properties

        [Category("Rules")]
        [Description("Length in feet of the cone Seek scans from its user.")]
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

        [Category("Rules")]
        [Description("Radius in feet of the burst Seek scans on a point its user sees.")]
        [DefaultValue(15)]
        public int BurstFeet
        {
            get
            {
                return _BurstFeet;
            }

            set
            {
                _BurstFeet = value;
            }
        }

        #endregion
    }
}
