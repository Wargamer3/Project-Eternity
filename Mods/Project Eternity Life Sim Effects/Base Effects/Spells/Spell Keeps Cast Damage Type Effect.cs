using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the action gives while it lasts takes the type of damage of the last spell its user cast this turn, such as Fire, for Life Sim Strike Damage Of Lasting Spell. Runs
    // at the Spell Cast moment.
    public sealed class SpellKeepsCastDamageTypeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Keeps Cast Damage Type";

        private string _DefaultDamageType = "Force";

        public SpellKeepsCastDamageTypeEffect()
            : base(Name, false)
        {
        }

        public SpellKeepsCastDamageTypeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DefaultDamageType = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DefaultDamageType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.LastChoice = GetDamageType();
            return "Takes a type of damage";
        }

        private string GetDamageType()
        {
            CastRecord TurnCast = Params.BattleContext.Self.Combat.TurnCastRecord;
            if (TurnCast == null || TurnCast.ListDamageType.Count == 0)
            {
                return _DefaultDamageType;
            }

            return TurnCast.ListDamageType[0];
        }

        protected override BaseEffect DoCopy()
        {
            SpellKeepsCastDamageTypeEffect NewEffect = new SpellKeepsCastDamageTypeEffect(Params);
            NewEffect._DefaultDamageType = _DefaultDamageType;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellKeepsCastDamageTypeEffect CopyEffect = (SpellKeepsCastDamageTypeEffect)Copy;
            _DefaultDamageType = CopyEffect._DefaultDamageType;
        }

        #region Properties

        [Category("Damage")]
        [Description("The type when its user cast no spell that deals damage this turn.")]
        [DefaultValue("Force")]
        public string DefaultDamageType
        {
            get
            {
                return _DefaultDamageType;
            }

            set
            {
                _DefaultDamageType = value;
            }
        }

        #endregion
    }
}
