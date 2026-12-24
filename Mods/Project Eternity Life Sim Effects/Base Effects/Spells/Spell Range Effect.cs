using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Sets the range of a spell whose range depends on how it is cast, such as the actions spent on heal. Added at the Spell Cast moment.
    public sealed class SpellRangeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Range";

        private int _RangeFeet = 30;
        private bool _UsesMeleeReach = false;

        public SpellRangeEffect()
            : base(Name, false)
        {
        }

        public SpellRangeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RangeFeet = BR.ReadInt32();
            _UsesMeleeReach = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RangeFeet);
            BW.Write(_UsesMeleeReach);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.RangeFeet = _RangeFeet;
            if (_UsesMeleeReach)
            {
                Params.SpellCastContext.RangeFeet = System.Convert.ToInt32(MeleeReach.GetFeet(Params.SpellCastContext.LastingSpell.SpellUser)) + _RangeFeet;
            }

            return Name;
        }

        protected override BaseEffect DoCopy()
        {
            SpellRangeEffect NewEffect = new SpellRangeEffect(Params);
            NewEffect._RangeFeet = _RangeFeet;
            NewEffect._UsesMeleeReach = _UsesMeleeReach;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRangeEffect CopyEffect = (SpellRangeEffect)Copy;
            _RangeFeet = CopyEffect._RangeFeet;
            _UsesMeleeReach = CopyEffect._UsesMeleeReach;
        }

        #region Properties

        [Category("Range")]
        [Description("Range of the spell, in feet, or what is added to the melee reach of the spell user, as a lunge.")]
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

        [Category("Range")]
        [Description("True when the range is the melee reach of the spell user instead, as a spike of force shaped from its weapon, with the feet above added to it.")]
        [DefaultValue(false)]
        public bool UsesMeleeReach
        {
            get
            {
                return _UsesMeleeReach;
            }
            set
            {
                _UsesMeleeReach = value;
            }
        }

        #endregion
    }
}
