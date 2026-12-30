using Godot;

namespace CronicasTresDeidades;

public interface IDamageable
{
    void TakeDamage(int amount, Vector2 knockback);
}