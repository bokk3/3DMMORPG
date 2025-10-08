using UnityEngine;
using Mirror;
using System.Collections;

namespace MMORPG.Combat
{
    [System.Serializable]
    public abstract class Ability
    {
        public string abilityName;
        public string description;
        public int manaCost;
        public float cooldown;
        public float castTime;
        public float range;
        public Sprite icon;
        public AbilityType abilityType;
        
        public abstract void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition);
    }
    
    public enum AbilityType
    {
        Damage,
        Heal,
        Buff,
        Debuff,
        Utility,
        Movement
    }
    
    // WARRIOR ABILITIES
    [System.Serializable]
    public class SwordStrike : Ability
    {
        public SwordStrike()
        {
            abilityName = "Sword Strike";
            description = "A powerful sword attack that deals 150% weapon damage";
            manaCost = 10;
            cooldown = 3f;
            castTime = 0.3f;
            range = 2f;
            abilityType = AbilityType.Damage;
        }
        
        public override void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition)
        {
            if (target != null)
            {
                int damage = Mathf.RoundToInt(caster.stats.attackPower * 1.5f);
                caster.ApplyDamage(target, damage, DamageType.Physical, abilityName);
            }
        }
    }
    
    [System.Serializable]
    public class ShieldBash : Ability
    {
        public ShieldBash()
        {
            abilityName = "Shield Bash";
            description = "Bash enemy with shield, dealing damage and stunning for 2 seconds";
            manaCost = 15;
            cooldown = 8f;
            castTime = 0.5f;
            range = 2f;
            abilityType = AbilityType.Damage;
        }
        
        public override void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition)
        {
            if (target != null)
            {
                int damage = Mathf.RoundToInt(caster.stats.attackPower * 0.8f);
                caster.ApplyDamage(target, damage, DamageType.Physical, abilityName);
                
                // Apply stun effect
                CombatSystem targetCombat = target.GetComponent<CombatSystem>();
                if (targetCombat != null)
                {
                    caster.StartCoroutine(ApplyStun(targetCombat, 2f));
                }
            }
        }
        
        private IEnumerator ApplyStun(CombatSystem target, float duration)
        {
            CombatState originalState = target.currentState;
            target.currentState = CombatState.Stunned;
            yield return new WaitForSeconds(duration);
            if (target.currentState == CombatState.Stunned)
            {
                target.currentState = originalState;
            }
        }
    }
    
    [System.Serializable]
    public class BattleRage : Ability
    {
        public BattleRage()
        {
            abilityName = "Battle Rage";
            description = "Increase attack speed and damage by 50% for 10 seconds";
            manaCost = 25;
            cooldown = 30f;
            castTime = 1f;
            range = 0f;
            abilityType = AbilityType.Buff;
        }
        
        public override void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition)
        {
            caster.StartCoroutine(ApplyBattleRage(caster, 10f));
        }
        
        private IEnumerator ApplyBattleRage(CombatSystem caster, float duration)
        {
            float originalAttackSpeed = caster.stats.attackSpeed;
            int originalAttackPower = caster.stats.attackPower;
            
            caster.stats.attackSpeed *= 1.5f;
            caster.stats.attackPower = Mathf.RoundToInt(caster.stats.attackPower * 1.5f);
            
            yield return new WaitForSeconds(duration);
            
            caster.stats.attackSpeed = originalAttackSpeed;
            caster.stats.attackPower = originalAttackPower;
        }
    }
    
    [System.Serializable]
    public class Whirlwind : Ability
    {
        public Whirlwind()
        {
            abilityName = "Whirlwind";
            description = "Spin attack that hits all enemies within 3 meters";
            manaCost = 30;
            cooldown = 12f;
            castTime = 0.8f;
            range = 3f;
            abilityType = AbilityType.Damage;
        }
        
        public override void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition)
        {
            // Find all enemies in range
            Collider[] colliders = Physics.OverlapSphere(caster.transform.position, range);
            
            foreach (Collider col in colliders)
            {
                NetworkIdentity enemy = col.GetComponent<NetworkIdentity>();
                if (enemy != null && enemy != caster.netIdentity)
                {
                    CombatSystem enemyCombat = enemy.GetComponent<CombatSystem>();
                    if (enemyCombat != null && !enemyCombat.stats.isDead)
                    {
                        int damage = Mathf.RoundToInt(caster.stats.attackPower * 1.2f);
                        caster.ApplyDamage(enemy, damage, DamageType.Physical, abilityName);
                    }
                }
            }
        }
    }
    
    // MAGE ABILITIES
    [System.Serializable]
    public class Fireball : Ability
    {
        public Fireball()
        {
            abilityName = "Fireball";
            description = "Launch a fireball that deals magic damage";
            manaCost = 20;
            cooldown = 2f;
            castTime = 1.5f;
            range = 10f;
            abilityType = AbilityType.Damage;
        }
        
        public override void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition)
        {
            if (target != null)
            {
                int damage = Mathf.RoundToInt(caster.stats.magicPower * 2f);
                caster.ApplyDamage(target, damage, DamageType.Magical, abilityName);
            }
        }
    }
    
    [System.Serializable]
    public class Lightning : Ability
    {
        public Lightning()
        {
            abilityName = "Lightning Bolt";
            description = "Instant lightning strike with high critical chance";
            manaCost = 25;
            cooldown = 4f;
            castTime = 0.5f;
            range = 12f;
            abilityType = AbilityType.Damage;
        }
        
        public override void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition)
        {
            if (target != null)
            {
                // Temporarily increase crit chance for this attack
                float originalCrit = caster.stats.criticalChance;
                caster.stats.criticalChance = 0.5f; // 50% crit chance
                
                int damage = Mathf.RoundToInt(caster.stats.magicPower * 1.8f);
                caster.ApplyDamage(target, damage, DamageType.Magical, abilityName);
                
                caster.stats.criticalChance = originalCrit;
            }
        }
    }
    
    [System.Serializable]
    public class MagicShield : Ability
    {
        public MagicShield()
        {
            abilityName = "Magic Shield";
            description = "Create a shield that absorbs 200 damage for 15 seconds";
            manaCost = 35;
            cooldown = 20f;
            castTime = 1f;
            range = 0f;
            abilityType = AbilityType.Buff;
        }
        
        public override void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition)
        {
            caster.StartCoroutine(ApplyMagicShield(caster, 200, 15f));
        }
        
        private IEnumerator ApplyMagicShield(CombatSystem caster, int shieldAmount, float duration)
        {
            int originalDefense = caster.stats.defense;
            int originalMagicRes = caster.stats.magicResistance;
            
            caster.stats.defense += shieldAmount / 10;
            caster.stats.magicResistance += shieldAmount / 10;
            
            yield return new WaitForSeconds(duration);
            
            caster.stats.defense = originalDefense;
            caster.stats.magicResistance = originalMagicRes;
        }
    }
    
    [System.Serializable]
    public class Teleport : Ability
    {
        public Teleport()
        {
            abilityName = "Teleport";
            description = "Instantly teleport to target location";
            manaCost = 40;
            cooldown = 15f;
            castTime = 0.3f;
            range = 8f;
            abilityType = AbilityType.Movement;
        }
        
        public override void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition)
        {
            // Validate teleport position
            if (Vector3.Distance(caster.transform.position, targetPosition) <= range)
            {
                caster.transform.position = targetPosition;
            }
        }
    }
    
    // ARCHER ABILITIES
    [System.Serializable]
    public class PowerShot : Ability
    {
        public PowerShot()
        {
            abilityName = "Power Shot";
            description = "Charged arrow that deals 200% weapon damage";
            manaCost = 15;
            cooldown = 4f;
            castTime = 1f;
            range = 15f;
            abilityType = AbilityType.Damage;
        }
        
        public override void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition)
        {
            if (target != null)
            {
                int damage = Mathf.RoundToInt(caster.stats.attackPower * 2f);
                caster.ApplyDamage(target, damage, DamageType.Physical, abilityName);
            }
        }
    }
    
    [System.Serializable]
    public class MultiShot : Ability
    {
        public MultiShot()
        {
            abilityName = "Multi Shot";
            description = "Fire 3 arrows at once in a cone";
            manaCost = 25;
            cooldown = 8f;
            castTime = 0.8f;
            range = 12f;
            abilityType = AbilityType.Damage;
        }
        
        public override void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition)
        {
            // Find enemies in cone area
            Vector3 forward = (targetPosition - caster.transform.position).normalized;
            Collider[] colliders = Physics.OverlapSphere(caster.transform.position, range);
            
            int hitCount = 0;
            foreach (Collider col in colliders)
            {
                if (hitCount >= 3) break;
                
                NetworkIdentity enemy = col.GetComponent<NetworkIdentity>();
                if (enemy != null && enemy != caster.netIdentity)
                {
                    Vector3 dirToEnemy = (enemy.transform.position - caster.transform.position).normalized;
                    float angle = Vector3.Angle(forward, dirToEnemy);
                    
                    if (angle <= 45f) // 90 degree cone
                    {
                        int damage = Mathf.RoundToInt(caster.stats.attackPower * 0.8f);
                        caster.ApplyDamage(enemy, damage, DamageType.Physical, abilityName);
                        hitCount++;
                    }
                }
            }
        }
    }
    
    [System.Serializable]
    public class TrapArrow : Ability
    {
        public TrapArrow()
        {
            abilityName = "Trap Arrow";
            description = "Create an explosive trap at target location";
            manaCost = 30;
            cooldown = 12f;
            castTime = 1.2f;
            range = 10f;
            abilityType = AbilityType.Utility;
        }
        
        public override void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition)
        {
            // Create trap GameObject (would need trap prefab)
            caster.StartCoroutine(CreateTrap(caster, targetPosition, 10f));
        }
        
        private IEnumerator CreateTrap(CombatSystem caster, Vector3 position, float duration)
        {
            // Wait for trap to be triggered or expire
            float timer = 0f;
            while (timer < duration)
            {
                // Check for enemies near trap
                Collider[] colliders = Physics.OverlapSphere(position, 2f);
                foreach (Collider col in colliders)
                {
                    NetworkIdentity enemy = col.GetComponent<NetworkIdentity>();
                    if (enemy != null && enemy != caster.netIdentity)
                    {
                        // Trap triggered - explode
                        int damage = Mathf.RoundToInt(caster.stats.attackPower * 1.5f);
                        caster.ApplyDamage(enemy, damage, DamageType.Physical, abilityName);
                        yield break;
                    }
                }
                
                timer += 0.1f;
                yield return new WaitForSeconds(0.1f);
            }
        }
    }
    
    [System.Serializable]
    public class EagleEye : Ability
    {
        public EagleEye()
        {
            abilityName = "Eagle Eye";
            description = "Increase critical chance and range by 100% for 8 seconds";
            manaCost = 20;
            cooldown = 25f;
            castTime = 0.5f;
            range = 0f;
            abilityType = AbilityType.Buff;
        }
        
        public override void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition)
        {
            caster.StartCoroutine(ApplyEagleEye(caster, 8f));
        }
        
        private IEnumerator ApplyEagleEye(CombatSystem caster, float duration)
        {
            float originalCrit = caster.stats.criticalChance;
            float originalRange = caster.attackRange;
            
            caster.stats.criticalChance *= 2f;
            caster.attackRange *= 2f;
            
            yield return new WaitForSeconds(duration);
            
            caster.stats.criticalChance = originalCrit;
            caster.attackRange = originalRange;
        }
    }
    
    // ROGUE ABILITIES
    [System.Serializable]
    public class Backstab : Ability
    {
        public Backstab()
        {
            abilityName = "Backstab";
            description = "Attack from behind for 300% damage and guaranteed critical";
            manaCost = 20;
            cooldown = 6f;
            castTime = 0.2f;
            range = 2f;
            abilityType = AbilityType.Damage;
        }
        
        public override void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition)
        {
            if (target != null)
            {
                // Check if attacking from behind
                Vector3 targetForward = target.transform.forward;
                Vector3 attackDirection = (target.transform.position - caster.transform.position).normalized;
                float angle = Vector3.Angle(targetForward, attackDirection);
                
                int damage = Mathf.RoundToInt(caster.stats.attackPower * (angle > 90f ? 3f : 1.5f));
                
                // Force critical if from behind
                float originalCrit = caster.stats.criticalChance;
                if (angle > 90f) caster.stats.criticalChance = 1f;
                
                caster.ApplyDamage(target, damage, DamageType.Physical, abilityName);
                
                caster.stats.criticalChance = originalCrit;
            }
        }
    }
    
    [System.Serializable]
    public class PoisonBlade : Ability
    {
        public PoisonBlade()
        {
            abilityName = "Poison Blade";
            description = "Next 3 attacks apply poison (10 damage per second for 5 seconds)";
            manaCost = 25;
            cooldown = 15f;
            castTime = 0.5f;
            range = 0f;
            abilityType = AbilityType.Buff;
        }
        
        public override void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition)
        {
            // Would need to implement poison effect system
            caster.StartCoroutine(ApplyPoisonBlade(caster, 3));
        }
        
        private IEnumerator ApplyPoisonBlade(CombatSystem caster, int attackCount)
        {
            // This would require extending the combat system to track attack modifiers
            yield return null;
        }
    }
    
    [System.Serializable]
    public class Stealth : Ability
    {
        public Stealth()
        {
            abilityName = "Stealth";
            description = "Become invisible for 6 seconds or until attacking";
            manaCost = 30;
            cooldown = 20f;
            castTime = 0.3f;
            range = 0f;
            abilityType = AbilityType.Utility;
        }
        
        public override void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition)
        {
            caster.StartCoroutine(ApplyStealth(caster, 6f));
        }
        
        private IEnumerator ApplyStealth(CombatSystem caster, float duration)
        {
            // Make player semi-transparent and harder to target
            Renderer[] renderers = caster.GetComponentsInChildren<Renderer>();
            foreach (Renderer r in renderers)
            {
                Color color = r.material.color;
                color.a = 0.3f;
                r.material.color = color;
            }
            
            yield return new WaitForSeconds(duration);
            
            // Restore visibility
            foreach (Renderer r in renderers)
            {
                Color color = r.material.color;
                color.a = 1f;
                r.material.color = color;
            }
        }
    }
    
    [System.Serializable]
    public class ShadowStep : Ability
    {
        public ShadowStep()
        {
            abilityName = "Shadow Step";
            description = "Teleport behind target enemy";
            manaCost = 35;
            cooldown = 12f;
            castTime = 0.1f;
            range = 8f;
            abilityType = AbilityType.Movement;
        }
        
        public override void Execute(CombatSystem caster, NetworkIdentity target, Vector3 targetPosition)
        {
            if (target != null)
            {
                Vector3 behindTarget = target.transform.position - target.transform.forward * 2f;
                if (Vector3.Distance(caster.transform.position, behindTarget) <= range)
                {
                    caster.transform.position = behindTarget;
                    caster.transform.LookAt(target.transform.position);
                }
            }
        }
    }
}