using UnityEngine;

namespace FroggedUp
{
    /// <summary>What a brain can see and use.</summary>
    public class EnemyWorld
    {
        public Arena Arena { get; }
        public PlayerMotor Player { get; }
        public PlayerHealth Health { get; }
        public EnemySystem Enemies { get; }

        public EnemyWorld(Arena arena, PlayerMotor player, PlayerHealth health, EnemySystem enemies)
        {
            Arena = arena;
            Player = player;
            Health = health;
            Enemies = enemies;
        }
    }

    /// <summary>Optional behaviour of a special bug. Replaces the simple walking and biting of the swarm.</summary>
    public abstract class EnemyBrain : MonoBehaviour
    {
        public abstract void Begin(Enemy self, EnemyWorld world);
        public abstract void Tick(float deltaTime);
        /// <summary>The bug died or left the pond.</summary>
        public virtual void End() { }
        /// <summary>1 = full damage.</summary>
        /// <param name="direction">Where the hit goes.</param>
        public virtual float GetDamageFactor(AttackKind kind, Vector3 direction) => 1;
        /// <summary>Whether the hit bounces off armour.</summary>
        public virtual bool IsBlocked(AttackKind kind, Vector3 direction) => false;
    }
}
