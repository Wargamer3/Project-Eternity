using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While a creature has a condition the spell gave it, each other spell with a duration that comes to affect it deals it persistent damage: as many dice as the value of
    // the condition. Each time that damage hurts it, the spells on it last one round less. Runs at the Spell Cast moment, with the Spell Condition effects.
    public sealed class SpellPunishesSpellsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Punishes Spells";

        private string _ConditionName = "Spellwracked";
        private int _DiceFaces = 12;
        private string _DamageType = "Force";

        public SpellPunishesSpellsEffect()
            : base(Name, false)
        {
        }

        public SpellPunishesSpellsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _DiceFaces = BR.ReadInt32();
            _DamageType = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_DiceFaces);
            BW.Write(_DamageType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.Punishment = new SpellPunishment(_ConditionName, _DiceFaces, _DamageType);
            return "Punishes other spells";
        }

        protected override BaseEffect DoCopy()
        {
            SpellPunishesSpellsEffect NewEffect = new SpellPunishesSpellsEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._DamageType = _DamageType;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellPunishesSpellsEffect CopyEffect = (SpellPunishesSpellsEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _DiceFaces = CopyEffect._DiceFaces;
            _DamageType = CopyEffect._DamageType;
        }

        #region Properties

        [Category("Punishment")]
        [Description("The name of the condition.")]
        [DefaultValue("Spellwracked")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }

            set
            {
                _ConditionName = value;
            }
        }

        [Category("Punishment")]
        [Description("The faces of the dice.")]
        [DefaultValue(12)]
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

        [Category("Punishment")]
        [Description("The type of the damage.")]
        [DefaultValue("Force")]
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

        #endregion
    }
}
