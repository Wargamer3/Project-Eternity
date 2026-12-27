using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the user of the spell names (Spell Names Creature) have a condition until the spell ends, as a foe that alone sees one that is invisible. Runs at the
    // Spell Cast moment.
    public sealed class SpellConditionOnNamedCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Condition On Named Creature";

        private string _ConditionName = "";
        private int _Value = 1;

        public SpellConditionOnNamedCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellConditionOnNamedCreatureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _Value = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_Value);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.HoldsConditions = true;
            Params.SpellCastContext.ListFollowUp.Add(new SpellNamedConditionFollowUp(_ConditionName, _Value));
            return _ConditionName + " on the named creature";
        }

        protected override BaseEffect DoCopy()
        {
            SpellConditionOnNamedCreatureEffect NewEffect = new SpellConditionOnNamedCreatureEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._Value = _Value;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellConditionOnNamedCreatureEffect CopyEffect = (SpellConditionOnNamedCreatureEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _Value = CopyEffect._Value;
        }

        #region Properties

        [Category("Spell")]
        [Description("The name of the condition, whose own rules apply.")]
        [DefaultValue("")]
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

        [Category("Spell")]
        [Description("The value of the condition.")]
        [DefaultValue(1)]
        public int Value
        {
            get
            {
                return _Value;
            }

            set
            {
                _Value = value;
            }
        }

        #endregion
    }
}
