using System;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A jump that ends with a melee Strike, even in the air. The jumper takes no falling damage when the fall is no longer than the jump was high.
    /// </summary>
    public sealed class JumpStrikeEffect : ActionEffect
    {
        private EncounterJumpEffect.Jumps _Jump;
        private bool _OnlyUnarmed;
        private bool _JumpsFarther;
        private int _SpeedMultiplier;

        public JumpStrikeEffect()
            : this(EncounterJumpEffect.Jumps.Leap, true, false, 1)
        {
        }

        private JumpStrikeEffect(EncounterJumpEffect.Jumps Jump, bool OnlyUnarmed, bool JumpsFarther, int SpeedMultiplier)
            : base("Jump Strike")
        {
            _Jump = Jump;
            _OnlyUnarmed = OnlyUnarmed;
            _JumpsFarther = JumpsFarther;
            _SpeedMultiplier = SpeedMultiplier;
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Jumper = Params.Owner;

            return Jumper.Combat.CombatEncounter != null && OverworldEncounter.CanStartJump(Jumper, Capability) && !Jumper.Combat.Prone;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            if (Encounter != null)
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterJumpStrike(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, Params.Owner,
                    Capability, new JumpRules(_Jump, _JumpsFarther, _SpeedMultiplier), new JumpStrikeRules(_OnlyUnarmed), new JumpHeightProtection()));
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
            BW.Write(_OnlyUnarmed);
            BW.Write(_JumpsFarther);
            BW.Write(_SpeedMultiplier);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new JumpStrikeEffect((EncounterJumpEffect.Jumps)BR.ReadByte(), BR.ReadBoolean(), BR.ReadBoolean(), BR.ReadInt32());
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

        [Category("Strike")]
        [Description("The Strike is made with an unarmed attack against a foe within 5 feet, as a kick. Otherwise it is made with any melee attack that reaches its target.")]
        [DefaultValue(true)]
        public bool OnlyUnarmed
        {
            get
            {
                return _OnlyUnarmed;
            }

            set
            {
                _OnlyUnarmed = value;
            }
        }

        [Category("Jump")]
        [Description("A High Jump goes as high as a Long Jump goes far, and either one can be as long as twice the Speed of the jumper.")]
        [DefaultValue(false)]
        public bool JumpsFarther
        {
            get
            {
                return _JumpsFarther;
            }

            set
            {
                _JumpsFarther = value;
            }
        }


        [Category("Jump")]
        [Description("How many times the Speed of the jumper its jump can be long, when it jumps farther.")]
        [DefaultValue(1)]
        public int SpeedMultiplier
        {
            get
            {
                return _SpeedMultiplier;
            }
            set
            {
                _SpeedMultiplier = value;
            }
        }

        #endregion
    }
}
