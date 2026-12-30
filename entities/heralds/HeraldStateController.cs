using Godot;

namespace CronicasTresDeidades;

public partial class HeraldStateController : CharacterBody2D, IDamageable
{
    public enum HeraldState { Idle, Patrol, Telegraph, Attack, Recover }

    [Export] public int MaxHp = 100;
    [Export] public float PatrolSpeed = 90f;

    private int _hp;
    private HeraldState _state = HeraldState.Idle;

    public override void _Ready()
    {
        _hp = MaxHp;
        _state = HeraldState.Patrol;
    }

    public void TakeDamage(int amount, Vector2 knockback)
    {
        _hp = Mathf.Max(0, _hp - amount);
        Velocity += knockback;
        GD.Print($"Heraldo recibió {amount} de daño. HP restante: {_hp}");

        if (_hp == 0)
        {
            QueueFree();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_state == HeraldState.Patrol)
        {
            Velocity = new Vector2(PatrolSpeed, Velocity.Y);
            MoveAndSlide();
        }
    }
}