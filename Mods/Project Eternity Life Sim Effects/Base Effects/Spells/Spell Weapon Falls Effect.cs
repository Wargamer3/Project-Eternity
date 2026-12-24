using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On the degree of its save, the weapon the creature was about to draw or to pick up falls to the ground in its space and moves in a random direction. Runs at the Uses
    // An Action moment of an Interact that takes a weapon in hand. The spell remembers the weapon (Spell Moves Fallen Weapons).
    public sealed class SpellWeaponFallsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Weapon Falls";

        private string _When = "Failure";
        private float _MoveFeet = 5f;

        public SpellWeaponFallsEffect()
            : base(Name, false)
        {
        }

        public SpellWeaponFallsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _MoveFeet = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_MoveFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.WeaponFall = new SpellWeaponFall(_When, Params.BattleContext.TriggeringAction.WeaponTarget, _MoveFeet);
            return "Weapon falls";
        }

        protected override BaseEffect DoCopy()
        {
            SpellWeaponFallsEffect NewEffect = new SpellWeaponFallsEffect(Params);
            NewEffect._When = _When;
            NewEffect._MoveFeet = _MoveFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellWeaponFallsEffect CopyEffect = (SpellWeaponFallsEffect)Copy;
            _When = CopyEffect._When;
            _MoveFeet = CopyEffect._MoveFeet;
        }

        #region Properties

        [Category("Result")]
        [Description("The degrees at which the weapon falls, separated by |, as Failure for a failure or worse, FailureOnly, Hit or Always.")]
        [DefaultValue("Failure")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        [Category("Weapon")]
        [Description("How far it moves in a random direction once it fell, in feet. 0 when it stays there.")]
        [DefaultValue(5f)]
        public float MoveFeet
        {
            get
            {
                return _MoveFeet;
            }
            set
            {
                _MoveFeet = value;
            }
        }

        #endregion
    }
}
