using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike is the first of the round, counted from the start of the last turn of the attacker, so that a reaction after its turn is not (RoundStrikes).
    public sealed class StrikeFirstOfRoundRequirement : LifeSimRequirement
    {
        public enum CountedStrikesKinds { AnyWeapon, ThisWeapon, AnyStrike }

        private CountedStrikesKinds _CountedStrikes = CountedStrikesKinds.AnyWeapon;

        public StrikeFirstOfRoundRequirement()
            : this(null)
        {
        }

        public StrikeFirstOfRoundRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike First Of Round", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CountedStrikes = (CountedStrikesKinds)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_CountedStrikes);
        }

        public override bool CanActivatePassive()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            if (_CountedStrikes == CountedStrikesKinds.AnyWeapon)
            {
                return Roll.IsFirstWeaponStrikeOfRound;
            }

            if (_CountedStrikes == CountedStrikesKinds.AnyStrike)
            {
                return Roll.IsFirstStrikeOfRound;
            }

            return Roll.IsFirstStrikeOfRoundWithWeapon;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeFirstOfRoundRequirement NewRequirement = new StrikeFirstOfRoundRequirement(Params);
            NewRequirement._CountedStrikes = _CountedStrikes;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeFirstOfRoundRequirement CopyRequirement = (StrikeFirstOfRoundRequirement)Copy;
            _CountedStrikes = CopyRequirement._CountedStrikes;
        }

        #region Properties

        [Category("Strike")]
        [Description("AnyWeapon for the first Strike with any weapon, unarmed attacks left out, ThisWeapon for the first with this one.")]
        [DefaultValue(CountedStrikesKinds.AnyWeapon)]
        public CountedStrikesKinds CountedStrikes
        {
            get
            {
                return _CountedStrikes;
            }
            set
            {
                _CountedStrikes = value;
            }
        }

        #endregion
    }
}
