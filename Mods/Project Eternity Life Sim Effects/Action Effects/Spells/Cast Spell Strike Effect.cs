using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Casts a spell delivered by one unarmed Strike of the character, or by both Strikes of a Strike pair when a pair path is set.
    /// The spell's skill chain says what each Strike gains, such as a status bonus and extra dice of a damage type chosen for that Strike.
    /// The capability's action cost is the actions spent on the spell and its Strikes.
    /// </summary>
    public sealed class CastSpellStrikeEffect : ActionEffect
    {
        private string _SpellPath = "";
        private string _PairPath = "";
        private bool _Flourish;
        private bool _AllowsEquippedWeapon;
        private string _AnimationClip = "";
        private string _AnimationTimelinePath = "";
        // The spell at SpellPath, loaded with the capability.
        private Spell LoadedSpell;

        public CastSpellStrikeEffect()
            : base("Cast Spell Strike")
        {
        }

        private CastableSpell CreateCastableSpell()
        {
            return new CastableSpell(Params.Owner, LoadedSpell);
        }

        /// <summary>
        /// The damage types each Strike can choose from, as the spell's skill chain gives them at the rank it is cast at.
        /// </summary>
        private static List<string> GetDamageTypes(CastableSpell StrikeSpell, int ActionCost, PlayerCharacter Target)
        {
            return new List<string>(StrikeSpell.Prepare(StrikeSpell.GetCastRank(), ActionCost, Target).ListStrikeDamageType);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter SpellUser = Params.Owner;
            int ActionCost = SpellUser.Combat.GetDiscountedActionCost(Capability);
            CastableSpell StrikeSpell = CreateCastableSpell();
            if (SpellUser.Combat.CombatEncounter == null || SpellUser.Combat.ActionsLeft < ActionCost || !StrikeSpell.CanCast() || GetDamageTypes(StrikeSpell, ActionCost, null).Count == 0)
            {
                return false;
            }

            if (string.IsNullOrEmpty(_PairPath))
            {
                Weapon StrikeAttack = GetStrikeAttack(SpellUser);
                return StrikeAttack != null && SpellUser.Combat.AllowsStrike(StrikeAttack);
            }

            return OverworldEncounter.CanUseStrikePair(SpellUser, ActionCost, GetStrikePair(SpellUser));
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter SpellUser = Params.Owner;
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            int ActionCost = SpellUser.Combat.GetDiscountedActionCost(Capability);
            if (string.IsNullOrEmpty(_PairPath))
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterSpellStrike(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                    Encounter, SpellUser, Capability, CreateCastableSpell(), GetStrikeAttack(SpellUser), ActionCost));
                return;
            }

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterSpellStrikePair(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, SpellUser, Capability, CreateCastableSpell(), GetStrikePair(SpellUser), ActionCost, _PairPath));
        }

        /// <summary>
        /// The unarmed attack of the single Strike: the one of the active stance, or else the one the character always has.
        /// </summary>
        private Weapon GetStrikeAttack(PlayerCharacter SpellUser)
        {
            CombatStance Stance = SpellUser.Combat.GetActiveStance();
            if (Stance != null)
            {
                Weapon StanceAttack = Stance.GetStrikeWeapon(SpellUser);
                if (StanceAttack != null && StanceAttack.WeaponCategory == Weapon.WeaponCategories.Unarmed)
                {
                    return StanceAttack;
                }
            }

            return SpellUser.Combat.UnarmedAttack;
        }

        /// <summary>
        /// The pair with the unarmed attack of the spell user, as the stance and the weapon in hand make the character strike now.
        /// </summary>
        private UnarmedStrikePair GetStrikePair(PlayerCharacter SpellUser)
        {
            UnarmedStrikePair BasePair = new UnarmedStrikePair(SpellUser.Combat.UnarmedAttack, _Flourish, _AllowsEquippedWeapon, _AnimationClip, _AnimationTimelinePath);
            return OverworldEncounter.GetStrikePair(SpellUser, BasePair, false);
        }

        /// <summary>
        /// Expects one Strike, or two for a pair, when the spell can be cast now and its attack reaches the target of the activation context.
        /// </summary>
        public override bool PreviewForAI()
        {
            PlayerCharacter SpellUser = Params.Owner;
            if (!CanActivate(Params.ActivationContext.ActivatedAction))
            {
                return true;
            }

            if (string.IsNullOrEmpty(_PairPath))
            {
                if (SpellUser.Combat.CombatEncounter.IsStrikeTarget(SpellUser, Params.ActivationContext.Target, GetStrikeAttack(SpellUser)))
                {
                    Params.AIActionPreview.ExpectedStrikeCount = 1;
                }

                return true;
            }

            if (SpellUser.Combat.CombatEncounter.IsStrikeTarget(SpellUser, Params.ActivationContext.Target, GetStrikePair(SpellUser).Attack))
            {
                Params.AIActionPreview.ExpectedStrikeCount = 2;
            }

            return true;
        }

        /// <summary>
        /// Strikes the target of the activation context, once or with both Strikes of the pair, with the extra damage type it is weakest to.
        /// </summary>
        public override void ActivateAutomatedAction()
        {
            PlayerCharacter SpellUser = Params.Owner;
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            PlayerCharacter Target = Params.ActivationContext.Target;
            int ActionCost = SpellUser.Combat.GetDiscountedActionCost(Capability);
            CastableSpell StrikeSpell = CreateCastableSpell();
            string DamageType = ChooseAIDamageType(GetDamageTypes(StrikeSpell, ActionCost, Target), Target);
            if (string.IsNullOrEmpty(_PairPath))
            {
                SpellUser.Orders.ListCurrentAIObjectiveStep.Add(new CombatSpellStrikeStep(SpellUser, Encounter, Capability, StrikeSpell, GetStrikeAttack(SpellUser), ActionCost, Target,
                    DamageType));
                return;
            }

            SpellUser.Orders.ListCurrentAIObjectiveStep.Add(new CombatSpellStrikePairStep(SpellUser, Encounter, Capability, StrikeSpell, GetStrikePair(SpellUser), ActionCost, _PairPath,
                Target, DamageType));
        }

        /// <summary>
        /// The damage type the target takes the most from: its weakness minus its resistance, skipping the types it is immune to. The first listed type wins ties.
        /// </summary>
        private static string ChooseAIDamageType(List<string> ListDamageType, PlayerCharacter Target)
        {
            string BestDamageType = ListDamageType[0];
            int BestDamageChange = int.MinValue;
            foreach (string DamageType in ListDamageType)
            {
                if (Target.Combat.IsImmune(DamageType))
                {
                    continue;
                }

                int DamageChange = Target.Combat.Weakness(DamageType) - Target.Combat.Resistance(DamageType);
                if (DamageChange > BestDamageChange)
                {
                    BestDamageChange = DamageChange;
                    BestDamageType = DamageType;
                }
            }

            return BestDamageType;
        }

        public override void OnEquip()
        {
            Params.Owner.Combat.AddSpellCapability(Params.ActivationContext.ActivatedAction, LoadedSpell);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_PairPath);
            BW.Write(_Flourish);
            BW.Write(_AllowsEquippedWeapon);
            BW.Write(_AnimationClip);
            BW.Write(_AnimationTimelinePath);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            CastSpellStrikeEffect LoadedEffect = new CastSpellStrikeEffect();
            LoadedEffect._SpellPath = BR.ReadString();
            LoadedEffect._PairPath = BR.ReadString();
            LoadedEffect._Flourish = BR.ReadBoolean();
            LoadedEffect._AllowsEquippedWeapon = BR.ReadBoolean();
            LoadedEffect._AnimationClip = BR.ReadString();
            LoadedEffect._AnimationTimelinePath = BR.ReadString();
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

        [Category("Strike Pair")]
        [Description("Capability path of the two-Strike activity this option casts with: rules that apply to that activity apply to these Strikes. Leave blank for a single unarmed Strike.")]
        [DefaultValue("")]
        public string PairPath
        {
            get
            {
                return _PairPath;
            }
            set
            {
                _PairPath = value;
            }
        }

        [Category("Strike Pair")]
        [Description("The two Strikes use the turn's flourish and share its limit with other flourish actions.")]
        [DefaultValue(false)]
        public bool Flourish
        {
            get
            {
                return _Flourish;
            }
            set
            {
                _Flourish = value;
            }
        }

        [Category("Strike Pair")]
        [Description("Lets a weapon replace the unarmed attack of both Strikes: a melee weapon in hand that a feat of the character allows, or the ranged weapon of the active stance.")]
        [DefaultValue(false)]
        public bool AllowsEquippedWeapon
        {
            get
            {
                return _AllowsEquippedWeapon;
            }
            set
            {
                _AllowsEquippedWeapon = value;
            }
        }

        [Category("Strike Pair")]
        [Description("Name of the attack animation of the two Strikes, imported from the Life Sim character animation folder.")]
        [DefaultValue("")]
        public string AnimationClip
        {
            get
            {
                return _AnimationClip;
            }
            set
            {
                _AnimationClip = value;
            }
        }

        [Category("Strike Pair")]
        [Description("Animation Editor timeline of the two Strikes under Content/Animations, without the file extension. Name a Marker Strike Contact and give it two keys.")]
        [DefaultValue("")]
        public string AnimationTimelinePath
        {
            get
            {
                return _AnimationTimelinePath;
            }
            set
            {
                _AnimationTimelinePath = value;
            }
        }

        #endregion
    }
}
