using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last move the spell gives is a vertical Leap, which can go several times as high. Runs at the Spell Cast moment, after the move.
    public sealed class SpellMoveHighLeapEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Move High Leap";

        private int _HeightMultiplier = 1;

        public SpellMoveHighLeapEffect()
            : base(Name, false)
        {
        }

        public SpellMoveHighLeapEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HeightMultiplier = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HeightMultiplier);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<GrantedMoveRules> ListGrantedMove = Params.SpellCastContext.ListGrantedMove;
            if (ListGrantedMove.Count == 0)
            {
                return "No move";
            }

            GrantedMoveRules LastMoveRules = ListGrantedMove[ListGrantedMove.Count - 1];
            LastMoveRules.Leap = new RaisedLeap(_HeightMultiplier);
            return "Leaps up";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMoveHighLeapEffect NewEffect = new SpellMoveHighLeapEffect(Params);
            NewEffect._HeightMultiplier = _HeightMultiplier;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMoveHighLeapEffect CopyEffect = (SpellMoveHighLeapEffect)Copy;
            _HeightMultiplier = CopyEffect._HeightMultiplier;
        }

        #region Properties

        [Category("Leap")]
        [Description("How many times as high as a vertical Leap of the creature.")]
        [DefaultValue(1)]
        public int HeightMultiplier
        {
            get
            {
                return _HeightMultiplier;
            }

            set
            {
                _HeightMultiplier = value;
            }
        }

        #endregion
    }
}
