using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The maneuvers of the character, as Grapple, Shove or Trip, suffer less from the attacks it already made this turn, whatever weapon it makes them with. The lowest
    // penalty counts. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveManeuverAttackPenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Maneuver Attack Penalty";

        private int _SecondAttackPenalty = 4;
        private int _LaterAttackPenalty = 8;
        private string _WeaponTraitPath = "";

        public PassiveManeuverAttackPenaltyEffect()
            : base(Name, false)
        {
        }

        public PassiveManeuverAttackPenaltyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SecondAttackPenalty = BR.ReadInt32();
            _LaterAttackPenalty = BR.ReadInt32();
            _WeaponTraitPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SecondAttackPenalty);
            BW.Write(_LaterAttackPenalty);
            BW.Write(_WeaponTraitPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListManeuverAttackPenalty.Add(new ManeuverAttackPenalty(_SecondAttackPenalty, _LaterAttackPenalty, _WeaponTraitPath));
            return "Maneuvers at -" + _SecondAttackPenalty + " and -" + _LaterAttackPenalty;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveManeuverAttackPenaltyEffect NewEffect = new PassiveManeuverAttackPenaltyEffect(Params);
            NewEffect._SecondAttackPenalty = _SecondAttackPenalty;
            NewEffect._LaterAttackPenalty = _LaterAttackPenalty;
            NewEffect._WeaponTraitPath = _WeaponTraitPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveManeuverAttackPenaltyEffect CopyEffect = (PassiveManeuverAttackPenaltyEffect)Copy;
            _SecondAttackPenalty = CopyEffect._SecondAttackPenalty;
            _LaterAttackPenalty = CopyEffect._LaterAttackPenalty;
            _WeaponTraitPath = CopyEffect._WeaponTraitPath;
        }

        #region Properties

        [Category("Attack")]
        [Description("The penalty when it is the second attack of the turn.")]
        [DefaultValue(4)]
        public int SecondAttackPenalty
        {
            get
            {
                return _SecondAttackPenalty;
            }

            set
            {
                _SecondAttackPenalty = value;
            }
        }

        [Category("Attack")]
        [Description("The penalty when it is a later one.")]
        [DefaultValue(8)]
        public int LaterAttackPenalty
        {
            get
            {
                return _LaterAttackPenalty;
            }

            set
            {
                _LaterAttackPenalty = value;
            }
        }

        [Category("Attack")]
        [Description("The trait the weapon or the hand it uses must have, by its path under Life Sim/Traits, as Agile. Empty for any.")]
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

        #endregion
    }
}
