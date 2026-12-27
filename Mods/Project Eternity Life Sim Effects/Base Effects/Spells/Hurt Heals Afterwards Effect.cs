using System.IO;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature regains Hit Points right after the hurt that brought the moment about, as from the flames that kept it standing. Runs at the Would Be Reduced To Zero Hit Points
    // moment, with Hurt Leaves Hit Points.
    public sealed class HurtHealsAfterwardsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Hurt Heals Afterwards";

        private int _DiceCount = 1;
        private int _DiceFaces = 8;
        private int _DiceCountPerHeighten = 0;
        private bool _AddsAbsorbedDamage = false;

        public HurtHealsAfterwardsEffect()
            : base(Name, false)
        {
        }

        public HurtHealsAfterwardsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _DiceCountPerHeighten = BR.ReadInt32();
            _AddsAbsorbedDamage = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_DiceCountPerHeighten);
            BW.Write(_AddsAbsorbedDamage);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int Amount = 0;
            int RolledDice = _DiceCount + _DiceCountPerHeighten * SpellCastContext.HeightenSteps;
            for (int D = 0; D < RolledDice; D++)
            {
                Amount += RandomHelper.Next(_DiceFaces) + 1;
            }

            HealingSource Source = new HealingSource(SpellCastContext.LastingSpell, SpellCastContext.CastSpell.ListTraitsRelativePath, SpellCastContext.DifficultyClass);
            SpellCastContext.Trigger.Hurt.ListHealing.Add(new HurtHealing(Amount, _AddsAbsorbedDamage, Source));
            return "Healing after the hurt";
        }

        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            HurtHealsAfterwardsEffect NewEffect = new HurtHealsAfterwardsEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._DiceCountPerHeighten = _DiceCountPerHeighten;
            NewEffect._AddsAbsorbedDamage = _AddsAbsorbedDamage;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            HurtHealsAfterwardsEffect CopyEffect = (HurtHealsAfterwardsEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _DiceCountPerHeighten = CopyEffect._DiceCountPerHeighten;
            _AddsAbsorbedDamage = CopyEffect._AddsAbsorbedDamage;
        }

        #region Properties

        [Category("Healing")]
        [Description("How many dice it regains.")]
        [DefaultValue(1)]
        public int DiceCount
        {
            get
            {
                return _DiceCount;
            }
            set
            {
                _DiceCount = value;
            }
        }

        [Category("Healing")]
        [Description("The faces of the dice.")]
        [DefaultValue(8)]
        public int DiceFaces
        {
            get
            {
                return _DiceFaces;
            }
            set
            {
                _DiceFaces = value;
            }
        }

        [Category("Healing")]
        [Description("How many more dice for each heightening of the spell.")]
        [DefaultValue(0)]
        public int DiceCountPerHeighten
        {
            get
            {
                return _DiceCountPerHeighten;
            }
            set
            {
                _DiceCountPerHeighten = value;
            }
        }

        [Category("Healing")]
        [Description("It also regains the damage the hurt could not deal because it left the creature with Hit Points.")]
        [DefaultValue(false)]
        public bool AddsAbsorbedDamage
        {
            get
            {
                return _AddsAbsorbedDamage;
            }
            set
            {
                _AddsAbsorbedDamage = value;
            }
        }

        #endregion
    }
}
