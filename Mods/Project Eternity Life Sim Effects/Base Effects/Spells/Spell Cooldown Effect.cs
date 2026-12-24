using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the spell is cast, its user can't use an ability again for a time, which Life Sim Character Ability Ready checks. Runs at the Spell Cast moment.
    public sealed class SpellCooldownEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Cooldown";

        private string _CooldownKey = "";
        private int _Rounds = 0;
        private float _Hours = 0f;

        public SpellCooldownEffect()
            : base(Name, false)
        {
        }

        public SpellCooldownEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CooldownKey = BR.ReadString();
            _Rounds = BR.ReadInt32();
            _Hours = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CooldownKey);
            BW.Write(_Rounds);
            BW.Write(_Hours);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListCooldown.Add(new AbilityCooldown(_CooldownKey, _Rounds, _Hours));

            return "Cooldown of " + _CooldownKey;
        }

        protected override BaseEffect DoCopy()
        {
            SpellCooldownEffect NewEffect = new SpellCooldownEffect(Params);
            NewEffect._CooldownKey = _CooldownKey;
            NewEffect._Rounds = _Rounds;
            NewEffect._Hours = _Hours;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCooldownEffect CopyEffect = (SpellCooldownEffect)Copy;
            _CooldownKey = CopyEffect._CooldownKey;
            _Rounds = CopyEffect._Rounds;
            _Hours = CopyEffect._Hours;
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
        [Description("Turns of its user before the ability is ready again in the same fight.")]
        [DefaultValue(0)]
        public int Rounds
        {
            get
            {
                return _Rounds;
            }
            set
            {
                _Rounds = value;
            }
        }

        [Category("Cooldown")]
        [Description("Hours of the world before the ability is ready again.")]
        [DefaultValue(0f)]
        public float Hours
        {
            get
            {
                return _Hours;
            }
            set
            {
                _Hours = value;
            }
        }

        #endregion
    }
}
