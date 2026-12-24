using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each weapon the spell made fall (Spell Weapon Falls) moves in a random direction, unless someone picked it up, as at the start of each of its target's turns.
    public sealed class SpellMovesFallenWeaponsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Moves Fallen Weapons";

        private float _Feet = 5f;

        public SpellMovesFallenWeaponsEffect()
            : base(Name, false)
        {
        }

        public SpellMovesFallenWeaponsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Feet = BR.ReadSingle();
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
            Params.SpellCastContext.Outcome.FallenWeaponFeet = _Feet;
            return "Fallen weapons move";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMovesFallenWeaponsEffect NewEffect = new SpellMovesFallenWeaponsEffect(Params);
            NewEffect._Feet = _Feet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMovesFallenWeaponsEffect CopyEffect = (SpellMovesFallenWeaponsEffect)Copy;
            _Feet = CopyEffect._Feet;
        }

        #region Properties

        [Category("Weapon")]
        [Description("How far each one moves, in feet.")]
        [DefaultValue(5f)]
        public float Feet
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
