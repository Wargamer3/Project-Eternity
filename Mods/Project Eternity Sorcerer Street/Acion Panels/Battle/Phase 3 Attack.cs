using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using static ProjectEternity.GameScreens.SorcererStreetScreen.BattleAttackRules;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelBattleAttackPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleAttackPhase";
        public static bool PlayAnimations = true;
        private BattleAttackSequence AttackSequence;
        public BattleCreatureInfo FirstAttacker;
        public BattleCreatureInfo SecondAttacker;
        private readonly Queue<AttackPresentation> PendingAttackAnimations;

        public sealed class AttackPresentation
        {
            public readonly BattleCreatureInfo TargetCreature;
            public readonly string AnimationPath;

            public AttackPresentation(BattleCreatureInfo TargetCreature, string AnimationPath)
            {
                this.TargetCreature = TargetCreature;
                this.AnimationPath = AnimationPath;
            }
        }

        public ActionPanelBattleAttackPhase(SorcererStreetMap Map, BattleContent BattleAssets)
            : base(Map, PanelName, BattleAssets)
        {
            PendingAttackAnimations = new Queue<AttackPresentation>();
        }

        public override void OnSelect()
        {
            StartAttackSequence();
            ActionPanelSorcererStreet AttackerActivationScreen = FirstAttacker.Creature.ActivateInBattle(Map, Map.ListPlayer.IndexOf(FirstAttacker.Owner));
            ActionPanelSorcererStreet DefenderActivationScreen = SecondAttacker.Creature.ActivateInBattle(Map, Map.ListPlayer.IndexOf(SecondAttacker.Owner));
            if (PlayAnimations && DefenderActivationScreen != null)
            {
                AddToPanelListAndSelect(DefenderActivationScreen);
            }

            if (PlayAnimations && AttackerActivationScreen != null)
            {
                AddToPanelListAndSelect(AttackerActivationScreen);
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!HasFinishedUpdatingBars(gameTime, Map.GlobalSorcererStreetBattleContext))
            {
                return;
            }

            if (PendingAttackAnimations.Count > 0)
            {
                StartNextAttackAnimation();
                return;
            }

            if (Map.GlobalSorcererStreetBattleContext.AbilityPlayback.Update(gameTime, Map.Content))
            {
                return;
            }

            if (AttackSequence.TryGetNextAttack(out BattleCreatureInfo Attacker, out BattleCreatureInfo Defender))
            {
                ExecuteAttack(Attacker, Defender);
                return;
            }

            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelBattleResultPhase(Map, BattleAssets));
        }

        private void StartAttackSequence()
        {
            AttackSequence = new BattleAttackSequence(Map.GlobalSorcererStreetBattleContext);
            FirstAttacker = AttackSequence.FirstAttacker;
            SecondAttacker = AttackSequence.SecondAttacker;
        }

        public void ExecuteFirstAttack()
        {
            ExecuteAttack(FirstAttacker, SecondAttacker);
        }

        public void ExecuteCounterAttack()
        {
            ExecuteAttack(SecondAttacker, FirstAttacker);
        }

        public static string GetPenetrationAnimationPath(BattleCreatureInfo Defender, SorcererStreetBattleContext Context = null)
        {
            string LandType = null;
            if (Context != null && Context.ActiveTerrain != null && Defender == Context.DefenderCreature)
            {
                LandType = Context.TerrainHolder.ListTerrainType[Context.ActiveTerrain.TerrainTypeIndex];
            }

            switch (LandType)
            {
                case TerrainSorcererStreet.FireElement:
                    return "Sorcerer Street/Penetration 421 Ability 3D";

                case TerrainSorcererStreet.WaterElement:
                    return "Sorcerer Street/Penetration 420 Ability 3D";

                case TerrainSorcererStreet.EarthElement:
                    return "Sorcerer Street/Penetration 419 Ability 3D";

                case TerrainSorcererStreet.AirElement:
                    return "Sorcerer Street/Penetration 422 Ability 3D";

                case TerrainSorcererStreet.MultiElement:
                case "Multi-Element":
                case TerrainSorcererStreet.MorphElement:
                    return "Sorcerer Street/Penetration 424 Ability 3D";

                default:
                    return "Sorcerer Street/Penetration 423 Ability 3D";
            }
        }

        public static List<AttackPresentation> GetAttackPresentation(BattleCreatureInfo Attacker, BattleCreatureInfo Defender, SorcererStreetBattleContext Context = null)
        {
            List<AttackPresentation> ListAttackPresentation = new List<AttackPresentation>();
            if (Attacker.ConfusionDamage > 0)
            {
                foreach (string AnimationPath in Attacker.GetAttackAnimationPaths())
                {
                    ListAttackPresentation.Add(new AttackPresentation(Attacker, AnimationPath));
                }
            }

            if (Attacker.AttackCancelledByConfusion)
            {
                return ListAttackPresentation;
            }

            if (Attacker.DamageWasCritical)
            {
                ListAttackPresentation.Add(new AttackPresentation(Attacker, "Sorcerer Street/Critical Hit Ability 3D"));
            }

            if (Attacker.DamageWasPenetrating)
            {
                ListAttackPresentation.Add(new AttackPresentation(Defender, GetPenetrationAnimationPath(Defender, Context)));
            }

            bool HasDefense = Attacker.AttackWasNeutralized || Attacker.DamageNeutralizedByOpponent > 0 || Attacker.DamageReflectedByOpponent > 0;
            if (HasDefense)
            {
                ListAttackPresentation.Add(new AttackPresentation(Defender, "Sorcerer Street/Defense Ability 3D"));
            }

            if (Defender.DamageReceived > 0 || !HasDefense)
            {
                foreach (string AnimationPath in Attacker.GetAttackAnimationPaths())
                {
                    ListAttackPresentation.Add(new AttackPresentation(Defender, AnimationPath));
                }
            }

            if (Attacker.DamageReflectedByOpponent > 0)
            {
                foreach (string AnimationPath in Attacker.GetAttackAnimationPaths())
                {
                    ListAttackPresentation.Add(new AttackPresentation(Attacker, AnimationPath));
                }
            }

            return ListAttackPresentation;
        }

        private void ExecuteAttack(BattleCreatureInfo Attacker, BattleCreatureInfo Defender)
        {
            if (ApplyAttack(Attacker, Defender, Map.GlobalSorcererStreetBattleContext))
            {
                ShowAttack(Attacker, Defender);
            }
        }

        private void ShowAttack(BattleCreatureInfo Attacker, BattleCreatureInfo Defender)
        {
            if (PlayAnimations && !Map.IsServer)
            {
                foreach (AttackPresentation ActivePresentation in GetAttackPresentation(Attacker, Defender, Map.GlobalSorcererStreetBattleContext))
                {
                    PendingAttackAnimations.Enqueue(ActivePresentation);
                }

                StartNextAttackAnimation();
            }
        }

        private void StartNextAttackAnimation()
        {
            AttackPresentation PendingAnimation = PendingAttackAnimations.Peek();
            ActionPanelBattleAttackAnimationPhase AnimationPanel = new ActionPanelBattleAttackAnimationPhase(Map, PendingAnimation.TargetCreature, PendingAnimation.AnimationPath, PendingAnimation.TargetCreature == Map.GlobalSorcererStreetBattleContext.DefenderCreature);
            AnimationPanel.OnSelect();
            AddToPanelList(AnimationPanel);
            PendingAttackAnimations.Dequeue();
        }

        protected override void OnCancelPanel()
        {
            PendingAttackAnimations.Clear();
        }

        public override void DoRead(ByteReader BR)
        {
            ReadPlayerInfo(BR, Map);
            StartAttackSequence();
        }

        public override void DoWrite(ByteWriter BW)
        {
            WritePlayerInfo(BW, Map);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBattleAttackPhase(Map, BattleAssets);
        }
    }
}
