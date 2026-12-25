using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike counts a weakness the target has to it alone, as one its attacker improvised against it: more damage, which a critical hit doesn't double. Runs at the Before
    // Strike Damage moment.
    public sealed class StrikeTriggersWeaknessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Triggers Weakness";

        private string _WeaknessName = "Strikes";
        private int _Amount = 2;
        private int _LevelsPerPoint = 2;

        public StrikeTriggersWeaknessEffect()
            : base(Name, false)
        {
        }

        public StrikeTriggersWeaknessEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WeaknessName = BR.ReadString();
            _Amount = BR.ReadInt32();
            _LevelsPerPoint = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_WeaknessName);
            BW.Write(_Amount);
            BW.Write(_LevelsPerPoint);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            int Amount = _Amount;
            if (_LevelsPerPoint > 0)
            {
                Amount += Params.BattleContext.Self.Level / _LevelsPerPoint;
            }

            Params.BattleContext.Roll.TriggerWeakness(_WeaknessName, Amount);
            return "Weakness " + Amount;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeTriggersWeaknessEffect NewEffect = new StrikeTriggersWeaknessEffect(Params);
            NewEffect._WeaknessName = _WeaknessName;
            NewEffect._Amount = _Amount;
            NewEffect._LevelsPerPoint = _LevelsPerPoint;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeTriggersWeaknessEffect CopyEffect = (StrikeTriggersWeaknessEffect)Copy;
            _WeaknessName = CopyEffect._WeaknessName;
            _Amount = CopyEffect._Amount;
            _LevelsPerPoint = CopyEffect._LevelsPerPoint;
        }

        #region Properties

        [Category("Weakness")]
        [Description("The name of the weakness, for the log. The weaknesses of one name count once.")]
        [DefaultValue("Strikes")]
        public string WeaknessName
        {
            get
            {
                return _WeaknessName;
            }

            set
            {
                _WeaknessName = value;
            }
        }

        [Category("Weakness")]
        [Description("The damage the weakness adds.")]
        [DefaultValue(2)]
        public int Amount
        {
            get
            {
                return _Amount;
            }

            set
            {
                _Amount = value;
            }
        }

        [Category("Weakness")]
        [Description("How many levels of the attacker add 1 to the amount. 0 when its level does not count.")]
        [DefaultValue(2)]
        public int LevelsPerPoint
        {
            get
            {
                return _LevelsPerPoint;
            }

            set
            {
                _LevelsPerPoint = value;
            }
        }

        #endregion
    }
}
