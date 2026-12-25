using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On a result, the spell user has a bonus to the first of the rolls that comes, with or against each creature the cast reached, as a ward against its next attack. Runs at
    // the Spell Cast moment.
    public sealed class SpellNextRollModifierEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Next Roll Modifier";

        private string _Kind = "Status";
        private int _Value = 1;
        private string _Rolls = "AC";
        private string _When = "Always";
        private string _AlliesFeatPath = "";
        private int _AlliesWithinFeet = 30;

        public SpellNextRollModifierEffect()
            : base(Name, false)
        {
        }

        public SpellNextRollModifierEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Kind = BR.ReadString();
            _Value = BR.ReadInt32();
            _Rolls = BR.ReadString();
            _When = BR.ReadString();
            _AlliesFeatPath = BR.ReadString();
            _AlliesWithinFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Kind);
            BW.Write(_Value);
            BW.Write(_Rolls);
            BW.Write(_When);
            BW.Write(_AlliesFeatPath);
            BW.Write(_AlliesWithinFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            NextRollModifierFollowUp GivenBonus = new NextRollModifierFollowUp(new ActiveSpellModifier(_Kind, _Value, _Rolls), _When);
            if (_AlliesFeatPath.Length > 0 && Params.BattleContext.Self.HasFeat(_AlliesFeatPath))
            {
                GivenBonus.AlliesWithinFeet = _AlliesWithinFeet;
            }

            Params.SpellCastContext.ListFollowUp.Add(GivenBonus);
            return "+" + _Value + " " + _Rolls;
        }

        protected override BaseEffect DoCopy()
        {
            SpellNextRollModifierEffect NewEffect = new SpellNextRollModifierEffect(Params);
            NewEffect._Kind = _Kind;
            NewEffect._Value = _Value;
            NewEffect._Rolls = _Rolls;
            NewEffect._When = _When;
            NewEffect._AlliesFeatPath = _AlliesFeatPath;
            NewEffect._AlliesWithinFeet = _AlliesWithinFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellNextRollModifierEffect CopyEffect = (SpellNextRollModifierEffect)Copy;
            _Kind = CopyEffect._Kind;
            _Value = CopyEffect._Value;
            _Rolls = CopyEffect._Rolls;
            _When = CopyEffect._When;
            _AlliesFeatPath = CopyEffect._AlliesFeatPath;
            _AlliesWithinFeet = CopyEffect._AlliesWithinFeet;
        }

        #region Properties

        [Category("Bonus")]
        [Description("The kind of the bonus: Status or Circumstance.")]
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

        [Category("Bonus")]
        [Description("The bonus.")]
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

        [Category("Bonus")]
        [Description("The rolls it counts for, separated by commas: Attack, AC for an attack of the creature, Fortitude, Reflex, Will. The first of them uses it.")]
        [DefaultValue("AC")]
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

        [Category("Bonus")]
        [Description("The results that give it, separated by |, such as Success or Critical. Always for any.")]
        [DefaultValue("Always")]
        public string When
        {
            get
            {
                return _When;
            }

            set
            {
                _When = value;
            }
        }

        [Category("Allies")]
        [Description("Path of the feat with which the allies near the spell user have the bonus too. Empty for none.")]
        [DefaultValue("")]
        public string AlliesFeatPath
        {
            get
            {
                return _AlliesFeatPath;
            }

            set
            {
                _AlliesFeatPath = value;
            }
        }

        [Category("Allies")]
        [Description("How near the spell user its allies must be.")]
        [DefaultValue(30)]
        public int AlliesWithinFeet
        {
            get
            {
                return _AlliesWithinFeet;
            }

            set
            {
                _AlliesWithinFeet = value;
            }
        }

        #endregion
    }
}
