using System.IO;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The opponent of the character takes damage at once, as from a painful fall.
    public sealed class OpponentTakesDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Opponent Takes Damage";

        private string _DamageType = "Bludgeoning";
        private int _DiceCount = 1;
        private int _DiceFaces = 6;

        public OpponentTakesDamageEffect()
            : base(Name, false)
        {
        }

        public OpponentTakesDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter HurtCreature = Params.BattleContext.Opponent;
            int Damage = 0;
            for (int D = 0; D < _DiceCount; D++)
            {
                Damage += RandomHelper.Next(_DiceFaces) + 1;
            }

            LifeSimCombatOperations.ApplyDamage(HurtCreature, _DamageType, Damage);
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(HurtCreature).AddText(" takes ").AddNumber(Damage).AddText(" " + _DamageType.ToLowerInvariant() + " damage."));
            return Damage + " damage";
        }

        protected override BaseEffect DoCopy()
        {
            OpponentTakesDamageEffect NewEffect = new OpponentTakesDamageEffect(Params);
            NewEffect._DamageType = _DamageType;
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            OpponentTakesDamageEffect CopyEffect = (OpponentTakesDamageEffect)Copy;
            _DamageType = CopyEffect._DamageType;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
        }

        #region Properties

        [Category("Damage")]
        [Description("The type of the damage.")]
        [DefaultValue("Bludgeoning")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }
            set
            {
                _DamageType = value;
            }
        }

        [Category("Damage")]
        [Description("How many dice.")]
        [DefaultValue(1)]
        public int DiceCount
        {
            get
            {
                return _DiceCount;
            }
            set
            {
                _DiceCount = value;
            }
        }

        [Category("Damage")]
        [Description("How many faces they have.")]
        [DefaultValue(6)]
        public int DiceFaces
        {
            get
            {
                return _DiceFaces;
            }
            set
            {
                _DiceFaces = value;
            }
        }

        #endregion
    }
}
