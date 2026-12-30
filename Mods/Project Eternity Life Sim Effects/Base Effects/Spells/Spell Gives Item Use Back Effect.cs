using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A magic item its user carries, which was activated as often as it can be in a day, can be activated once more today. The user chooses it. Without any, the action
    // can't be used. Added at the Spell Cast moment.
    public sealed class SpellGivesItemUseBackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Gives Item Use Back";

        private int _LevelDivisor = 2;

        public SpellGivesItemUseBackEffect()
            : base(Name, false)
        {
        }

        public SpellGivesItemUseBackEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LevelDivisor = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LevelDivisor);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            List<string> ListName = new List<string>();
            foreach (Item SpentItem in SpentItems.GetSpentItems(LastingSpell.SpellUser, LastingSpell.SpellUser.Level / _LevelDivisor))
            {
                SpellItemChoices.AddName(ListName, SpentItem.Name);
            }

            Params.SpellCastContext.NeedsCastChoice = true;
            Params.SpellCastContext.ListCastChoice.AddRange(ListName);
            Params.SpellCastContext.Outcome.ListDeed.Add(new SpellItemUseReturn(_LevelDivisor));
            return "Gives a use back";
        }

        protected override BaseEffect DoCopy()
        {
            SpellGivesItemUseBackEffect NewEffect = new SpellGivesItemUseBackEffect(Params);
            NewEffect._LevelDivisor = _LevelDivisor;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellGivesItemUseBackEffect CopyEffect = (SpellGivesItemUseBackEffect)Copy;
            _LevelDivisor = CopyEffect._LevelDivisor;
        }

        #region Properties

        [Category("Item")]
        [Description("The level of the item is at most that of its user divided by this, as 2 for half its level.")]
        [DefaultValue(2)]
        public int LevelDivisor
        {
            get
            {
                return _LevelDivisor;
            }

            set
            {
                _LevelDivisor = value;
            }
        }

        #endregion
    }
}
