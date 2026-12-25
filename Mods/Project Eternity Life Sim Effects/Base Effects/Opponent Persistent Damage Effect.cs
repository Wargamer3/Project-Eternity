using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The other creature of the moment takes persistent damage from the character, as one that three arrows pierced.
    public sealed class OpponentPersistentDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Opponent Persistent Damage";

        private string _DamageType = "Bleed";
        private int _DiceCount = 1;
        private int _DiceFaces = 6;

        public OpponentPersistentDamageEffect()
            : base(Name, false)
        {
        }

        public OpponentPersistentDamageEffect(LifeSimCharacterParams Params)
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
            return Params.BattleContext.Opponent.CurrentHP > 0;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Target = Params.BattleContext.Opponent;
            DamagePacket PersistentDamage = new DamagePacket();
            PersistentDamage.Type = _DamageType;
            PersistentDamage.Count = _DiceCount;
            PersistentDamage.Faces = _DiceFaces;
            PersistentDamage.When = "Persistent";
            if (LifeSimCombatOperations.AddPersistentDamage(Target, PersistentDamage, Params.BattleContext.Self))
            {
                Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" takes ").AddNumber(_DiceCount + "d" + _DiceFaces).AddText(" persistent damage."));
            }

            return "Persistent " + _DamageType + " damage";
        }

        protected override BaseEffect DoCopy()
        {
            OpponentPersistentDamageEffect NewEffect = new OpponentPersistentDamageEffect(Params);
            NewEffect._DamageType = _DamageType;
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            OpponentPersistentDamageEffect CopyEffect = (OpponentPersistentDamageEffect)Copy;
            _DamageType = CopyEffect._DamageType;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
        }

        #region Properties

        [Category("Damage")]
        [Description("The type of the damage.")]
        [DefaultValue("Bleed")]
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
        [Description("How many dice it deals each turn.")]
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
        [Description("The faces of the dice.")]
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
