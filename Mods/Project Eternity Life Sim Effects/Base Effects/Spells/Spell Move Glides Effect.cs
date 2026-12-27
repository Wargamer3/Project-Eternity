using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last move the spell gives is a glide: down by some feet and forward up to its distance. The creature stays in the air at the end of its turn as long as it glides
    // again each turn. Runs at the Spell Cast moment, after the move.
    public sealed class SpellMoveGlidesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Move Glides";

        private int _DescentFeet = 5;

        public SpellMoveGlidesEffect()
            : base(Name, false)
        {
        }

        public SpellMoveGlidesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DescentFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DescentFeet);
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
            LastMoveRules.AllowedMoves = GrantedMoveRules.Moves.Glide;
            LastMoveRules.GlideDescentFeet = _DescentFeet;
            return "Glides";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMoveGlidesEffect NewEffect = new SpellMoveGlidesEffect(Params);
            NewEffect._DescentFeet = _DescentFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMoveGlidesEffect CopyEffect = (SpellMoveGlidesEffect)Copy;
            _DescentFeet = CopyEffect._DescentFeet;
        }

        #region Properties

        [Category("Glide")]
        [Description("How many feet it goes down.")]
        [DefaultValue(5)]
        public int DescentFeet
        {
            get
            {
                return _DescentFeet;
            }

            set
            {
                _DescentFeet = value;
            }
        }

        #endregion
    }
}
