using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last move given by the spell ends near an enemy the spell affects, and those enemies don't make it: for a spell cast at an ally and at its foe, which only moves
    // the ally. Added after Spell Move.
    public sealed class SpellMoveEndsNearFoeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Move Ends Near Foe";

        private int _Feet = 30;

        public SpellMoveEndsNearFoeEffect()
            : base(Name, false)
        {
        }

        public SpellMoveEndsNearFoeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Feet);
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
            LastMoveRules.FoeWithinFeet = _Feet;
            return "Ends within " + _Feet + " feet of the foe";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMoveEndsNearFoeEffect NewEffect = new SpellMoveEndsNearFoeEffect(Params);
            NewEffect._Feet = _Feet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMoveEndsNearFoeEffect CopyEffect = (SpellMoveEndsNearFoeEffect)Copy;
            _Feet = CopyEffect._Feet;
        }

        #region Properties

        [Category("Move")]
        [Description("How near the enemy the move must end, in feet.")]
        [DefaultValue(30)]
        public int Feet
        {
            get
            {
                return _Feet;
            }

            set
            {
                _Feet = value;
            }
        }

        #endregion
    }
}
