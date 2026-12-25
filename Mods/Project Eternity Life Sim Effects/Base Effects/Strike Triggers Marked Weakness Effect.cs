using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike triggers the highest weakness of a creature the attacker marked, whatever the weapon deals, against a target that has that weakness too. Runs at the Before
    // Strike Damage moment.
    public sealed class StrikeTriggersMarkedWeaknessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Triggers Marked Weakness";

        private string _SpellPath = "";
        private string _MarkName = "Marked";
        private bool _IncludesSameKind = true;
        private bool _IncludesEveryCreature = false;

        public StrikeTriggersMarkedWeaknessEffect()
            : base(Name, false)
        {
        }

        public StrikeTriggersMarkedWeaknessEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            _MarkName = BR.ReadString();
            _IncludesSameKind = BR.ReadBoolean();
            _IncludesEveryCreature = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_MarkName);
            BW.Write(_IncludesSameKind);
            BW.Write(_IncludesEveryCreature);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Target = Params.BattleContext.Opponent;
            if (Target == null)
            {
                return "No target";
            }

            foreach (PlayerCharacter MarkedCreature in MarkedCreatures.GetMarkedCreatures(Params.BattleContext, _SpellPath, _MarkName))
            {
                bool IsReached = MarkedCreature == Target || _IncludesEveryCreature || (_IncludesSameKind && MarkedCreatures.IsSameKind(MarkedCreature, Target));
                string WeaknessName = MarkedCreature.Combat.GetHighestWeaknessName();
                if (IsReached && WeaknessName.Length > 0 && Target.Combat.Weakness(WeaknessName) > 0)
                {
                    Params.BattleContext.Roll.TriggerWeakness(WeaknessName, Target.Combat.Weakness(WeaknessName));
                }
            }

            return "Triggers the weakness";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeTriggersMarkedWeaknessEffect NewEffect = new StrikeTriggersMarkedWeaknessEffect(Params);
            NewEffect._SpellPath = _SpellPath;
            NewEffect._MarkName = _MarkName;
            NewEffect._IncludesSameKind = _IncludesSameKind;
            NewEffect._IncludesEveryCreature = _IncludesEveryCreature;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeTriggersMarkedWeaknessEffect CopyEffect = (StrikeTriggersMarkedWeaknessEffect)Copy;
            _SpellPath = CopyEffect._SpellPath;
            _MarkName = CopyEffect._MarkName;
            _IncludesSameKind = CopyEffect._IncludesSameKind;
            _IncludesEveryCreature = CopyEffect._IncludesEveryCreature;
        }

        #region Properties

        [Category("Mark")]
        [Description("Path of the spell or action that keeps the mark, under Life Sim/Spells, without the extension.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }

            set
            {
                _SpellPath = value;
            }
        }

        [Category("Mark")]
        [Description("The name of the mark, as the effect that gives it says.")]
        [DefaultValue("Marked")]
        public string MarkName
        {
            get
            {
                return _MarkName;
            }

            set
            {
                _MarkName = value;
            }
        }

        [Category("Mark")]
        [Description("The Strikes against the other creatures of the same bestiary entry as the marked one trigger it too.")]
        [DefaultValue(true)]
        public bool IncludesSameKind
        {
            get
            {
                return _IncludesSameKind;
            }

            set
            {
                _IncludesSameKind = value;
            }
        }

        [Category("Mark")]
        [Description("The Strikes against any creature with that weakness trigger it.")]
        [DefaultValue(false)]
        public bool IncludesEveryCreature
        {
            get
            {
                return _IncludesEveryCreature;
            }

            set
            {
                _IncludesEveryCreature = value;
            }
        }

        #endregion
    }
}
