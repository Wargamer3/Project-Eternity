using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user takes the form of the companion that lives by its life: its AC, its attacks, its saves, its skills, its size and its Speed are those of the companion
    // while the spell lasts, and it can't cast spells. It can also merge with it: the companion goes away. Runs at the Spell Cast moment.
    public sealed class SpellTakesCompanionFormEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Takes Companion Form";

        private bool _MeldsWithCompanion = false;
        private bool _KeepsBest = false;

        public SpellTakesCompanionFormEffect()
            : base(Name, false)
        {
        }

        public SpellTakesCompanionFormEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MeldsWithCompanion = BR.ReadBoolean();
            _KeepsBest = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MeldsWithCompanion);
            BW.Write(_KeepsBest);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            CompanionForm.Take(LastingSpell, LastingSpell.SpellUser.Vitality.Sharer, _KeepsBest);
            if (_MeldsWithCompanion)
            {
                LastingSpell.Form.MergesCompanion = true;
                SpellCastContext.ListFollowUp.Add(new SpellCompanionMeldFollowUp());
            }

            return "Takes the form of the companion";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTakesCompanionFormEffect NewEffect = new SpellTakesCompanionFormEffect(Params);
            NewEffect._MeldsWithCompanion = _MeldsWithCompanion;
            NewEffect._KeepsBest = _KeepsBest;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTakesCompanionFormEffect CopyEffect = (SpellTakesCompanionFormEffect)Copy;
            _MeldsWithCompanion = CopyEffect._MeldsWithCompanion;
            _KeepsBest = CopyEffect._KeepsBest;
        }

        #region Properties

        [Category("Form")]
        [Description("The companion goes away: the two are one.")]
        [DefaultValue(false)]
        public bool MeldsWithCompanion
        {
            get
            {
                return _MeldsWithCompanion;
            }

            set
            {
                _MeldsWithCompanion = value;
            }
        }

        [Category("Form")]
        [Description("The spell user keeps its own statistic when it is higher than the companion's.")]
        [DefaultValue(false)]
        public bool KeepsBest
        {
            get
            {
                return _KeepsBest;
            }

            set
            {
                _KeepsBest = value;
            }
        }

        #endregion
    }
}
