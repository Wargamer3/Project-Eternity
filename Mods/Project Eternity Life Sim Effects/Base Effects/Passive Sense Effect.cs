using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has a sense other than sight, as a scent or an awareness of spirits. A precise one tells where a creature is as clear sight does, an imprecise one the
    // space of a creature it doesn't see. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveSenseEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Sense";

        private int _RangeFeet = 30;
        private bool _IsPrecise = false;
        private string _NeededTraitPaths = "";
        private string _ExcludedTraitPaths = "";
        private string _ExcludedImmunities = "";
        private bool _NeedsGroundMovement = false;

        public PassiveSenseEffect()
            : base(Name, false)
        {
        }

        public PassiveSenseEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RangeFeet = BR.ReadInt32();
            _IsPrecise = BR.ReadBoolean();
            _NeededTraitPaths = BR.ReadString();
            _ExcludedTraitPaths = BR.ReadString();
            _ExcludedImmunities = BR.ReadString();
            _NeedsGroundMovement = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RangeFeet);
            BW.Write(_IsPrecise);
            BW.Write(_NeededTraitPaths);
            BW.Write(_ExcludedTraitPaths);
            BW.Write(_ExcludedImmunities);
            BW.Write(_NeedsGroundMovement);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListPassiveSense.Add(new ActiveSpellSense(_RangeFeet, _IsPrecise, _NeededTraitPaths, "", _ExcludedTraitPaths, _ExcludedImmunities, _NeedsGroundMovement, "", false));
            return "Senses " + _RangeFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSenseEffect NewEffect = new PassiveSenseEffect(Params);
            NewEffect._RangeFeet = _RangeFeet;
            NewEffect._IsPrecise = _IsPrecise;
            NewEffect._NeededTraitPaths = _NeededTraitPaths;
            NewEffect._ExcludedTraitPaths = _ExcludedTraitPaths;
            NewEffect._ExcludedImmunities = _ExcludedImmunities;
            NewEffect._NeedsGroundMovement = _NeedsGroundMovement;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSenseEffect CopyEffect = (PassiveSenseEffect)Copy;
            _RangeFeet = CopyEffect._RangeFeet;
            _IsPrecise = CopyEffect._IsPrecise;
            _NeededTraitPaths = CopyEffect._NeededTraitPaths;
            _ExcludedTraitPaths = CopyEffect._ExcludedTraitPaths;
            _ExcludedImmunities = CopyEffect._ExcludedImmunities;
            _NeedsGroundMovement = CopyEffect._NeedsGroundMovement;
        }

        #region Properties

        [Category("Sense")]
        [Description("How far the sense reaches, in feet.")]
        [DefaultValue(30)]
        public int RangeFeet
        {
            get
            {
                return _RangeFeet;
            }

            set
            {
                _RangeFeet = value;
            }
        }

        [Category("Sense")]
        [Description("The sense tells where a creature is as clear sight does.")]
        [DefaultValue(false)]
        public bool IsPrecise
        {
            get
            {
                return _IsPrecise;
            }

            set
            {
                _IsPrecise = value;
            }
        }

        [Category("Sense")]
        [Description("The traits, separated by |, one of which a creature needs to be sensed. Empty for any creature.")]
        [DefaultValue("")]
        public string NeededTraitPaths
        {
            get
            {
                return _NeededTraitPaths;
            }

            set
            {
                _NeededTraitPaths = value;
            }
        }

        [Category("Sense")]
        [Description("The traits, separated by |, that keep a creature from being sensed.")]
        [DefaultValue("")]
        public string ExcludedTraitPaths
        {
            get
            {
                return _ExcludedTraitPaths;
            }

            set
            {
                _ExcludedTraitPaths = value;
            }
        }

        [Category("Sense")]
        [Description("The immunities, separated by |, that keep a creature from being sensed, as Bleed for a sense of blood.")]
        [DefaultValue("")]
        public string ExcludedImmunities
        {
            get
            {
                return _ExcludedImmunities;
            }

            set
            {
                _ExcludedImmunities = value;
            }
        }

        [Category("Sense")]
        [Description("Only a creature on the ground that moved in its last turn is sensed, as by its vibrations.")]
        [DefaultValue(false)]
        public bool NeedsGroundMovement
        {
            get
            {
                return _NeedsGroundMovement;
            }

            set
            {
                _NeedsGroundMovement = value;
            }
        }

        #endregion
    }
}
