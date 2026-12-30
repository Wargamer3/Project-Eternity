using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the spell makes (Spell Calls Image) is more than a likeness: it has its own defenses and actions, and the first blow doesn't dispel it. Added after that effect.
    public sealed class SpellImageBodyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Image Body";

        private int _ArmorClass = 0;
        private int _HitPoints = 1;
        private int _HitPointsPerHeighten = 0;
        private int _SaveModifier = 0;
        private bool _FailsSaves = false;
        private string _Immunities = "";
        private string _WeaknessTypes = "";
        private int _Weakness = 0;
        private string _AbilityPaths = "";
        private string _AIActionPath = "";
        private string _ConditionName = "";

        public SpellImageBodyEffect()
            : base(Name, false)
        {
        }

        public SpellImageBodyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ArmorClass = BR.ReadInt32();
            _HitPoints = BR.ReadInt32();
            _HitPointsPerHeighten = BR.ReadInt32();
            _SaveModifier = BR.ReadInt32();
            _FailsSaves = BR.ReadBoolean();
            _Immunities = BR.ReadString();
            _WeaknessTypes = BR.ReadString();
            _Weakness = BR.ReadInt32();
            _AbilityPaths = BR.ReadString();
            _AIActionPath = BR.ReadString();
            _ConditionName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ArmorClass);
            BW.Write(_HitPoints);
            BW.Write(_HitPointsPerHeighten);
            BW.Write(_SaveModifier);
            BW.Write(_FailsSaves);
            BW.Write(_Immunities);
            BW.Write(_WeaknessTypes);
            BW.Write(_Weakness);
            BW.Write(_AbilityPaths);
            BW.Write(_AIActionPath);
            BW.Write(_ConditionName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellImageRules ImageRules = Params.SpellCastContext.Images;
            if (ImageRules == null)
            {
                return "No image";
            }

            if (ImageRules.Body == null)
            {
                ImageRules.Body = new SpellImageBody();
            }

            ImageRules.Body.ArmorClass = _ArmorClass;
            ImageRules.Body.HitPoints = _HitPoints;
            ImageRules.Body.HitPointsPerHeighten = _HitPointsPerHeighten;
            ImageRules.Body.SaveModifier = _SaveModifier;
            ImageRules.Body.FailsSaves = _FailsSaves;
            ImageRules.Body.Immunities = _Immunities;
            ImageRules.Body.WeaknessTypes = _WeaknessTypes;
            ImageRules.Body.Weakness = _Weakness;
            ImageRules.Body.AbilityPaths = _AbilityPaths;
            ImageRules.Body.AIActionPath = _AIActionPath;
            ImageRules.Body.ConditionName = _ConditionName;
            Params.SpellCastContext.LastingSpell.SummonsCreature = true;
            return "Has a body";
        }

        protected override BaseEffect DoCopy()
        {
            SpellImageBodyEffect NewEffect = new SpellImageBodyEffect(Params);
            NewEffect._ArmorClass = _ArmorClass;
            NewEffect._HitPoints = _HitPoints;
            NewEffect._HitPointsPerHeighten = _HitPointsPerHeighten;
            NewEffect._SaveModifier = _SaveModifier;
            NewEffect._FailsSaves = _FailsSaves;
            NewEffect._Immunities = _Immunities;
            NewEffect._WeaknessTypes = _WeaknessTypes;
            NewEffect._Weakness = _Weakness;
            NewEffect._AbilityPaths = _AbilityPaths;
            NewEffect._AIActionPath = _AIActionPath;
            NewEffect._ConditionName = _ConditionName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellImageBodyEffect CopyEffect = (SpellImageBodyEffect)Copy;
            _ArmorClass = CopyEffect._ArmorClass;
            _HitPoints = CopyEffect._HitPoints;
            _HitPointsPerHeighten = CopyEffect._HitPointsPerHeighten;
            _SaveModifier = CopyEffect._SaveModifier;
            _FailsSaves = CopyEffect._FailsSaves;
            _Immunities = CopyEffect._Immunities;
            _WeaknessTypes = CopyEffect._WeaknessTypes;
            _Weakness = CopyEffect._Weakness;
            _AbilityPaths = CopyEffect._AbilityPaths;
            _AIActionPath = CopyEffect._AIActionPath;
            _ConditionName = CopyEffect._ConditionName;
        }

        #region Properties

        [Category("Defenses")]
        [Description("Its Armor Class. 0 for that of the image.")]
        [DefaultValue(0)]
        public int ArmorClass
        {
            get
            {
                return _ArmorClass;
            }

            set
            {
                _ArmorClass = value;
            }
        }

        [Category("Defenses")]
        [Description("Its Hit Points.")]
        [DefaultValue(1)]
        public int HitPoints
        {
            get
            {
                return _HitPoints;
            }

            set
            {
                _HitPoints = value;
            }
        }

        [Category("Defenses")]
        [Description("The Hit Points it gains for each heightening step of the spell.")]
        [DefaultValue(0)]
        public int HitPointsPerHeighten
        {
            get
            {
                return _HitPointsPerHeighten;
            }

            set
            {
                _HitPointsPerHeighten = value;
            }
        }

        [Category("Defenses")]
        [Description("Its modifier to every save.")]
        [DefaultValue(0)]
        public int SaveModifier
        {
            get
            {
                return _SaveModifier;
            }

            set
            {
                _SaveModifier = value;
            }
        }

        [Category("Defenses")]
        [Description("True when it can't succeed at a save.")]
        [DefaultValue(false)]
        public bool FailsSaves
        {
            get
            {
                return _FailsSaves;
            }

            set
            {
                _FailsSaves = value;
            }
        }

        [Category("Defenses")]
        [Description("What it is immune to, separated by |, as Prone or Precision.")]
        [DefaultValue("")]
        public string Immunities
        {
            get
            {
                return _Immunities;
            }

            set
            {
                _Immunities = value;
            }
        }

        [Category("Defenses")]
        [Description("The damage types it is weak to, separated by |.")]
        [DefaultValue("")]
        public string WeaknessTypes
        {
            get
            {
                return _WeaknessTypes;
            }

            set
            {
                _WeaknessTypes = value;
            }
        }

        [Category("Defenses")]
        [Description("That weakness.")]
        [DefaultValue(0)]
        public int Weakness
        {
            get
            {
                return _Weakness;
            }

            set
            {
                _Weakness = value;
            }
        }

        [Category("Actions")]
        [Description("The paths of the traits that give it its actions, separated by |, which its user commands. Empty for none.")]
        [DefaultValue("")]
        public string AbilityPaths
        {
            get
            {
                return _AbilityPaths;
            }

            set
            {
                _AbilityPaths = value;
            }
        }

        [Category("Actions")]
        [Description("The path of the action the computer weighs the spell by, under Life Sim/Spells. Empty for none.")]
        [DefaultValue("")]
        public string AIActionPath
        {
            get
            {
                return _AIActionPath;
            }

            set
            {
                _AIActionPath = value;
            }
        }

        [Category("Actions")]
        [Description("The name of a condition it is always in, as one that closes to it what it can't do. Empty for none.")]
        [DefaultValue("")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }

            set
            {
                _ConditionName = value;
            }
        }

        #endregion
    }
}
