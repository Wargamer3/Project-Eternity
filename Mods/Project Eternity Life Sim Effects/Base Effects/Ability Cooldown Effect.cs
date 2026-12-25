using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can't use the ability again for a while, as one it can use once per hour. The Life Sim Character Ability Ready requirement reads it.
    public sealed class AbilityCooldownEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Ability Cooldown";

        private string _CooldownKey = "";
        private int _Rounds = 600;
        private float _Hours = 1f;

        public AbilityCooldownEffect()
            : base(Name, false)
        {
        }

        public AbilityCooldownEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.StartAbilityCooldown(_CooldownKey, _Rounds, _Hours);

            return "Cooldown of " + _CooldownKey;
        }

        // What the ability does decides whether the AI uses it, not the wait that follows.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            AbilityCooldownEffect NewEffect = new AbilityCooldownEffect(Params);

            NewEffect._CooldownKey = _CooldownKey;
            NewEffect._Rounds = _Rounds;
            NewEffect._Hours = _Hours;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            AbilityCooldownEffect CopyEffect = (AbilityCooldownEffect)Copy;

            _CooldownKey = CopyEffect._CooldownKey;
            _Rounds = CopyEffect._Rounds;
            _Hours = CopyEffect._Hours;
        }

        #region Properties

        [Category("Cooldown")]
        [Description("The key of the ability, the same as in the requirement that waits for it.")]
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
        [Description("How many rounds of the fight it lasts.")]
        [DefaultValue(600)]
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
        [Description("How many hours it lasts outside of the fight.")]
        [DefaultValue(1f)]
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
