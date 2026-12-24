using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last move the spell gives is a Sneak: a Stride up to half the Speed of its mover, whose Stealth check comes as it ends. Runs at the Spell Cast moment, after the
    // move.
    public sealed class SpellMoveSneakEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Move Sneak";

        private bool _IsAtFullSpeed = false;

        public SpellMoveSneakEffect()
            : base(Name, false)
        {
        }

        public SpellMoveSneakEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _IsAtFullSpeed = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_IsAtFullSpeed);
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
                return "Has no move";
            }

            GrantedMoveRules SneakRules = ListGrantedMove[ListGrantedMove.Count - 1];
            SneakRules.IsSneak = true;
            if (!_IsAtFullSpeed)
            {
                SneakRules.Distance = GrantedMoveRules.Distances.HalfSpeed;
            }

            return "Sneaks";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMoveSneakEffect NewEffect = new SpellMoveSneakEffect(Params);
            NewEffect._IsAtFullSpeed = _IsAtFullSpeed;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMoveSneakEffect CopyEffect = (SpellMoveSneakEffect)Copy;
            _IsAtFullSpeed = CopyEffect._IsAtFullSpeed;
        }

        #region Properties

        [Category("Move")]
        [Description("The Sneak goes up to the whole Speed of the mover.")]
        [DefaultValue(false)]
        public bool IsAtFullSpeed
        {
            get
            {
                return _IsAtFullSpeed;
            }
            set
            {
                _IsAtFullSpeed = value;
            }
        }

        #endregion
    }
}
