using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell teleports its user or its target to a space the spell user chooses and sees within range, or swaps its user and its target. A later one replaces it, such as a heightened rank. Added at the Spell Cast moment.
    public sealed class SpellTeleportEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Teleport";

        private SpellTeleport.Movers _Mover = SpellTeleport.Movers.SpellUser;
        private int _RangeFeet = 0;
        private int _RangeFeetPerHeighten = 0;
        private bool _UsesLandSpeed = false;

        public SpellTeleportEffect()
            : base(Name, false)
        {
        }

        public SpellTeleportEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Mover = (SpellTeleport.Movers)BR.ReadByte();
            _RangeFeet = BR.ReadInt32();
            _RangeFeetPerHeighten = BR.ReadInt32();
            _UsesLandSpeed = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Mover);
            BW.Write(_RangeFeet);
            BW.Write(_RangeFeetPerHeighten);
            BW.Write(_UsesLandSpeed);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellTeleport Teleport = Params.SpellCastContext.Teleport;
            Teleport.Mover = _Mover;
            Teleport.RangeFeet = 0;
            if (_RangeFeet > 0)
            {
                Teleport.RangeFeet = _RangeFeet + _RangeFeetPerHeighten * Params.SpellCastContext.HeightenSteps;
            }

            Teleport.UsesLandSpeed = _UsesLandSpeed;
            return "Teleport";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTeleportEffect NewEffect = new SpellTeleportEffect(Params);
            NewEffect._Mover = _Mover;
            NewEffect._RangeFeet = _RangeFeet;
            NewEffect._RangeFeetPerHeighten = _RangeFeetPerHeighten;
            NewEffect._UsesLandSpeed = _UsesLandSpeed;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTeleportEffect CopyEffect = (SpellTeleportEffect)Copy;
            _Mover = CopyEffect._Mover;
            _RangeFeet = CopyEffect._RangeFeet;
            _RangeFeetPerHeighten = CopyEffect._RangeFeetPerHeighten;
            _UsesLandSpeed = CopyEffect._UsesLandSpeed;
        }

        #region Properties

        [Category("Teleport")]
        [Description("Who teleports: SpellUser, Target, or Swap for the spell user and its target trading places.")]
        [DefaultValue(SpellTeleport.Movers.SpellUser)]
        public SpellTeleport.Movers Mover
        {
            get
            {
                return _Mover;
            }
            set
            {
                _Mover = value;
            }
        }

        [Category("Teleport")]
        [Description("Farthest the destination can be from the spell user. 0 for the spell's range.")]
        [DefaultValue(0)]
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

        [Category("Teleport")]
        [Description("Range added for each heightening step.")]
        [DefaultValue(0)]
        public int RangeFeetPerHeighten
        {
            get
            {
                return _RangeFeetPerHeighten;
            }
            set
            {
                _RangeFeetPerHeighten = value;
            }
        }

        [Category("Teleport")]
        [Description("The range is the land Speed of the spell user instead.")]
        [DefaultValue(false)]
        public bool UsesLandSpeed
        {
            get
            {
                return _UsesLandSpeed;
            }
            set
            {
                _UsesLandSpeed = value;
            }
        }

        #endregion
    }
}
