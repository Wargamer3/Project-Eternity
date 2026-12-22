using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reactor can cast the spell being cast that triggered it once, until the end of its next turn, at that spell's rank, spending a spell slot of that rank
    // (TriggeringSpellGrant). The same caster's spells can't give it this again for the cooldown. Added at the Casts A Spell moment.
    public sealed class GrantsTriggeringSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Grants Triggering Spell";

        private bool _SpendsSpellSlot = true;
        private int _CasterCooldownHours = 24;
        private string _CapabilityFolder = "Pathfinder 2e/Spells";

        public GrantsTriggeringSpellEffect()
            : base(Name, false)
        {
        }

        public GrantsTriggeringSpellEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpendsSpellSlot = BR.ReadBoolean();
            _CasterCooldownHours = BR.ReadInt32();
            _CapabilityFolder = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpendsSpellSlot);
            BW.Write(_CasterCooldownHours);
            BW.Write(_CapabilityFolder);
        }

        public override bool CanActivate()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            return Trigger != null && Trigger.Spell != null && Trigger.Spell.CastSpell != null && !Trigger.Spell.Counteracted
                && TriggeringSpellGrant.HasCapability(Trigger.Spell.CastSpell) && !Params.BattleContext.Self.Combat.HasAbilityCooldown(GetCooldownKey(Trigger.Spell));
        }

        protected override string DoExecuteEffect()
        {
            TriggeringSpell CopiedSpell = Params.SpellCastContext.Trigger.Spell;
            PlayerCharacter Reactor = Params.BattleContext.Self;
            TriggeringSpellGrant.Grant(Reactor, Params.SpellCastContext.LastingSpell, CopiedSpell.CastSpell, _CapabilityFolder, CopiedSpell.CastRank, _SpendsSpellSlot);
            if (_CasterCooldownHours > 0)
            {
                Reactor.Combat.StartAbilityCooldown(GetCooldownKey(CopiedSpell), _CasterCooldownHours * 600, _CasterCooldownHours);
            }

            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Reactor).AddText(" can cast ").AddAction(CopiedSpell.SpellName).AddText(" until the end of its next turn."));

            return "Grants triggering spell";
        }

        // The AI acts against the spells of its foes.
        public override bool PreviewForAI()
        {
            return Params.BattleContext.Fight.Relations.IsHostile(Params.BattleContext.Self, Params.SpellCastContext.Trigger.Spell.SpellUser);
        }

        // The reaction spell and the caster: the same caster's spells can't give a copy again while it lasts.
        private string GetCooldownKey(TriggeringSpell CopiedSpell)
        {
            return Params.SpellCastContext.CastSpell.RelativePath + "|" + CopiedSpell.SpellUser.ID;
        }

        protected override BaseEffect DoCopy()
        {
            GrantsTriggeringSpellEffect NewEffect = new GrantsTriggeringSpellEffect(Params);

            NewEffect._SpendsSpellSlot = _SpendsSpellSlot;
            NewEffect._CasterCooldownHours = _CasterCooldownHours;
            NewEffect._CapabilityFolder = _CapabilityFolder;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            GrantsTriggeringSpellEffect CopyEffect = (GrantsTriggeringSpellEffect)Copy;

            _SpendsSpellSlot = CopyEffect._SpendsSpellSlot;
            _CasterCooldownHours = CopyEffect._CasterCooldownHours;
            _CapabilityFolder = CopyEffect._CapabilityFolder;
        }

        #region Properties

        [Category("Spell")]
        [Description("True when casting the copy spends a spell slot of its rank.")]
        [DefaultValue(true)]
        public bool SpendsSpellSlot
        {
            get
            {
                return _SpendsSpellSlot;
            }
            set
            {
                _SpendsSpellSlot = value;
            }
        }

        [Category("Spell")]
        [Description("Hours before the same caster's spells can give the reactor a copy again. 0 for none.")]
        [DefaultValue(24)]
        public int CasterCooldownHours
        {
            get
            {
                return _CasterCooldownHours;
            }
            set
            {
                _CasterCooldownHours = value;
            }
        }

        [Category("Spell")]
        [Description("The folder of the capabilities that cast spells: the copied spell's capability has its name there.")]
        [DefaultValue("Pathfinder 2e/Spells")]
        public string CapabilityFolder
        {
            get
            {
                return _CapabilityFolder;
            }
            set
            {
                _CapabilityFolder = value;
            }
        }

        #endregion
    }
}
