using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the gesture is for another creature than its user, or for its user alone. A foe among the targets makes it neither, unless foes are allowed.
    public sealed class GestureReachesOtherRequirement : LifeSimRequirement
    {
        private bool _ReachesOther = true;
        private bool _AllowsFoes = false;
        private bool _OnGround = false;
        private int _MaximumFeet = 0;

        public GestureReachesOtherRequirement()
            : this(null)
        {
        }

        public GestureReachesOtherRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Gesture Reaches Other", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ReachesOther = BR.ReadBoolean();
            _AllowsFoes = BR.ReadBoolean();
            _OnGround = BR.ReadBoolean();
            _MaximumFeet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ReachesOther);
            BW.Write(_AllowsFoes);
            BW.Write(_OnGround);
            BW.Write(_MaximumFeet);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter GestureUser = Params.BattleContext.Self;
            bool HasOther = false;
            foreach (PlayerCharacter Target in Params.GestureContext.ListTarget)
            {
                if (!_AllowsFoes && IsFoe(GestureUser, Target))
                {
                    return false;
                }

                HasOther |= Target != GestureUser;
            }

            if (HasOther != _ReachesOther)
            {
                return false;
            }

            PlayerCharacter FirstTarget = Params.BattleContext.Opponent;
            if (_OnGround && (FirstTarget == null || !FirstTarget.Animation.LiesOnGround()))
            {
                return false;
            }

            return _MaximumFeet == 0 || (FirstTarget != null && CombatFrame.Distance(GestureUser, FirstTarget) <= OverworldEncounter.GetReachUnits(GestureUser, FirstTarget, _MaximumFeet));
        }

        // Outside of an encounter, nobody is.
        private static bool IsFoe(PlayerCharacter GestureUser, PlayerCharacter Target)
        {
            OverworldEncounter Encounter = GestureUser.Combat.CombatEncounter;
            return Encounter != null && Encounter.Fight.Relations.IsHostile(GestureUser, Target);
        }

        public override BaseSkillRequirement Copy()
        {
            GestureReachesOtherRequirement NewRequirement = new GestureReachesOtherRequirement(Params);
            NewRequirement._ReachesOther = _ReachesOther;
            NewRequirement._AllowsFoes = _AllowsFoes;
            NewRequirement._OnGround = _OnGround;
            NewRequirement._MaximumFeet = _MaximumFeet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            GestureReachesOtherRequirement CopyRequirement = (GestureReachesOtherRequirement)Copy;
            _ReachesOther = CopyRequirement._ReachesOther;
            _AllowsFoes = CopyRequirement._AllowsFoes;
            _OnGround = CopyRequirement._OnGround;
            _MaximumFeet = CopyRequirement._MaximumFeet;
        }

        #region Properties

        [Category("Targets")]
        [Description("True when there is another creature among the targets, false for the character itself or nobody.")]
        [DefaultValue(true)]
        public bool ReachesOther
        {
            get
            {
                return _ReachesOther;
            }
            set
            {
                _ReachesOther = value;
            }
        }

        [Category("Targets")]
        [Description("True to allow foes among the targets.")]
        [DefaultValue(false)]
        public bool AllowsFoes
        {
            get
            {
                return _AllowsFoes;
            }
            set
            {
                _AllowsFoes = value;
            }
        }

        [Category("Targets")]
        [Description("True when the first target has to lie on the ground.")]
        [DefaultValue(false)]
        public bool OnGround
        {
            get
            {
                return _OnGround;
            }
            set
            {
                _OnGround = value;
            }
        }

        [Category("Targets")]
        [Description("How close the first target has to be, in feet, such as 5. 0 for any distance.")]
        [DefaultValue(0)]
        public int MaximumFeet
        {
            get
            {
                return _MaximumFeet;
            }
            set
            {
                _MaximumFeet = value;
            }
        }

        #endregion
    }
}
