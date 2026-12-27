using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can't use some of the attacks of its body, as those of a tail it shed. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveLosesBodyAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Loses Body Attack";

        private string _AttackNames = "Tail";

        public PassiveLosesBodyAttackEffect()
            : base(Name, false)
        {
        }

        public PassiveLosesBodyAttackEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AttackNames = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AttackNames);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.UnarmedAttacks.LoseAttacks(_AttackNames);
            return "Without " + _AttackNames;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveLosesBodyAttackEffect NewEffect = new PassiveLosesBodyAttackEffect(Params);
            NewEffect._AttackNames = _AttackNames;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveLosesBodyAttackEffect CopyEffect = (PassiveLosesBodyAttackEffect)Copy;
            _AttackNames = CopyEffect._AttackNames;
        }

        #region Properties

        [Category("Passive")]
        [Description("The names of the attacks it can't use, separated by |.")]
        [DefaultValue("Tail")]
        public string AttackNames
        {
            get
            {
                return _AttackNames;
            }

            set
            {
                _AttackNames = value;
            }
        }

        #endregion
    }
}
