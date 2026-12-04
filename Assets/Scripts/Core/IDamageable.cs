public enum Team { Player, Enemy }

// Anything that can be hit by a bullet. Bullets only damage targets from the other team.
public interface IDamageable
{
    Team Team { get; }
    void TakeDamage(int amount);
}
