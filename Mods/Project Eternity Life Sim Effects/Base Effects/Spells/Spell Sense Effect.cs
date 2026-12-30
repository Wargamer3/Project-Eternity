using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell gives the creatures it affects a sense other than sight, as tremorsense, a keen nose or the sense of heat.
    public sealed class SpellSenseEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Sense";

        private int _RangeFeet = 30;
        private bool _IsPrecise = false;
        private string _NeededTraitPaths = "";
        private string _NeededArmorGroups = "";
        private string _ExcludedTraitPaths = "";
        private bool _NeedsGroundMovement = false;

        public SpellSenseEffect()
            : base(Name, false)
        {
        }

        public SpellSenseEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RangeFeet = BR.ReadInt32();
            _IsPrecise = BR.ReadBoolean();
            _NeededTraitPaths = BR.ReadString();
            _NeededArmorGroups = BR.ReadString();
            _ExcludedTraitPaths = BR.ReadString();
            _NeedsGroundMovement = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RangeFeet);
            BW.Write(_IsPrecise);
            BW.Write(_NeededTraitPaths);
            BW.Write(_NeededArmorGroups);
            BW.Write(_ExcludedTraitPaths);
            BW.Write(_NeedsGroundMovement);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.LastingSpell.ListSense.Add(new ActiveSpellSense(_RangeFeet, _IsPrecise, _NeededTraitPaths, _NeededArmorGroups, _ExcludedTraitPaths, string.Empty, _NeedsGroundMovement, "", false));
            return "A sense out to " + _RangeFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSenseEffect NewEffect = new SpellSenseEffect(Params);
            NewEffect._RangeFeet = _RangeFeet;
            NewEffect._IsPrecise = _IsPrecise;
            NewEffect._NeededTraitPaths = _NeededTraitPaths;
            NewEffect._NeededArmorGroups = _NeededArmorGroups;
            NewEffect._ExcludedTraitPaths = _ExcludedTraitPaths;
            NewEffect._NeedsGroundMovement = _NeedsGroundMovement;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSenseEffect CopyEffect = (SpellSenseEffect)Copy;
            _RangeFeet = CopyEffect._RangeFeet;
            _IsPrecise = CopyEffect._IsPrecise;
            _NeededTraitPaths = CopyEffect._NeededTraitPaths;
            _NeededArmorGroups = CopyEffect._NeededArmorGroups;
            _ExcludedTraitPaths = CopyEffect._ExcludedTraitPaths;
            _NeedsGroundMovement = CopyEffect._NeedsGroundMovement;
        }

        #region Properties

        [Category("Sense")]
        [Description("How far it reaches, in feet.")]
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
        [Description("True for a sense as good as sight, which sees through what hides a creature. False for an imprecise one, which only finds the space of an undetected creature.")]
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

        [Category("Creature")]
        [Description("The paths of the creature traits, separated by |, one of which a creature needs to be sensed. Empty for any creature.")]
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

        [Category("Creature")]
        [Description("The groups of armor, separated by |, that also let a creature without the traits be sensed, as Chain|Plate.")]
        [DefaultValue("")]
        public string NeededArmorGroups
        {
            get
            {
                return _NeededArmorGroups;
            }
            set
            {
                _NeededArmorGroups = value;
            }
        }

        [Category("Creature")]
        [Description("The paths of the creature traits, separated by |, that keep a creature from being sensed.")]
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

        [Category("Creature")]
        [Description("True when only a creature on the ground that moved in its last turn is sensed, by the vibrations it makes.")]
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
