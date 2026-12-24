using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the last action the character used on its turn, before the one that is checked, made a Strike of this kind. Read at the moments of a spell or of another
    // action.
    public sealed class LastActionStrikeRequirement : LifeSimRequirement
    {
        public enum Results : byte { Any, Hit, Miss }

        private Results _Result = Results.Hit;
        private bool _MeleeOnly = true;
        private string _DamageTypes = "";
        private bool _GivenByShape = false;
        private bool _AgainstOpponent = false;
        private string _WeaponTraitPath = "";
        private bool _OnlyStrikeAction = false;

        public LastActionStrikeRequirement()
            : this(null)
        {
        }

        public LastActionStrikeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Last Action Strike", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Result = (Results)BR.ReadByte();
            _MeleeOnly = BR.ReadBoolean();
            _DamageTypes = BR.ReadString();
            _GivenByShape = BR.ReadBoolean();
            _AgainstOpponent = BR.ReadBoolean();
            _WeaponTraitPath = BR.ReadString();
            _OnlyStrikeAction = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Result);
            BW.Write(_MeleeOnly);
            BW.Write(_DamageTypes);
            BW.Write(_GivenByShape);
            BW.Write(_AgainstOpponent);
            BW.Write(_WeaponTraitPath);
            BW.Write(_OnlyStrikeAction);
        }

        public override bool CanActivatePassive()
        {
            StrikeContext LastStrike = Params.SpellCastContext.LastingSpell.SourceCastableSpell.FollowedStrike;
            if (LastStrike == null || (_MeleeOnly && LastStrike.Ranged) || (_AgainstOpponent && LastStrike.Target != Params.BattleContext.Opponent))
            {
                return false;
            }

            if (_OnlyStrikeAction && (LastStrike.Roll.MakingSpell != null || LastStrike.Roll.Activity.Length > 0))
            {
                return false;
            }

            if (_WeaponTraitPath.Length > 0 && !LastStrike.Attack.HasTraitAsset(_WeaponTraitPath))
            {
                return false;
            }

            return HasResult(LastStrike) && HasDealtDamage(LastStrike.Roll) && (!_GivenByShape || IsGivenByShape(LastStrike));
        }

        private bool HasResult(StrikeContext LastStrike)
        {
            switch (_Result)
            {
                case Results.Hit:
                    return LastStrike.Roll.Hit;

                case Results.Miss:
                    return !LastStrike.Roll.Hit;

                default:
                    return true;
            }
        }

        private bool HasDealtDamage(StrikeRoll Roll)
        {
            if (_DamageTypes.Length == 0)
            {
                return true;
            }

            return Roll.DamageDealt > 0 && DamageTypeGroups.CoversAny(_DamageTypes, Roll.DamageType);
        }

        private static bool IsGivenByShape(StrikeContext LastStrike)
        {
            PlayerCharacter Striker = LastStrike.Attacker;
            return Striker.BattleForm.IsFormWeapon(LastStrike.Attack) || Striker.UnarmedAttacks.GetGivenAttack(LastStrike.Attack) != null;
        }

        public override BaseSkillRequirement Copy()
        {
            LastActionStrikeRequirement NewRequirement = new LastActionStrikeRequirement(Params);
            NewRequirement._Result = _Result;
            NewRequirement._MeleeOnly = _MeleeOnly;
            NewRequirement._DamageTypes = _DamageTypes;
            NewRequirement._GivenByShape = _GivenByShape;
            NewRequirement._AgainstOpponent = _AgainstOpponent;
            NewRequirement._WeaponTraitPath = _WeaponTraitPath;
            NewRequirement._OnlyStrikeAction = _OnlyStrikeAction;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            LastActionStrikeRequirement CopyRequirement = (LastActionStrikeRequirement)Copy;
            _Result = CopyRequirement._Result;
            _MeleeOnly = CopyRequirement._MeleeOnly;
            _DamageTypes = CopyRequirement._DamageTypes;
            _GivenByShape = CopyRequirement._GivenByShape;
            _AgainstOpponent = CopyRequirement._AgainstOpponent;
            _WeaponTraitPath = CopyRequirement._WeaponTraitPath;
            _OnlyStrikeAction = CopyRequirement._OnlyStrikeAction;
        }

        #region Properties

        [Category("Strike")]
        [Description("How the Strike came out.")]
        [DefaultValue(Results.Hit)]
        public Results Result
        {
            get
            {
                return _Result;
            }
            set
            {
                _Result = value;
            }
        }

        [Category("Strike")]
        [Description("The Strike was a melee one.")]
        [DefaultValue(true)]
        public bool MeleeOnly
        {
            get
            {
                return _MeleeOnly;
            }
            set
            {
                _MeleeOnly = value;
            }
        }

        [Category("Strike")]
        [Description("The Strike dealt damage of one of these types, separated by |. Empty for any Strike.")]
        [DefaultValue("")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }
            set
            {
                _DamageTypes = value;
            }
        }

        [Category("Strike")]
        [Description("The Strike was made with an unarmed attack a spell or a battle form gives.")]
        [DefaultValue(false)]
        public bool GivenByShape
        {
            get
            {
                return _GivenByShape;
            }
            set
            {
                _GivenByShape = value;
            }
        }

        [Category("Strike")]
        [Description("The Strike was made against the opponent.")]
        [DefaultValue(false)]
        public bool AgainstOpponent
        {
            get
            {
                return _AgainstOpponent;
            }
            set
            {
                _AgainstOpponent = value;
            }
        }

        [Category("Strike")]
        [Description("The attack has this trait, relative to Life Sim/Traits. Empty for any.")]
        [DefaultValue("")]
        public string WeaponTraitPath
        {
            get
            {
                return _WeaponTraitPath;
            }
            set
            {
                _WeaponTraitPath = value;
            }
        }

        [Category("Strike")]
        [Description("The last action was the Strike itself, not another action that includes one.")]
        [DefaultValue(false)]
        public bool OnlyStrikeAction
        {
            get
            {
                return _OnlyStrikeAction;
            }
            set
            {
                _OnlyStrikeAction = value;
            }
        }

        #endregion
    }
}
