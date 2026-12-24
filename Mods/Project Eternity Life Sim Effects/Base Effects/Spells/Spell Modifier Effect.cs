using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives each creature the spell affects a typed bonus, or a penalty when negative, to rolls for its duration, such as +1 status to attack rolls.
    public sealed class SpellModifierEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Modifier";

        private string _Kind = "Status";
        private int _Value = 0;
        private int _ValuePerHeighten = 0;
        private string _Rolls = "";

        public SpellModifierEffect()
            : base(Name, false)
        {
        }

        public SpellModifierEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Kind = BR.ReadString();
            _Value = BR.ReadInt32();
            _ValuePerHeighten = BR.ReadInt32();
            _Rolls = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Kind);
            BW.Write(_Value);
            BW.Write(_ValuePerHeighten);
            BW.Write(_Rolls);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int ModifierValue = _Value + _ValuePerHeighten * SpellCastContext.HeightenSteps;
            SpellCastContext.LastingSpell.ListModifier.Add(new ActiveSpellModifier(_Kind, ModifierValue, _Rolls));
            return _Kind + " " + ModifierValue + " to " + _Rolls;
        }

        protected override BaseEffect DoCopy()
        {
            SpellModifierEffect NewEffect = new SpellModifierEffect(Params);
            NewEffect._Kind = _Kind;
            NewEffect._Value = _Value;
            NewEffect._ValuePerHeighten = _ValuePerHeighten;
            NewEffect._Rolls = _Rolls;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellModifierEffect CopyEffect = (SpellModifierEffect)Copy;
            _Kind = CopyEffect._Kind;
            _Value = CopyEffect._Value;
            _ValuePerHeighten = CopyEffect._ValuePerHeighten;
            _Rolls = CopyEffect._Rolls;
        }

        #region Properties

        [Category("Modifier")]
        [Description("Status, Circumstance or Item, or Untyped for Healing Received, Hardness, and penalties to AC and saves. Only the best bonus and the worst penalty of a kind apply to a roll.")]
        [DefaultValue("Status")]
        public string Kind
        {
            get
            {
                return _Kind;
            }
            set
            {
                _Kind = value;
            }
        }

        [Category("Modifier")]
        [Description("The bonus, or the penalty when negative. In feet for Speed.")]
        [DefaultValue(0)]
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

        [Category("Modifier")]
        [Description("Added to the value for each heightening step of the spell.")]
        [DefaultValue(0)]
        public int ValuePerHeighten
        {
            get
            {
                return _ValuePerHeighten;
            }
            set
            {
                _ValuePerHeighten = value;
            }
        }

        [Category("Modifier")]
        [Description("The rolls it changes, separated by commas: Attack, Damage, AC, Fortitude, Reflex, Will, Speed, Perception, Skill or a skill, "
            + "Jump (High Jump and Long Jump, a penalty only), Athletics DC (against maneuvers), Shove DC, Trip DC, Disarm DC, Grapple DC, "
            + "Initiative, Healing Received, Hardness, Physical Ranged AC (AC against ranged attacks that deal physical damage, a Circumstance bonus only), "
            + "Ranged Cover (cover against every ranged attack, a Circumstance bonus only).")]
        [DefaultValue("")]
        public string Rolls
        {
            get
            {
                return _Rolls;
            }
            set
            {
                _Rolls = value;
            }
        }

        #endregion
    }
}
