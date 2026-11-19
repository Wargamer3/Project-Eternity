using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class DestroyBattleCreatureEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Destroy Battle Creature";

        private Targets _Target;
        private bool _AfterRegeneration;
        private bool _RequiresLivingSelfCreature;
        private bool _RequiresUndamagedOpponent;
        private int _MaximumSelfFinalHP = -1;
        private string _AnimationPath = "Sorcerer Street/Creature Destruction Ability 3D";
        public enum Targets { Self, Opponent, Both }

        public DestroyBattleCreatureEffect()
            : this(null)
        {
        }

        public DestroyBattleCreatureEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            Target = (Targets)BR.ReadByte();
            AfterRegeneration = BR.ReadBoolean();
            RequiresLivingSelfCreature = BR.ReadBoolean();
            RequiresUndamagedOpponent = BR.ReadBoolean();
            MaximumSelfFinalHP = BR.ReadInt32();
            AnimationPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)Target);
            BW.Write(AfterRegeneration);
            BW.Write(RequiresLivingSelfCreature);
            BW.Write(RequiresUndamagedOpponent);
            BW.Write(MaximumSelfFinalHP);
            BW.Write(AnimationPath);
        }

        public override bool CanActivate()
        {
            return MaximumSelfFinalHP >= -1;
        }

        protected override string DoExecuteEffect()
        {
            SorcererStreetBattleContext Context = Params.GlobalContext;
            BattleCreatureInfo SelfCreature = LocalContext.SelfCreature;
            BattleCreatureInfo Opponent = LocalContext.OpponentCreature;

            if ((RequiresLivingSelfCreature || Target == Targets.Self) && SelfCreature.FinalHP <= 0 || Target == Targets.Opponent && Opponent.FinalHP <= 0 || MaximumSelfFinalHP != -1
                && SelfCreature.FinalHP > Convert.ToUInt32(MaximumSelfFinalHP) || RequiresUndamagedOpponent && Opponent.AttackDamageReceived > 0)
            {
                return null;
            }

            if (AfterRegeneration)
            {
                if (Target == Targets.Self || Target == Targets.Both)
                {
                    Context.ScheduleDeathAfterRegeneration(SelfCreature, SelfCreature, AnimationPath, RequiresLivingSelfCreature);
                }

                if (Target == Targets.Opponent || Target == Targets.Both)
                {
                    Context.ScheduleDeathAfterRegeneration(SelfCreature, Opponent, AnimationPath, RequiresLivingSelfCreature);
                }

                return "Awaiting regeneration";
            }

            BattleCreatureInfo Victim = Opponent;
            if (Target == Targets.Self || (Target == Targets.Both && Opponent.FinalHP <= 0))
            {
                Victim = SelfCreature;
            }

            if (Target == Targets.Self || Target == Targets.Both)
            {
                SelfCreature.InstantKill();
            }

            if (Target == Targets.Opponent || Target == Targets.Both)
            {
                Opponent.InstantKill();
            }

            if (!string.IsNullOrEmpty(AnimationPath))
            {
                Context.QueueBattleAnimation(Victim, AnimationPath);
            }

            ActionPanelBattleDefenderDefeatedPhase.DestroyDeadCreatures(Params.Map);

            return "Destroyed " + Target;
        }

        protected override BaseEffect DoCopy()
        {
            DestroyBattleCreatureEffect Copy = new DestroyBattleCreatureEffect(Params);
            Copy.DoCopyMembers(this);
            return Copy;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DestroyBattleCreatureEffect Source = (DestroyBattleCreatureEffect)Copy;

            Target = Source.Target;
            AfterRegeneration = Source.AfterRegeneration;
            RequiresLivingSelfCreature = Source.RequiresLivingSelfCreature;
            RequiresUndamagedOpponent = Source.RequiresUndamagedOpponent;
            MaximumSelfFinalHP = Source.MaximumSelfFinalHP;
            AnimationPath = Source.AnimationPath;
        }

        #region Properties

        [Category("Effects")]
        [Description("The combatant or combatants to destroy.")]
        [DefaultValue(Targets.Self)]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [Category("Effects")]
        [Description("Destroy the selected combatants after regeneration.")]
        [DefaultValue(false)]
        public bool AfterRegeneration
        {
            get
            {
                return _AfterRegeneration;
            }
            set
            {
                _AfterRegeneration = value;
            }
        }

        [Category("Effects")]
        [Description("Require the creature using the effect to be alive.")]
        [DefaultValue(false)]
        public bool RequiresLivingSelfCreature
        {
            get
            {
                return _RequiresLivingSelfCreature;
            }
            set
            {
                _RequiresLivingSelfCreature = value;
            }
        }

        [Category("Effects")]
        [Description("Require the opponent to have taken no attack damage.")]
        [DefaultValue(false)]
        public bool RequiresUndamagedOpponent
        {
            get
            {
                return _RequiresUndamagedOpponent;
            }
            set
            {
                _RequiresUndamagedOpponent = value;
            }
        }

        [Category("Effects")]
        [Description("The maximum remaining HP of the creature using the effect. Use -1 for no maximum.")]
        [DefaultValue(-1)]
        public int MaximumSelfFinalHP
        {
            get
            {
                return _MaximumSelfFinalHP;
            }
            set
            {
                _MaximumSelfFinalHP = value;
            }
        }

        [Category("Presentation")]
        [Description("The animation played when a combatant is destroyed.")]
        [DefaultValue("Sorcerer Street/Creature Destruction Ability 3D")]
        public string AnimationPath
        {
            get
            {
                return _AnimationPath;
            }
            set
            {
                _AnimationPath = value;
            }
        }

        #endregion
    }
}
