using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives the character an unarmed attack to strike with, such as the fist of a monk. Actions that need an unarmed attack read it from the character.
    public sealed class PassiveUnarmedAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Unarmed Attack";

        private string _AttackPath = "";
        private Weapon Attack;

        public PassiveUnarmedAttackEffect()
            : base(Name, false)
        {
        }

        public PassiveUnarmedAttackEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AttackPath = BR.ReadString();
            // Loaded here: the copies made to execute the effect then share one attack, which keeps its identity between two refreshes.
            if (_AttackPath.Length > 0)
            {
                Attack = new Weapon(_AttackPath, null);
                Attack.EnsureTraits();
            }
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AttackPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            if (Attack == null)
            {
                Attack = new Weapon(_AttackPath, null);
                Attack.EnsureTraits();
            }

            Params.BattleContext.Self.Combat.UnarmedAttack = Attack;

            return "Unarmed attack " + Attack.Name;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveUnarmedAttackEffect NewEffect = new PassiveUnarmedAttackEffect(Params);

            NewEffect._AttackPath = _AttackPath;
            NewEffect.Attack = Attack;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveUnarmedAttackEffect CopyEffect = (PassiveUnarmedAttackEffect)Copy;

            _AttackPath = CopyEffect._AttackPath;
            Attack = CopyEffect.Attack;
        }

        #region Properties

        [Category("Unarmed Attack")]
        [Description("Path to the unarmed attack under Life Sim/Weapons, without the file extension. Its traits give its damage type.")]
        [DefaultValue("")]
        public string AttackPath
        {
            get
            {
                return _AttackPath;
            }

            set
            {
                _AttackPath = value;
                Attack = null;
            }
        }

        #endregion
    }
}
