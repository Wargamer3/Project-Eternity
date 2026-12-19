using System;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A jump that ends with an unarmed Strike, even in the air. The jumper takes no falling damage when the fall is no longer than the jump was high.
    /// </summary>
    public sealed class FlyingKickEffect : ActionEffect
    {
        private EncounterJumpEffect.Jumps _Jump;

        public FlyingKickEffect()
            : this(EncounterJumpEffect.Jumps.Leap)
        {
        }

        private FlyingKickEffect(EncounterJumpEffect.Jumps Jump)
            : base("Flying Kick")
        {
            _Jump = Jump;
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Jumper = Params.Owner;

            return Jumper.Combat.CombatEncounter != null && OverworldEncounter.CanPayForJump(Jumper, Capability) && !Jumper.Combat.Prone;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            if (Encounter != null)
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterFlyingKick(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, Params.Owner,
                    Capability, new JumpRules(_Jump), new JumpStrikeRule(), new JumpHeightProtection()));
            }
        }

        public override void ActivateAutomatedAction()
        {
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(Convert.ToByte(_Jump));
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new FlyingKickEffect((EncounterJumpEffect.Jumps)BR.ReadByte());
        }

        /// <summary>
        /// The Strike at the end of the jump, against a foe within 5 feet of where the jump ended:
        /// with the attack of a basic Strike when it is unarmed, or else with the unarmed attack the jumper always has.
        /// </summary>
        private sealed class JumpStrikeRule : EncounterJumpStrike
        {
            public JumpStrikeRule()
                : base(true)
            {
            }

            public override Weapon GetAttack(OverworldEncounter Encounter, PlayerCharacter Character, PlayerCharacter Target)
            {
                if (CombatFrame.Distance(Character, Target) > PracticeMath.ToUnits(5f))
                {
                    return null;
                }

                Weapon Attack = OverworldEncounter.GetEncounterStrikeWeapon(Character);
                if (Attack != null && Attack.WeaponCategory == Weapon.WeaponCategories.Unarmed && Encounter.IsStrikeTarget(Character, Target, Attack))
                {
                    return Attack;
                }

                Weapon UnarmedAttack = Character.Combat.UnarmedAttack;
                if (UnarmedAttack != null && UnarmedAttack.WeaponCategory == Weapon.WeaponCategories.Unarmed && Encounter.IsStrikeTarget(Character, Target, UnarmedAttack))
                {
                    return UnarmedAttack;
                }

                return null;
            }
        }

        /// <summary>
        /// No falling damage when the fall is no longer than the jump was high.
        /// </summary>
        private sealed class JumpHeightProtection : JumpLandingProtection
        {
            public override bool ProtectsLanding(float FallFeet, float JumpHeightFeet)
            {
                return MathF.Round(FallFeet - JumpHeightFeet, 2) <= 0f;
            }
        }

        #region Properties

        [Category("Jump")]
        [Description("Encounter movement rules the jump of this capability uses.")]
        [DefaultValue(EncounterJumpEffect.Jumps.Leap)]
        public EncounterJumpEffect.Jumps Jump
        {
            get
            {
                return _Jump;
            }

            set
            {
                _Jump = value;
            }
        }

        #endregion
    }
}
