using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects get a circumstance bonus to AC and saves against the effects with a trait while it lasts, as wind that muffles sounds.
    public sealed class SpellCircumstanceDefenseEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Circumstance Defense";

        private string _TraitPath = "";
        private int _Bonus = 2;

        public SpellCircumstanceDefenseEffect()
            : base(Name, false)
        {
        }

        public SpellCircumstanceDefenseEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPath = BR.ReadString();
            _Bonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPath);
            BW.Write(_Bonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.ListCircumstanceDefense.Add(new ActiveSpellSaveModifier(_TraitPath, _Bonus));
            return "Defense " + _Bonus + " against " + _TraitPath;
        }

        protected override BaseEffect DoCopy()
        {
            SpellCircumstanceDefenseEffect NewEffect = new SpellCircumstanceDefenseEffect(Params);

            NewEffect._TraitPath = _TraitPath;
            NewEffect._Bonus = _Bonus;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCircumstanceDefenseEffect CopyEffect = (SpellCircumstanceDefenseEffect)Copy;

            _TraitPath = CopyEffect._TraitPath;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Defense")]
        [Description("Path of the trait under Life Sim/Traits, without the extension.")]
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

        [Category("Defense")]
        [Description("The circumstance bonus to AC and saves.")]
        [DefaultValue(2)]
        public int Bonus
        {
            get
            {
                return _Bonus;
            }
            set
            {
                _Bonus = value;
            }
        }

        #endregion
    }
}
