using Godot;

namespace CronicasTresDeidades;

public partial class PlayerController : CharacterBody2D, IDamageable
{
    [Export] public float MoveSpeed = 240f;
    [Export] public float JumpVelocity = -420f;
    [Export] public float DashSpeed = 620f;
    [Export] public float DashDuration = 0.16f;
    [Export] public float AttackDuration = 0.18f;
    [Export] public float AttackCooldown = 0.28f;
    [Export] public int AttackDamage = 1;
    [Export] public float KnockbackStrength = 260f;
    [Export] public float HitStunDuration = 0.16f;
    [Export] public float InvulnerabilityDuration = 0.7f;
    [Export] public float AttackRange = 72f;
    [Export] public float AttackHeight = 56f;

    private float _dashTimer;
    private float _attackTimer;
    private float _attackCooldownTimer;
    private float _hitStunTimer;
    private float _invulnerabilityTimer;
    private int _facing = 1;
    private bool _dead;
    private Area2D _attackHitbox = null!;
    private CollisionShape2D _attackShape = null!;
    private GameState _gameState = null!;

    public override void _Ready()
    {
        _gameState = GetNode<GameState>("/root/GameState");
        CreateAttackHitbox();
    }


    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Vector2 velocity = Velocity;

        _attackCooldownTimer = Mathf.Max(0f, _attackCooldownTimer - dt);
        _invulnerabilityTimer = Mathf.Max(0f, _invulnerabilityTimer - dt);

        if (_dead)
        {
            Velocity = Vector2.Zero;
            MoveAndSlide();
            return;
        }

        if (_hitStunTimer > 0f)
        {
            _hitStunTimer -= dt;
            velocity += GetGravity() * dt;
        }
        else if (_dashTimer > 0f)
        {
            _dashTimer -= dt;
            velocity.X = _facing * DashSpeed;
            velocity.Y = 0f;
        }
        else if (_attackTimer > 0f)
        {
            _attackTimer -= dt;
            velocity.X = Mathf.MoveToward(velocity.X, 0f, MoveSpeed * 8f * dt);
            if (_attackTimer <= 0f)
            {
                _attackHitbox.Monitoring = false;
            }
        }
        else
        {
            float direction = Input.GetAxis("move_left", "move_right");
            if (direction != 0f)
            {
                _facing = direction > 0f ? 1 : -1;
                velocity.X = direction * MoveSpeed;
            }
            else
            {
                velocity.X = Mathf.MoveToward(velocity.X, 0f, MoveSpeed * 10f * dt);
            }

            if (!IsOnFloor())
            {
                velocity += GetGravity() * dt;
            }
            else if (Input.IsActionJustPressed("jump"))
            {
                velocity.Y = JumpVelocity;
            }

            if (Input.IsActionJustPressed("dash") && _gameState.IsDashUnlocked)
            {
                _dashTimer = DashDuration;
            }
            else if (Input.IsActionJustPressed("attack") && _attackCooldownTimer <= 0f)
            {
                BeginAttack();
            }
        }

        Velocity = velocity;
        MoveAndSlide();
    }

    public void TakeDamage(int amount, Vector2 knockback)
    {
        if (_invulnerabilityTimer > 0f || _dead)
        {
            return;
        }

        _gameState.TakeDamage(amount);
        _hitStunTimer = HitStunDuration;
        _invulnerabilityTimer = InvulnerabilityDuration;
        _attackTimer = 0f;
        _attackHitbox.Monitoring = false;
        Velocity = knockback.Normalized() * KnockbackStrength;

        if (_gameState.CurrentHp <= 0)
        {
            _dead = true;
        }
    }

    private void BeginAttack()
    {
        _attackTimer = AttackDuration;
        _attackCooldownTimer = AttackCooldown;
        _attackShape.Position = new Vector2(_facing * AttackRange * 0.5f, 0f);
        _attackShape.Shape = new RectangleShape2D
        {
            Size = new Vector2(AttackRange, AttackHeight)
        };
        _attackHitbox.Monitoring = true;
    }

    private void CreateAttackHitbox()
    {
        _attackHitbox = new Area2D
        {
            Name = "AttackHitbox",
            Monitoring = false,
            Monitorable = false,
            CollisionLayer = 0,
            CollisionMask = 2
        };
        _attackShape = new CollisionShape2D
        {
            Name = "AttackShape"
        };
        _attackHitbox.AddChild(_attackShape);
        AddChild(_attackHitbox);
        _attackHitbox.BodyEntered += OnAttackBodyEntered;
    }

    private void OnAttackBodyEntered(Node2D body)
    {
        if (body is IDamageable damageable && body != this)
        {
            Vector2 knockback = new(_facing, -0.15f);
            damageable.TakeDamage(AttackDamage, knockback);
        }
    }
}