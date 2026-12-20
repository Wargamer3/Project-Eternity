using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Vicious Swing: a two-action flourish melee Strike that adds weapon damage dice, more at higher levels, and counts as two attacks.
    /// </summary>
    public sealed class ViciousSwingEffect : ActionEffect
    {
        private int _ExtraWeaponDice = 1;
        private int _SecondDieLevel = 10;
        private int _ThirdDieLevel = 18;

        public ViciousSwingEffect()
            : base("Vicious Swing")
        {
        }

        private ViciousSwingManeuver CreateManeuver(CharacterCapability Capability)
        {
            PlayerCharacter SwingUser = Params.Owner;
            int ExtraDice = _ExtraWeaponDice;
            if (SwingUser.Level >= _SecondDieLevel)
            {
                ExtraDice++;
            }
            if (SwingUser.Level >= _ThirdDieLevel)
            {
                ExtraDice++;
            }

            return new ViciousSwingManeuver(Capability.Name, Capability.ActionCost, ExtraDice);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter SwingUser = Params.Owner;

            return SwingUser.Combat.CombatEncounter != null && SwingUser.Combat.ActionsLeft >= SwingUser.Combat.GetDiscountedActionCost(Capability)
                && CreateManeuver(Capability).CanUse(SwingUser);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter SwingUser = Params.Owner;

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                SwingUser.Combat.CombatEncounter, SwingUser, Capability, CreateManeuver(Capability), SwingUser.Combat.GetDiscountedActionCost(Capability)));
        }

        public override void ActivateAutomatedAction()
        {
            PlayerCharacter SwingUser = Params.Owner;
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;

            SwingUser.Orders.ListCurrentAIObjectiveStep.Add(new CombatManeuverStep(SwingUser, SwingUser.Combat.CombatEncounter, Capability, CreateManeuver(Capability),
                Params.ActivationContext.Target, SwingUser.Combat.GetDiscountedActionCost(Capability)));
        }

        /// <summary>
        /// Tells the AI the average damage of the swing on a hostile target within reach.
        /// </summary>
        public override bool PreviewForAI()
        {
            PlayerCharacter SwingUser = Params.Owner;
            PlayerCharacter AimTarget = Params.ActivationContext.Target;
            ViciousSwingManeuver Maneuver = CreateManeuver(Params.ActivationContext.ActivatedAction);
            Skirmish Fight = SwingUser.Combat.CombatEncounter.Fight;
            if (Maneuver.CanUse(SwingUser) && Fight.Relations.IsHostile(SwingUser, AimTarget) && Maneuver.CanTarget(Fight, SwingUser, AimTarget))
            {
                Params.AIActionPreview.ExpectedHostileTargetCount = 1;
                Params.AIActionPreview.ExpectedDamage = FlatCheckAI.ScaleAIEstimate(Fight, SwingUser, AimTarget, Maneuver.GetAverageDamage(SwingUser));
            }

            return true;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ExtraWeaponDice);
            BW.Write(_SecondDieLevel);
            BW.Write(_ThirdDieLevel);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            ViciousSwingEffect LoadedEffect = new ViciousSwingEffect();
            LoadedEffect._ExtraWeaponDice = BR.ReadInt32();
            LoadedEffect._SecondDieLevel = BR.ReadInt32();
            LoadedEffect._ThirdDieLevel = BR.ReadInt32();

            return LoadedEffect;
        }

        #region Properties

        [Category("Vicious Swing")]
        [Description("Weapon damage dice the swing adds when it hits, before the level increases.")]
        [DefaultValue(1)]
        public int ExtraWeaponDice
        {
            get
            {
                return _ExtraWeaponDice;
            }
            set
            {
                _ExtraWeaponDice = value;
            }
        }

        [Category("Vicious Swing")]
        [Description("Level from which the swing adds one more weapon damage die.")]
        [DefaultValue(10)]
        public int SecondDieLevel
        {
            get
            {
                return _SecondDieLevel;
            }
            set
            {
                _SecondDieLevel = value;
            }
        }

        [Category("Vicious Swing")]
        [Description("Level from which the swing adds a third extra weapon damage die.")]
        [DefaultValue(18)]
        public int ThirdDieLevel
        {
            get
            {
                return _ThirdDieLevel;
            }
            set
            {
                _ThirdDieLevel = value;
            }
        }

        #endregion
    }
}
