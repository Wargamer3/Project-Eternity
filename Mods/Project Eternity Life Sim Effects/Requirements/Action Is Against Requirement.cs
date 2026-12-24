using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Uses An Action and Targeted By Hostile Action moments, valid when the action that starts is hostile to one of the creatures asked, as the one the user of the spell
    // named. An activity counts once, at the first thing it does against one of them.
    public sealed class ActionIsAgainstRequirement : LifeSimRequirement
    {
        public enum ReachedCreatures : byte { NamedCreature, SpellUserOrAlly, AnsweringCreature }

        private ReachedCreatures _ReachedCreature = ReachedCreatures.NamedCreature;

        public ActionIsAgainstRequirement()
            : this(null)
        {
        }

        public ActionIsAgainstRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Action Is Against", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ReachedCreature = (ReachedCreatures)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_ReachedCreature);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.TriggeringAction.BeginsHostilityAgainst(GetReachedCreatures());
        }

        private List<PlayerCharacter> GetReachedCreatures()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            switch (_ReachedCreature)
            {
                case ReachedCreatures.NamedCreature:
                    return LastingSpell.Naming.ListCreature;

                case ReachedCreatures.SpellUserOrAlly:
                    List<PlayerCharacter> ListAlly = new List<PlayerCharacter>();
                    foreach (PlayerCharacter Body in Params.BattleContext.Fight.Bodies)
                    {
                        if (Body == LastingSpell.SpellUser || Params.BattleContext.Fight.Relations.IsAllied(LastingSpell.SpellUser, Body))
                        {
                            ListAlly.Add(Body);
                        }
                    }

                    return ListAlly;

                default:
                    return new List<PlayerCharacter>() { Params.BattleContext.Self };
            }
        }

        public override BaseSkillRequirement Copy()
        {
            ActionIsAgainstRequirement NewRequirement = new ActionIsAgainstRequirement(Params);
            NewRequirement._ReachedCreature = _ReachedCreature;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ActionIsAgainstRequirement CopyRequirement = (ActionIsAgainstRequirement)Copy;
            _ReachedCreature = CopyRequirement._ReachedCreature;
        }

        #region Properties

        [Category("Action")]
        [Description("Whom it is hostile to: a creature the user of the spell named as it cast it (Spell Names Creature), the spell user or an ally of its own, or the creature that answers.")]
        [DefaultValue(ReachedCreatures.NamedCreature)]
        public ReachedCreatures ReachedCreature
        {
            get
            {
                return _ReachedCreature;
            }
            set
            {
                _ReachedCreature = value;
            }
        }

        #endregion
    }
}
