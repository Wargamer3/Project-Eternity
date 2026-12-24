using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Uses An Action and Targeted By Hostile Action moments, valid when the action that starts is of the kind asked, as a move, or a hostile action.
    public sealed class ActionIsRequirement : LifeSimRequirement
    {
        // WeaponInHand: an Interact that draws a weapon or picks one up.
        public enum ActionKinds : byte { Any, Strike, Move, Spell, WeaponInHand }

        private ActionKinds _ActionKind = ActionKinds.Any;
        private bool _Hostile = false;
        private bool _Attack = false;
        private bool _Excluded = false;

        public ActionIsRequirement()
            : this(null)
        {
        }

        public ActionIsRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Action Is", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionKind = (ActionKinds)BR.ReadByte();
            _Hostile = BR.ReadBoolean();
            _Attack = BR.ReadBoolean();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_ActionKind);
            BW.Write(_Hostile);
            BW.Write(_Attack);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            CreatureAction StartedAction = Params.BattleContext.TriggeringAction;
            bool IsAsked = IsAskedKind(StartedAction) && (!_Hostile || StartedAction.BeginsHostility) && (!_Attack || StartedAction.IsAttack);
            return IsAsked != _Excluded;
        }

        private bool IsAskedKind(CreatureAction StartedAction)
        {
            switch (_ActionKind)
            {
                case ActionKinds.Strike:
                    return StartedAction.Kind == CreatureAction.Kinds.Strike;

                case ActionKinds.Move:
                    return StartedAction.HasTrait("Move");

                case ActionKinds.Spell:
                    return StartedAction.Kind == CreatureAction.Kinds.Spell;

                case ActionKinds.WeaponInHand:
                    return StartedAction.Kind == CreatureAction.Kinds.WeaponInHand;

                default:
                    // A part of an activity isn't one more action, but it can be the first hostile thing of it, or an attack.
                    return _Hostile || _Attack || StartedAction.Scope != CreatureAction.Scopes.Part;
            }
        }

        public override BaseSkillRequirement Copy()
        {
            ActionIsRequirement NewRequirement = new ActionIsRequirement(Params);

            NewRequirement._ActionKind = _ActionKind;
            NewRequirement._Hostile = _Hostile;
            NewRequirement._Attack = _Attack;
            NewRequirement._Excluded = _Excluded;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ActionIsRequirement CopyRequirement = (ActionIsRequirement)Copy;

            _ActionKind = CopyRequirement._ActionKind;
            _Hostile = CopyRequirement._Hostile;
            _Attack = CopyRequirement._Attack;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Action")]
        [Description("What the action is: a Strike, an action with the move trait, a spell, or an Interact that draws a weapon or picks one up. Any for every action, an activity counting once.")]
        [DefaultValue(ActionKinds.Any)]
        public ActionKinds ActionKind
        {
            get
            {
                return _ActionKind;
            }
            set
            {
                _ActionKind = value;
            }
        }

        [Category("Action")]
        [Description("The action is taken against a foe. An activity counts once, at the first thing it does against one.")]
        [DefaultValue(false)]
        public bool Hostile
        {
            get
            {
                return _Hostile;
            }
            set
            {
                _Hostile = value;
            }
        }

        [Category("Action")]
        [Description("The action is an attack, as a Strike, a spell attack or a Grapple.")]
        [DefaultValue(false)]
        public bool Attack
        {
            get
            {
                return _Attack;
            }
            set
            {
                _Attack = value;
            }
        }

        [Category("Action")]
        [Description("Valid for every other action instead.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }
            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
