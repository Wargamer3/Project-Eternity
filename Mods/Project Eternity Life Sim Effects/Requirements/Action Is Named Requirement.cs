using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Uses An Action moment, valid when the action that starts is the one the user of the spell named as it cast it (Spell Names Action). It can ask for a common action, one
    // every creature takes, or for one that isn't.
    public sealed class ActionIsNamedRequirement : LifeSimRequirement
    {
        public enum Familiarities : byte { Any, Common, Uncommon }

        private Familiarities _Familiarity = Familiarities.Any;
        private string _TrainedAction = "";

        public ActionIsNamedRequirement()
            : this(null)
        {
        }

        public ActionIsNamedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Action Is Named", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Familiarity = (Familiarities)BR.ReadByte();
            _TrainedAction = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Familiarity);
            BW.Write(_TrainedAction);
        }

        public override bool CanActivatePassive()
        {
            CreatureAction StartedAction = Params.BattleContext.TriggeringAction;
            if (!Params.SpellCastContext.LastingSpell.Naming.IsActionNamed(StartedAction))
            {
                return false;
            }

            bool IsCommon = StartedAction.IsCommon && !BattleCondition.Listed(_TrainedAction, StartedAction.Name);
            return _Familiarity == Familiarities.Any || IsCommon == (_Familiarity == Familiarities.Common);
        }

        public override BaseSkillRequirement Copy()
        {
            ActionIsNamedRequirement NewRequirement = new ActionIsNamedRequirement(Params);
            NewRequirement._Familiarity = _Familiarity;
            NewRequirement._TrainedAction = _TrainedAction;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ActionIsNamedRequirement CopyRequirement = (ActionIsNamedRequirement)Copy;
            _Familiarity = CopyRequirement._Familiarity;
            _TrainedAction = CopyRequirement._TrainedAction;
        }

        #region Properties

        [Category("Action")]
        [Description("Common for an action every creature takes, as a Strike, a Stride or a skill action offered to all. Uncommon for the others: a spell, a feat or an action of its own.")]
        [DefaultValue(Familiarities.Any)]
        public Familiarities Familiarity
        {
            get
            {
                return _Familiarity;
            }
            set
            {
                _Familiarity = value;
            }
        }

        [Category("Action")]
        [Description("Actions offered to all that count as uncommon because they need training, separated by commas, as Disarm.")]
        [DefaultValue("")]
        public string TrainedAction
        {
            get
            {
                return _TrainedAction;
            }
            set
            {
                _TrainedAction = value;
            }
        }

        #endregion
    }
}
