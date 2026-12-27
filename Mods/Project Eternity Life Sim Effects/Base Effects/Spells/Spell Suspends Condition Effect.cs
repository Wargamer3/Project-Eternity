using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell reached, or those it affects when its user Sustains it, suffer nothing from a condition for a while, as tired ones who listen to a song. Runs
    // at the Spell Cast and Spell Sustain moments.
    public sealed class SpellSuspendsConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Suspends Condition";

        private string _ConditionName = "Fatigued";
        private int _TurnEnds = 2;

        public SpellSuspendsConditionEffect()
            : base(Name, false)
        {
        }

        public SpellSuspendsConditionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _TurnEnds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_TurnEnds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            if (IsSuffered())
            {
                Params.SpellCastContext.ListFollowUp.Add(new SpellSuspendedConditionFollowUp(_ConditionName, _TurnEnds));
            }

            return "Suspends " + _ConditionName;
        }

        // False when nobody there has the condition, nor put it aside: the AI would think the spell does something for its allies.
        private bool IsSuffered()
        {
            Skirmish Fight = Params.BattleContext.Fight;
            if (Fight == null)
            {
                return false;
            }

            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.Combat.FindCondition(_ConditionName) != null || Combatant.Combat.HasConditionAside(_ConditionName))
                {
                    return true;
                }
            }

            return false;
        }

        protected override BaseEffect DoCopy()
        {
            SpellSuspendsConditionEffect NewEffect = new SpellSuspendsConditionEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._TurnEnds = _TurnEnds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSuspendsConditionEffect CopyEffect = (SpellSuspendsConditionEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _TurnEnds = CopyEffect._TurnEnds;
        }

        #region Properties

        [Category("Spell")]
        [Description("The name of the condition.")]
        [DefaultValue("Fatigued")]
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

        [Category("Spell")]
        [Description("How many ends of its own turns pass before a creature suffers from it again.")]
        [DefaultValue(2)]
        public int TurnEnds
        {
            get
            {
                return _TurnEnds;
            }

            set
            {
                _TurnEnds = value;
            }
        }

        #endregion
    }
}
