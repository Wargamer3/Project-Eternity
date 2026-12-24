using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The movement another creature forces on the character goes on for a few feet only, or not at all when it was short. Runs at the Would Be Moved moment.
    public sealed class ShortensForcedMovementEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Shortens Forced Movement";

        private int _LongFeet = 20;
        private int _LeftFeet = 5;

        public ShortensForcedMovementEffect()
            : base(Name, false)
        {
        }

        public ShortensForcedMovementEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LongFeet = BR.ReadInt32();
            _LeftFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LongFeet);
            BW.Write(_LeftFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ForcedMovement TriggeringMovement = Params.SpellCastContext.Trigger.ForcedMovement;
            TriggeringMovement.AllowedFeet = 0f;
            if (TriggeringMovement.DistanceFeet >= _LongFeet)
            {
                TriggeringMovement.AllowedFeet = _LeftFeet;
            }

            return "Anchored";
        }

        // The AI holds its ground against its enemies only.
        public override bool PreviewForAI()
        {
            return Params.BattleContext.Fight.Relations.IsEnemy(Params.BattleContext.Self, Params.SpellCastContext.Trigger.ForcedMovement.Mover);
        }

        protected override BaseEffect DoCopy()
        {
            ShortensForcedMovementEffect NewEffect = new ShortensForcedMovementEffect(Params);
            NewEffect._LongFeet = _LongFeet;
            NewEffect._LeftFeet = _LeftFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ShortensForcedMovementEffect CopyEffect = (ShortensForcedMovementEffect)Copy;
            _LongFeet = CopyEffect._LongFeet;
            _LeftFeet = CopyEffect._LeftFeet;
        }

        #region Properties

        [Category("Movement")]
        [Description("From this distance on, the movement is shortened instead of prevented.")]
        [DefaultValue(20)]
        public int LongFeet
        {
            get
            {
                return _LongFeet;
            }
            set
            {
                _LongFeet = value;
            }
        }

        [Category("Movement")]
        [Description("The feet a long movement still moves the character.")]
        [DefaultValue(5)]
        public int LeftFeet
        {
            get
            {
                return _LeftFeet;
            }
            set
            {
                _LeftFeet = value;
            }
        }

        #endregion
    }
}
