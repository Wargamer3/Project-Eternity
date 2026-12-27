using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last thing the user of the action did this turn, before it chose the action, has one of these names, as a breath whose energy stays in its jaws.
    public sealed class LastActionNamedRequirement : LifeSimRequirement
    {
        private string _ActionNames = "";

        public LastActionNamedRequirement()
            : this(null)
        {
        }

        public LastActionNamedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Last Action Named", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionNames = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ActionNames);
        }

        public override bool CanActivatePassive()
        {
            string FollowedActionName = Params.SpellCastContext.LastingSpell.SourceCastableSpell.Opening.FollowedActionName;
            foreach (string ActionName in _ActionNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.Equals(FollowedActionName, ActionName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            LastActionNamedRequirement NewRequirement = new LastActionNamedRequirement(Params);
            NewRequirement._ActionNames = _ActionNames;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            LastActionNamedRequirement CopyRequirement = (LastActionNamedRequirement)Copy;
            _ActionNames = CopyRequirement._ActionNames;
        }

        #region Properties

        [Category("Last Action")]
        [Description("The names of the actions, separated by |.")]
        [DefaultValue("")]
        public string ActionNames
        {
            get
            {
                return _ActionNames;
            }

            set
            {
                _ActionNames = value;
            }
        }

        #endregion
    }
}
