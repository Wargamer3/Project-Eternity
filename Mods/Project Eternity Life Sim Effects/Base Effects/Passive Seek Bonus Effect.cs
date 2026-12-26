using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has a circumstance bonus to Seek the creatures near it.
    public sealed class PassiveSeekBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Seek Bonus";

        private int _Bonus = 2;
        private int _DistanceFeet = 30;
        private bool _NeedsHearing = false;

        public PassiveSeekBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveSeekBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Bonus = BR.ReadInt32();
            _DistanceFeet = BR.ReadInt32();
            _NeedsHearing = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Bonus);
            BW.Write(_DistanceFeet);
            BW.Write(_NeedsHearing);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListSeekBonus.Add(new SeekBonus(_Bonus, _DistanceFeet, _NeedsHearing));
            return "+" + _Bonus + " to Seek within " + _DistanceFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSeekBonusEffect NewEffect = new PassiveSeekBonusEffect(Params);
            NewEffect._Bonus = _Bonus;
            NewEffect._DistanceFeet = _DistanceFeet;
            NewEffect._NeedsHearing = _NeedsHearing;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSeekBonusEffect CopyEffect = (PassiveSeekBonusEffect)Copy;
            _Bonus = CopyEffect._Bonus;
            _DistanceFeet = CopyEffect._DistanceFeet;
            _NeedsHearing = CopyEffect._NeedsHearing;
        }

        #region Properties

        [Category("Seek")]
        [Description("The bonus.")]
        [DefaultValue(2)]
        public int Bonus
        {
            get
            {
                return _Bonus;
            }

            set
            {
                _Bonus = value;
            }
        }

        [Category("Seek")]
        [Description("How near the creatures are, in feet.")]
        [DefaultValue(30)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }

            set
            {
                _DistanceFeet = value;
            }
        }

        [Category("Seek")]
        [Description("The bonus comes from its ears: it is lost while the character is deafened.")]
        [DefaultValue(false)]
        public bool NeedsHearing
        {
            get
            {
                return _NeedsHearing;
            }

            set
            {
                _NeedsHearing = value;
            }
        }

        #endregion
    }
}
