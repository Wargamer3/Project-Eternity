using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the attribute the opponent takes as its highest is one of these, such as Intelligence, Wisdom or Charisma for a curse that denies it stupefied.
    public sealed class OpponentHighestAttributeRequirement : LifeSimRequirement
    {
        private string _Attributes = "";

        public OpponentHighestAttributeRequirement()
            : this(null)
        {
        }

        public OpponentHighestAttributeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Highest Attribute", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Attributes = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Attributes);
        }

        public override bool CanActivatePassive()
        {
            // A spell is also prepared before it has a target, as to list its choices.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            string HighestAttribute = ConditionRules.GetHighestAttributeChoice(Params.BattleContext.Opponent).ToString();
            foreach (string ListedAttribute in _Attributes.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.Equals(ListedAttribute, HighestAttribute, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentHighestAttributeRequirement NewRequirement = new OpponentHighestAttributeRequirement(Params);
            NewRequirement._Attributes = _Attributes;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentHighestAttributeRequirement CopyRequirement = (OpponentHighestAttributeRequirement)Copy;
            _Attributes = CopyRequirement._Attributes;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The attributes, separated by |, such as INT|WIS|CHA. On a tie the opponent takes one that isn't a key attribute of its class.")]
        [DefaultValue("")]
        public string Attributes
        {
            get
            {
                return _Attributes;
            }
            set
            {
                _Attributes = value;
            }
        }

        #endregion
    }
}
