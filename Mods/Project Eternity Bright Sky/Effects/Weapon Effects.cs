using System;
using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The special powers a weapon of Dark Cloud 2 can have, and the moments of the fight at which those of a weapon run.
    /// </summary>
    public class WeaponEffects
    {
        private readonly DarkCloud2EffectParams Params;
        private readonly Dictionary<string, WeaponEffect> DicEffectByName;

        public WeaponEffects(List<string> ListLoadError)
        {
            Params = new DarkCloud2EffectParams();
            DicEffectByName = new Dictionary<string, WeaponEffect>();
            if (!Directory.Exists(BrightSky2Content.WeaponEffectsPath))
            {
                ListLoadError.Add("Missing " + BrightSky2Content.WeaponEffectsPath);
                return;
            }

            string[] ArrayFilePath = Directory.GetFiles(BrightSky2Content.WeaponEffectsPath, "*" + WeaponEffect.FileExtension);
            Array.Sort(ArrayFilePath, StringComparer.Ordinal);
            foreach (string EffectFilePath in ArrayFilePath)
            {
                WeaponEffect LoadedEffect = new WeaponEffect(EffectFilePath, Params);
                DicEffectByName.Add(LoadedEffect.Name, LoadedEffect);
            }
        }

        /// <summary>
        /// The effects of these names, in the order of their icons, those without an icon last.
        /// </summary>
        public List<WeaponEffect> GetEffects(List<string> ListEffectName)
        {
            List<WeaponEffect> ListEffect = new List<WeaponEffect>();
            foreach (string EffectName in ListEffectName)
            {
                WeaponEffect NamedEffect;
                if (!DicEffectByName.TryGetValue(EffectName, out NamedEffect))
                {
                    continue;
                }

                int Place = 0;
                while (Place < ListEffect.Count && IsBefore(ListEffect[Place], NamedEffect))
                {
                    ++Place;
                }

                ListEffect.Insert(Place, NamedEffect);
            }

            return ListEffect;
        }

        private static bool IsBefore(WeaponEffect First, WeaponEffect Second)
        {
            if (Second.IconIndex == WeaponEffect.NoIcon)
            {
                return true;
            }

            return First.IconIndex != WeaponEffect.NoIcon && First.IconIndex <= Second.IconIndex;
        }

        /// <summary>
        /// CheckWeaponAttribute: the effects of both, each once, without those of the weapon and of the part that cancel each other out.
        /// </summary>
        public List<string> JoinEffects(List<string> ListWeaponEffectName, List<string> ListPartEffectName)
        {
            List<string> ListJoinedName = new List<string>(ListWeaponEffectName);
            List<string> ListAddedName = new List<string>(ListPartEffectName);
            foreach (WeaponEffect OwnEffect in GetEffects(ListWeaponEffectName))
            {
                if (ListAddedName.Remove(OwnEffect.OppositeName))
                {
                    ListJoinedName.Remove(OwnEffect.Name);
                }
            }

            foreach (string AddedName in ListAddedName)
            {
                if (!ListJoinedName.Contains(AddedName))
                {
                    ListJoinedName.Add(AddedName);
                }
            }

            return ListJoinedName;
        }

        /// <summary>
        /// Whether both lists hold the same effects, in any order.
        /// </summary>
        public static bool AreSame(List<string> ListFirstName, List<string> ListSecondName)
        {
            if (ListFirstName.Count != ListSecondName.Count)
            {
                return false;
            }

            foreach (string FirstName in ListFirstName)
            {
                if (!ListSecondName.Contains(FirstName))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// SetDamageParam: a blow or a shot starts and takes the powers of its weapon.
        /// </summary>
        public void StartAttack(ActionCharacter User, ActionCollisionPrimitive Hit, List<string> ListEffectName)
        {
            Hit.ListEffectName.AddRange(ListEffectName);
            Params.GlobalContext.User = User;
            Params.GlobalContext.Hit = Hit;
            Activate(ListEffectName, DarkCloud2Requirement.AttackName);
        }

        /// <summary>
        /// CMonsterMan::CheckDamage: the hit hurts a monster. Returns the damage its powers make of it.
        /// </summary>
        public float HurtMonster(ActionMonsters Monsters, ActionMonster Target, ActionCollisionPrimitive Hit, float Damage)
        {
            SetTarget(Monsters, Target, Hit);
            Params.GlobalContext.Damage = Damage;
            Activate(Hit.ListEffectName, DarkCloud2Requirement.HitName);
            Activate(Hit.ListEffectName, DarkCloud2Requirement.DamageDealtName);
            return Params.GlobalContext.Damage;
        }

        public void DefeatMonster(ActionMonsters Monsters, ActionMonster Target, ActionCollisionPrimitive Hit)
        {
            SetTarget(Monsters, Target, Hit);
            Activate(Hit.ListEffectName, DarkCloud2Requirement.MonsterDefeatedName);
        }

        /// <summary>
        /// The WHP a weapon really loses.
        /// </summary>
        public float GetWear(ActionCharacter User, List<string> ListEffectName, float Wear)
        {
            Params.GlobalContext.User = User;
            Params.GlobalContext.Wear = Wear;
            Activate(ListEffectName, DarkCloud2Requirement.WearName);
            return Params.GlobalContext.Wear;
        }

        /// <summary>
        /// StatusParamStep: a tick with these weapons in hand; a power both have runs once.
        /// </summary>
        public void StepHeld(ActionCharacter User, OwnedWeapon FirstWeapon, OwnedWeapon SecondWeapon)
        {
            Params.GlobalContext.User = User;
            if (FirstWeapon != null)
            {
                Activate(FirstWeapon.ListEffectName, DarkCloud2Requirement.HeldName);
            }

            if (SecondWeapon == null)
            {
                return;
            }

            foreach (string EffectName in SecondWeapon.ListEffectName)
            {
                if (FirstWeapon == null || !FirstWeapon.ListEffectName.Contains(EffectName))
                {
                    Activate(EffectName, DarkCloud2Requirement.HeldName);
                }
            }
        }

        private void SetTarget(ActionMonsters Monsters, ActionMonster Target, ActionCollisionPrimitive Hit)
        {
            Params.GlobalContext.Monsters = Monsters;
            Params.GlobalContext.User = Monsters.Player;
            Params.GlobalContext.Target = Target;
            Params.GlobalContext.Hit = Hit;
        }

        private void Activate(List<string> ListEffectName, string RequirementName)
        {
            foreach (string EffectName in ListEffectName)
            {
                Activate(EffectName, RequirementName);
            }
        }

        private void Activate(string EffectName, string RequirementName)
        {
            WeaponEffect NamedEffect;
            if (DicEffectByName.TryGetValue(EffectName, out NamedEffect))
            {
                NamedEffect.Activate(RequirementName);
            }
        }
    }
}
