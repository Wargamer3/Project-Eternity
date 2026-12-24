using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell has its user make a maneuver against each creature it targets, or each creature its Strikes hit. None raises the multiple attack penalty of the others. Runs
    // at the Spell Cast moment.
    public sealed class SpellManeuverEffect : LifeSimEffect
    {
        public enum Maneuvers : byte { Trip, Shove, Disarm, Grab, PushBack, Flatten, Grapple, DisarmAttacker }

        public const string Name = "Life Sim Spell Maneuver";

        private Maneuvers _Maneuver = Maneuvers.Trip;
        private string _WeaponTraitPath = "";
        private string _FlankingTraitPath = "";
        private bool _ReplacesOthers = false;

        public SpellManeuverEffect()
            : base(Name, false)
        {
        }

        public SpellManeuverEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Maneuver = (Maneuvers)BR.ReadByte();
            _WeaponTraitPath = BR.ReadString();
            _FlankingTraitPath = BR.ReadString();
            _ReplacesOthers = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Maneuver);
            BW.Write(_WeaponTraitPath);
            BW.Write(_FlankingTraitPath);
            BW.Write(_ReplacesOthers);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            if (_ReplacesOthers)
            {
                Params.SpellCastContext.ListManeuver.Clear();
            }

            Params.SpellCastContext.ListManeuver.Add(CreateManeuver(Params.SpellCastContext.LastingSpell.SourceCastableSpell.FollowedStrike));
            return _Maneuver.ToString();
        }

        private EncounterManeuver CreateManeuver(StrikeContext FollowedStrike)
        {
            switch (_Maneuver)
            {
                case Maneuvers.Shove:
                    return new DisplacementManeuver(true, _WeaponTraitPath);

                case Maneuvers.Disarm:
                    return new StruckDisarmManeuver(FollowedStrike);

                case Maneuvers.Grab:
                    return new StruckGrabManeuver(FollowedStrike, _WeaponTraitPath);

                case Maneuvers.PushBack:
                    return new StruckPushManeuver(FollowedStrike, false);

                case Maneuvers.Flatten:
                    return new StruckPushManeuver(FollowedStrike, true);

                case Maneuvers.Grapple:
                    return new GrappleManeuver(_WeaponTraitPath, EncounterGrappleEffect.SuccessDamageModes.None);

                case Maneuvers.DisarmAttacker:
                    return new AttackerDisarmManeuver(_WeaponTraitPath, Params.SpellCastContext.Trigger);

                default:
                    return new TripManeuver(_WeaponTraitPath, _FlankingTraitPath);
            }
        }

        protected override BaseEffect DoCopy()
        {
            SpellManeuverEffect NewEffect = new SpellManeuverEffect(Params);
            NewEffect._Maneuver = _Maneuver;
            NewEffect._WeaponTraitPath = _WeaponTraitPath;
            NewEffect._FlankingTraitPath = _FlankingTraitPath;
            NewEffect._ReplacesOthers = _ReplacesOthers;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellManeuverEffect CopyEffect = (SpellManeuverEffect)Copy;
            _Maneuver = CopyEffect._Maneuver;
            _WeaponTraitPath = CopyEffect._WeaponTraitPath;
            _FlankingTraitPath = CopyEffect._FlankingTraitPath;
            _ReplacesOthers = CopyEffect._ReplacesOthers;
        }

        #region Properties

        [Category("Maneuver")]
        [Description("What its user does to the creature. Disarm follows a Strike that hit it, Grab needs no check, PushBack is a Shove that succeeds, Flatten rolls Athletics to Shove then Trip it, and DisarmAttacker takes the weapon of the Strike it reacts to.")]
        [DefaultValue(Maneuvers.Trip)]
        public Maneuvers Maneuver
        {
            get
            {
                return _Maneuver;
            }
            set
            {
                _Maneuver = value;
            }
        }

        [Category("Maneuver")]
        [Description("The weapon trait that lets a weapon make the maneuver, relative to Life Sim/Traits.")]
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

        [Category("Maneuver")]
        [Description("The weapon trait that lets a weapon Trip a creature it flanks, relative to Life Sim/Traits.")]
        [DefaultValue("")]
        public string FlankingTraitPath
        {
            get
            {
                return _FlankingTraitPath;
            }
            set
            {
                _FlankingTraitPath = value;
            }
        }

        [Category("Maneuver")]
        [Description("The maneuver takes the place of those the action already makes, as a better one a feature gives.")]
        [DefaultValue(false)]
        public bool ReplacesOthers
        {
            get
            {
                return _ReplacesOthers;
            }
            set
            {
                _ReplacesOthers = value;
            }
        }

        #endregion
    }
}
