using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature the user holds is thrown where the user wants when its result matches, and hurt by the fall. Added at the Spell Cast moment.
    public sealed class SpellThrowsCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Throws Creature";

        private string _When = "Hit";
        private int _DistanceFeet = 10;
        private int _DistanceFeetPerStrength = 5;
        private int _DieFaces = 6;
        private int _FeetPerDie = 10;

        public SpellThrowsCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellThrowsCreatureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _DistanceFeet = BR.ReadInt32();
            _DistanceFeetPerStrength = BR.ReadInt32();
            _DieFaces = BR.ReadInt32();
            _FeetPerDie = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_DistanceFeet);
            BW.Write(_DistanceFeetPerStrength);
            BW.Write(_DieFaces);
            BW.Write(_FeetPerDie);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Thrower = Params.BattleContext.Self;
            int ThrownFeet = _DistanceFeet + _DistanceFeetPerStrength * Thrower.STR;
            Params.SpellCastContext.ListFollowUp.Add(new SpellThrowFollowUp(_When, ThrownFeet, _DieFaces, _FeetPerDie));
            return "Throws the creature";
        }

        protected override BaseEffect DoCopy()
        {
            SpellThrowsCreatureEffect NewEffect = new SpellThrowsCreatureEffect(Params);
            NewEffect._When = _When;
            NewEffect._DistanceFeet = _DistanceFeet;
            NewEffect._DistanceFeetPerStrength = _DistanceFeetPerStrength;
            NewEffect._DieFaces = _DieFaces;
            NewEffect._FeetPerDie = _FeetPerDie;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellThrowsCreatureEffect CopyEffect = (SpellThrowsCreatureEffect)Copy;
            _When = CopyEffect._When;
            _DistanceFeet = CopyEffect._DistanceFeet;
            _DistanceFeetPerStrength = CopyEffect._DistanceFeetPerStrength;
            _DieFaces = CopyEffect._DieFaces;
            _FeetPerDie = CopyEffect._FeetPerDie;
        }

        #region Properties

        [Category("Throw")]
        [Description("The results of the check that throw the creature, separated by |, as Hit or Critical.")]
        [DefaultValue("Hit")]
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

        [Category("Throw")]
        [Description("How far it can be thrown.")]
        [DefaultValue(10)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }
            set
            {
                _DistanceFeet = value;
            }
        }

        [Category("Throw")]
        [Description("How much farther for each point of the Strength modifier of the user.")]
        [DefaultValue(5)]
        public int DistanceFeetPerStrength
        {
            get
            {
                return _DistanceFeetPerStrength;
            }
            set
            {
                _DistanceFeetPerStrength = value;
            }
        }

        [Category("Damage")]
        [Description("The faces of the bludgeoning damage dice. The Strength modifier is added to them.")]
        [DefaultValue(6)]
        public int DieFaces
        {
            get
            {
                return _DieFaces;
            }
            set
            {
                _DieFaces = value;
            }
        }

        [Category("Damage")]
        [Description("How many feet it must be thrown for each die.")]
        [DefaultValue(10)]
        public int FeetPerDie
        {
            get
            {
                return _FeetPerDie;
            }
            set
            {
                _FeetPerDie = value;
            }
        }

        #endregion
    }
}
