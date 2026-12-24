using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class UnarmedStanceEffect : ActionEffect
    {
        private string _AttackPath = "";
        private int _CircumstanceArmor;
        private bool _RequiresUnarmored;
        private bool _RequiresGround;
        private bool _RestrictsStrikes;
        private string _SpellPath = "";
        // The spell at SpellPath, loaded with the capability. Null for a stance that is not a spell.
        private Spell LoadedSpell;
        private UnarmedStance Stance;
        // The character the stance was made for: a stance that is a spell is cast by its owner.
        private PlayerCharacter StanceOwner;

        public UnarmedStanceEffect()
            : base("Unarmed Stance")
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter StanceUser = Params.Owner;

            return StanceUser.Combat.CombatEncounter != null && OverworldEncounter.CanEnterStance(StanceUser, Capability);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            if (Encounter == null)
            {
                Params.Owner.Logs.AddLog(Capability.Name + " requires an active turn-based encounter.");
                return;
            }
            Encounter.UseStance(Params.Owner, Capability);
        }

        public override void ActivateAutomatedAction()
        {
            Params.Owner.Orders.ListCurrentAIObjectiveStep.Add(new CombatStanceStep(Params.Owner, Params.Owner.Combat.CombatEncounter, Params.ActivationContext.ActivatedAction));
        }

        /// <summary>
        /// The character knows the stance once it has the capability. A stance without an unarmed attack is not one the character can enter.
        /// A stance that is a spell is entered by casting the spell.
        /// </summary>
        public override void OnEquip()
        {
            if (string.IsNullOrWhiteSpace(_AttackPath))
            {
                return;
            }

            if (Stance == null || StanceOwner != Params.Owner)
            {
                Weapon Attack = new Weapon(_AttackPath, null);
                if (Attack.WeaponCategory != Weapon.WeaponCategories.Unarmed)
                {
                    return;
                }

                Attack.EnsureTraits();
                CastableSpell StanceSpell = null;
                if (LoadedSpell != null)
                {
                    StanceSpell = new CastableSpell(Params.Owner, LoadedSpell);
                }

                Stance = new UnarmedStance(Attack, _RestrictsStrikes, _CircumstanceArmor, _RequiresUnarmored, _RequiresGround, StanceSpell);
                StanceOwner = Params.Owner;
            }

            Params.Owner.Combat.AddKnownStance(Params.ActivationContext.ActivatedAction, Stance);
            if (LoadedSpell != null)
            {
                Params.Owner.Combat.AddSpellCapability(Params.ActivationContext.ActivatedAction, LoadedSpell);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_AttackPath);
            BW.Write(_CircumstanceArmor);
            BW.Write(_RequiresUnarmored);
            BW.Write(_RequiresGround);
            BW.Write(_RestrictsStrikes);
            BW.Write(_SpellPath);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            UnarmedStanceEffect LoadedEffect = new UnarmedStanceEffect();
            LoadedEffect._AttackPath = BR.ReadString();
            LoadedEffect._CircumstanceArmor = BR.ReadInt32();
            LoadedEffect._RequiresUnarmored = BR.ReadBoolean();
            LoadedEffect._RequiresGround = BR.ReadBoolean();
            LoadedEffect._RestrictsStrikes = BR.ReadBoolean();
            LoadedEffect._SpellPath = BR.ReadString();
            if (LoadedEffect._SpellPath.Length > 0)
            {
                LoadedEffect.LoadedSpell = new Spell(LoadedEffect._SpellPath);
            }

            return LoadedEffect;
        }

        private sealed class UnarmedStance : CombatStance
        {
            private readonly bool RequiresUnarmored;
            private readonly bool RequiresGround;

            public UnarmedStance(Weapon Attack, bool RestrictsStrikes, int CircumstanceArmor, bool RequiresUnarmored, bool RequiresGround, CastableSpell StanceSpell)
                : base(Attack, RestrictsStrikes, CircumstanceArmor, StanceSpell)
            {
                this.RequiresUnarmored = RequiresUnarmored;
                this.RequiresGround = RequiresGround;
            }

            public override bool CanMaintain(PlayerCharacter Character)
            {
                if (RequiresGround && !Character.Movement.IsGroundedForCombat())
                {
                    return false;
                }

                Armor WornArmor = Character.Combat.WornArmor;
                return !RequiresUnarmored || WornArmor == null || string.Equals(WornArmor.Category, "Unarmored", StringComparison.OrdinalIgnoreCase);
            }
        }

        #region Properties

        [Category("Strike")]
        [Description("Path to the stance’s attack under Life Sim/Weapons, without the extension. Its traits give its damage type.")]
        [DefaultValue("")]
        public string AttackPath
        {
            get
            {
                return _AttackPath;
            }

            set
            {
                _AttackPath = value;
                Stance = null;
            }
        }

        [Category("Stance")]
        [Description("Circumstance bonus to Armor Class while the stance is active.")]
        [DefaultValue(0)]
        public int CircumstanceArmor
        {
            get
            {
                return _CircumstanceArmor;
            }

            set
            {
                _CircumstanceArmor = value;
                Stance = null;
            }
        }

        [Category("Stance")]
        [Description("Require the character to remain unarmored while in this stance.")]
        [DefaultValue(false)]
        public bool RequiresUnarmored
        {
            get
            {
                return _RequiresUnarmored;
            }

            set
            {
                _RequiresUnarmored = value;
                Stance = null;
            }
        }

        [Category("Stance")]
        [Description("Require ground contact to enter and maintain this stance.")]
        [DefaultValue(false)]
        public bool RequiresGround
        {
            get
            {
                return _RequiresGround;
            }

            set
            {
                _RequiresGround = value;
                Stance = null;
            }
        }

        [Category("Strike")]
        [Description("Allow only the linked unarmed attack while the stance is active.")]
        [DefaultValue(false)]
        public bool RestrictsStrikes
        {
            get
            {
                return _RestrictsStrikes;
            }

            set
            {
                _RestrictsStrikes = value;
                Stance = null;
            }
        }

        [Category("Spell")]
        [Description("Path of the spell under Life Sim/Spells, without the extension, cast to enter a stance that is a spell. Empty for a stance that is not a spell.")]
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
                Stance = null;
            }
        }

        #endregion
    }
}
