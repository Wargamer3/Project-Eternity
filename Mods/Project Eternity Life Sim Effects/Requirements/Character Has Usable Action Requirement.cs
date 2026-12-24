using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character knows an action with the trait it could use now if it had the actions for it, as one last press.
    public sealed class CharacterHasUsableActionRequirement : LifeSimRequirement
    {
        private string _TraitPath = "";
        private int _ActionCost = 1;

        public CharacterHasUsableActionRequirement()
            : this(null)
        {
        }

        public CharacterHasUsableActionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Has Usable Action", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPath = BR.ReadString();
            _ActionCost = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_TraitPath);
            BW.Write(_ActionCost);
        }

        public override bool CanActivatePassive()
        {
            OverworldEncounter Encounter = Params.BattleContext.Self.Combat.CombatEncounter;
            return Encounter != null && Encounter.HasUsableCapability(Params.BattleContext.Self, _TraitPath, _ActionCost);
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterHasUsableActionRequirement NewRequirement = new CharacterHasUsableActionRequirement(Params);
            NewRequirement._TraitPath = _TraitPath;
            NewRequirement._ActionCost = _ActionCost;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterHasUsableActionRequirement CopyRequirement = (CharacterHasUsableActionRequirement)Copy;
            _TraitPath = CopyRequirement._TraitPath;
            _ActionCost = CopyRequirement._ActionCost;
        }

        #region Properties

        [Category("Action")]
        [Description("Path of the trait under Life Sim/Traits, without the extension.")]
        [DefaultValue("")]
        public string TraitPath
        {
            get
            {
                return _TraitPath;
            }
            set
            {
                _TraitPath = value;
            }
        }

        [Category("Action")]
        [Description("The number of actions it costs.")]
        [DefaultValue(1)]
        public int ActionCost
        {
            get
            {
                return _ActionCost;
            }
            set
            {
                _ActionCost = value;
            }
        }

        #endregion
    }
}
