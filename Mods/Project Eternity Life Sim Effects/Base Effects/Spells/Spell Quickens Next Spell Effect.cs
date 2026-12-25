using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The next spell of its user costs fewer actions, when it is a cantrip or its rank is that far below its highest spell slot, and when it is the next thing it does. Added at
    // the Spell Cast moment of an action.
    public sealed class SpellQuickensNextSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Quickens Next Spell";

        private int _Actions = 1;
        private int _RanksBelowHighest = 2;

        public SpellQuickensNextSpellEffect()
            : base(Name, false)
        {
        }

        public SpellQuickensNextSpellEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Actions = BR.ReadInt32();
            _RanksBelowHighest = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Actions);
            BW.Write(_RanksBelowHighest);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.NextSpellQuickening = new SpellQuickening(_Actions, _RanksBelowHighest);
            return "Quickens the next spell";
        }

        protected override BaseEffect DoCopy()
        {
            SpellQuickensNextSpellEffect NewEffect = new SpellQuickensNextSpellEffect(Params);
            NewEffect._Actions = _Actions;
            NewEffect._RanksBelowHighest = _RanksBelowHighest;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellQuickensNextSpellEffect CopyEffect = (SpellQuickensNextSpellEffect)Copy;
            _Actions = CopyEffect._Actions;
            _RanksBelowHighest = CopyEffect._RanksBelowHighest;
        }

        #region Properties

        [Category("Action")]
        [Description("How many fewer actions the spell costs, for one at least.")]
        [DefaultValue(1)]
        public int Actions
        {
            get
            {
                return _Actions;
            }

            set
            {
                _Actions = value;
            }
        }

        [Category("Action")]
        [Description("How many ranks below the highest spell slot the spell is at least. A cantrip always fits.")]
        [DefaultValue(2)]
        public int RanksBelowHighest
        {
            get
            {
                return _RanksBelowHighest;
            }

            set
            {
                _RanksBelowHighest = value;
            }
        }

        #endregion
    }
}
