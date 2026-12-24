using System;
using ProjectEternity.Core;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Rerolls the roll made against the character, or its own roll, and keeps the natural roll that is better for it: the lower one of an attack against it, the higher one
    // of a save or of its own roll. It can be made to keep the second one. The second one can have a circumstance bonus, for a save or its own roll.
    public sealed class DefensiveRerollEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Defensive Reroll";
        private const int HighestNatural = 20;

        private bool _KeepsSecondRoll = false;
        private int _CircumstanceBonus = 0;

        public DefensiveRerollEffect()
            : base(Name, false)
        {
        }

        public DefensiveRerollEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _KeepsSecondRoll = BR.ReadBoolean();
            _CircumstanceBonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_KeepsSecondRoll);
            BW.Write(_CircumstanceBonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        // The AI always uses it.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimDefensiveRollContext RollContext = Params.DefensiveRollContext;
            int NewNatural = RandomHelper.Next(20) + 1;
            if (RollContext.RollKind == DefensiveRollKinds.Attack)
            {
                RollContext.SelectedNatural = Math.Min(RollContext.SelectedNatural, NewNatural);
            }
            else if (_KeepsSecondRoll || IsBetter(NewNatural, RollContext.SelectedNatural))
            {
                RollContext.SelectedNatural = NewNatural;
                RollContext.CircumstanceBonus = _CircumstanceBonus;
            }

            return "Rerolled " + NewNatural;
        }

        // A natural 20 and a natural 1 change the degree of the roll: no bonus makes up for them.
        private bool IsBetter(int NewNatural, int FirstNatural)
        {
            if (NewNatural == HighestNatural || FirstNatural == 1)
            {
                return true;
            }

            return NewNatural > 1 && NewNatural + _CircumstanceBonus > FirstNatural;
        }

        protected override BaseEffect DoCopy()
        {
            DefensiveRerollEffect NewEffect = new DefensiveRerollEffect(Params);
            NewEffect._KeepsSecondRoll = _KeepsSecondRoll;
            NewEffect._CircumstanceBonus = _CircumstanceBonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DefensiveRerollEffect CopyEffect = (DefensiveRerollEffect)Copy;
            _KeepsSecondRoll = CopyEffect._KeepsSecondRoll;
            _CircumstanceBonus = CopyEffect._CircumstanceBonus;
        }

        #region Properties

        [Category("Reroll")]
        [Description("True when the second roll is kept even when it is worse. An attack against the character always keeps the worse one.")]
        [DefaultValue(false)]
        public bool KeepsSecondRoll
        {
            get
            {
                return _KeepsSecondRoll;
            }
            set
            {
                _KeepsSecondRoll = value;
            }
        }

        [Category("Reroll")]
        [Description("Circumstance bonus of the second roll, for a save or a roll of the character.")]
        [DefaultValue(0)]
        public int CircumstanceBonus
        {
            get
            {
                return _CircumstanceBonus;
            }
            set
            {
                _CircumstanceBonus = value;
            }
        }

        #endregion
    }
}
