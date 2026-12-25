using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character is better at the spells with a trait, as fire or illusion: their DC, their damage, or both. For Refresh Passive Bonuses.
    public sealed class PassiveSpellSpecialtyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Spell Specialty";

        private string _TraitPath = "";
        private int _DifficultyBonus = 0;
        private int _DamageBonus = 0;

        public PassiveSpellSpecialtyEffect()
            : base(Name, false)
        {
        }

        public PassiveSpellSpecialtyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPath = BR.ReadString();
            _DifficultyBonus = BR.ReadInt32();
            _DamageBonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPath);
            BW.Write(_DifficultyBonus);
            BW.Write(_DamageBonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.SpellSpecialties.Add(new SpellSpecialty(_TraitPath, _DifficultyBonus, _DamageBonus));
            return "Spell specialty";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSpellSpecialtyEffect NewEffect = new PassiveSpellSpecialtyEffect(Params);
            NewEffect._TraitPath = _TraitPath;
            NewEffect._DifficultyBonus = _DifficultyBonus;
            NewEffect._DamageBonus = _DamageBonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSpellSpecialtyEffect CopyEffect = (PassiveSpellSpecialtyEffect)Copy;
            _TraitPath = CopyEffect._TraitPath;
            _DifficultyBonus = CopyEffect._DifficultyBonus;
            _DamageBonus = CopyEffect._DamageBonus;
        }

        #region Properties

        [Category("Specialty")]
        [Description("Trait path of the spells under Life Sim/Traits, as fire.")]
        [DefaultValue("")]
        public string TraitPath
        {
            get
            {
                return _TraitPath;
            }

            set
            {
                _TraitPath = value;
            }
        }

        [Category("Specialty")]
        [Description("What the DC of those spells gains.")]
        [DefaultValue(0)]
        public int DifficultyBonus
        {
            get
            {
                return _DifficultyBonus;
            }

            set
            {
                _DifficultyBonus = value;
            }
        }

        [Category("Specialty")]
        [Description("What the damage of those spells gains, once for the whole spell.")]
        [DefaultValue(0)]
        public int DamageBonus
        {
            get
            {
                return _DamageBonus;
            }

            set
            {
                _DamageBonus = value;
            }
        }

        #endregion
    }
}
