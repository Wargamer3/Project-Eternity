using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Slam Down: a two-action flourish melee Strike that Trips the target when it hits and deals damage.
    /// Crashing Slam changes this action instead of adding one: when the user has the feat, the Trip is a critical success without a check.
    /// </summary>
    public sealed class SlamDownEffect : ActionEffect
    {
        private string _CrashingSlamFeatPath = "Pathfinder 2e/Crashing Slam";

        public SlamDownEffect()
            : base("Slam Down")
        {
        }

        private SlamDownManeuver CreateManeuver(CharacterCapability Capability)
        {
            PlayerCharacter SlamUser = Params.Owner;

            return new SlamDownManeuver(Capability.Name, !string.IsNullOrEmpty(_CrashingSlamFeatPath) && SlamUser.HasFeat(_CrashingSlamFeatPath));
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter SlamUser = Params.Owner;

            return SlamUser.Combat.CombatEncounter != null && SlamUser.Combat.ActionsLeft >= SlamUser.Combat.GetDiscountedActionCost(Capability)
                && CreateManeuver(Capability).CanUse(SlamUser);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter SlamUser = Params.Owner;

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                SlamUser.Combat.CombatEncounter, SlamUser, Capability, CreateManeuver(Capability), SlamUser.Combat.GetDiscountedActionCost(Capability)));
        }

        public override void ActivateAutomatedAction()
        {
            PlayerCharacter SlamUser = Params.Owner;
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;

            SlamUser.Orders.ListCurrentAIObjectiveStep.Add(new CombatManeuverStep(SlamUser, SlamUser.Combat.CombatEncounter, Capability, CreateManeuver(Capability),
                Params.ActivationContext.Target, SlamUser.Combat.GetDiscountedActionCost(Capability)));
        }

        /// <summary>
        /// Tells the AI the average damage of the Strike, and of the critical Trip with Crashing Slam, on a hostile target it can slam.
        /// </summary>
        public override bool PreviewForAI()
        {
            PlayerCharacter SlamUser = Params.Owner;
            PlayerCharacter AimTarget = Params.ActivationContext.Target;
            SlamDownManeuver Maneuver = CreateManeuver(Params.ActivationContext.ActivatedAction);
            Skirmish Fight = SlamUser.Combat.CombatEncounter.Fight;
            if (Maneuver.CanUse(SlamUser) && Fight.Relations.IsHostile(SlamUser, AimTarget) && Maneuver.CanTarget(Fight, SlamUser, AimTarget))
            {
                Params.AIActionPreview.ExpectedHostileTargetCount = 1;
                Params.AIActionPreview.ExpectedDamage = FlatCheckAI.ScaleAIEstimate(Fight, SlamUser, AimTarget, Maneuver.GetAverageDamage(SlamUser));
            }

            return true;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_CrashingSlamFeatPath);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            SlamDownEffect LoadedEffect = new SlamDownEffect();
            LoadedEffect._CrashingSlamFeatPath = BR.ReadString();

            return LoadedEffect;
        }

        #region Properties

        [Category("Slam Down")]
        [Description("Feat that turns the Trip into a critical success without a check, and lets a two-handed weapon deal its own die on it. Empty for none.")]
        [DefaultValue("Pathfinder 2e/Crashing Slam")]
        public string CrashingSlamFeatPath
        {
            get
            {
                return _CrashingSlamFeatPath;
            }
            set
            {
                _CrashingSlamFeatPath = value;
            }
        }

        #endregion
    }
}
