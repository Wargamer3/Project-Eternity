using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of the reactions to damage, valid when the damage comes from one of the kinds: a Strike, a spell attack, another spell, or a persistent damage.
    public sealed class TriggeringDamageKindRequirement : LifeSimRequirement
    {
        private string _Kinds = "Strike|SpellAttack|Spell";

        public TriggeringDamageKindRequirement()
            : this(null)
        {
        }

        public TriggeringDamageKindRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Triggering Damage Kind", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Kinds = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Kinds);
        }

        public override bool CanActivatePassive()
        {
            string Kind = Params.DamageContext.Kind.ToString();
            foreach (string ListedKind in _Kinds.Split('|'))
            {
                if (ListedKind.Trim() == Kind)
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            TriggeringDamageKindRequirement NewRequirement = new TriggeringDamageKindRequirement(Params);

            NewRequirement._Kinds = _Kinds;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TriggeringDamageKindRequirement CopyRequirement = (TriggeringDamageKindRequirement)Copy;

            _Kinds = CopyRequirement._Kinds;
        }

        #region Properties

        [Category("Damage")]
        [Description("The kinds of what deals the damage, separated by |: Strike, SpellAttack, Spell, Persistent.")]
        [DefaultValue("Strike|SpellAttack|Spell")]
        public string Kinds
        {
            get
            {
                return _Kinds;
            }
            set
            {
                _Kinds = value;
            }
        }

        #endregion
    }
}
