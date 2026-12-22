using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The barrier of the spell stands only on some kinds of ground, or is dug into it, as a trench in soft earth. Added after the Spell Barrier effect.
    public sealed class SpellBarrierGroundEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Barrier Ground";

        private string _AllowedGround = "Grass|Dirt";
        private bool _IsDug = false;

        public SpellBarrierGroundEffect()
            : base(Name, false)
        {
        }

        public SpellBarrierGroundEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AllowedGround = BR.ReadString();
            _IsDug = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AllowedGround);
            BW.Write(_IsDug);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Barrier.AllowedGround = _AllowedGround;
            Params.SpellCastContext.Barrier.IsDug = _IsDug;
            return "Barrier ground";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBarrierGroundEffect NewEffect = new SpellBarrierGroundEffect(Params);

            NewEffect._AllowedGround = _AllowedGround;
            NewEffect._IsDug = _IsDug;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBarrierGroundEffect CopyEffect = (SpellBarrierGroundEffect)Copy;

            _AllowedGround = CopyEffect._AllowedGround;
            _IsDug = CopyEffect._IsDug;
        }

        #region Properties

        [Category("Barrier")]
        [Description("The kinds of ground the barrier can stand on, separated by |: Grass, Dirt, Rock, Snow or Water. Empty for any.")]
        [DefaultValue("Grass|Dirt")]
        public string AllowedGround
        {
            get
            {
                return _AllowedGround;
            }
            set
            {
                _AllowedGround = value;
            }
        }

        [Category("Barrier")]
        [Description("The barrier is dug into the ground instead of standing on it, as a trench as wide as the barrier is thick.")]
        [DefaultValue(false)]
        public bool IsDug
        {
            get
            {
                return _IsDug;
            }
            set
            {
                _IsDug = value;
            }
        }

        #endregion
    }
}
