using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the spell is cast, its user can't use an ability again for as many turns as the dice give, as the breath of a dragon, which Life Sim Character Ability Ready
    // checks. The dice are rolled as the spell is cast. Runs at the Spell Cast moment.
    public sealed class SpellRolledCooldownEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Rolled Cooldown";

        private string _CooldownKey = "";
        private int _DiceCount = 1;
        private int _DiceFaces = 4;

        public SpellRolledCooldownEffect()
            : base(Name, false)
        {
        }

        public SpellRolledCooldownEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CooldownKey = BR.ReadString();
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CooldownKey);
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListCooldown.Add(new AbilityCooldown(_CooldownKey, _DiceCount, _DiceFaces));

            return "Cooldown of " + _CooldownKey + " for " + _DiceCount + "d" + _DiceFaces + " rounds";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRolledCooldownEffect NewEffect = new SpellRolledCooldownEffect(Params);
            NewEffect._CooldownKey = _CooldownKey;
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRolledCooldownEffect CopyEffect = (SpellRolledCooldownEffect)Copy;
            _CooldownKey = CopyEffect._CooldownKey;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
        }

        #region Properties

        [Category("Cooldown")]
        [Description("Name of the ability, the same as in Life Sim Character Ability Ready.")]
        [DefaultValue("")]
        public string CooldownKey
        {
            get
            {
                return _CooldownKey;
            }
            set
            {
                _CooldownKey = value;
            }
        }

        [Category("Cooldown")]
        [Description("Dice rolled for the turns of its user before the ability is ready again.")]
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

        [Category("Cooldown")]
        [Description("Faces of each die.")]
        [DefaultValue(4)]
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
