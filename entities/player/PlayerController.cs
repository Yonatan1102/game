using System.Collections.Generic;
using Godot;

namespace CronicasTresDeidades;

public partial class PlayerController : CharacterBody2D
{
    [ExportGroup("Movimiento")]
    [Export] public float MoveSpeed = 260f;
    [Export] public float GroundAccel = 2600f;
    [Export] public float GroundDecel = 3000f;
    [Export] public float AirAccel = 1600f;
    [Export] public float AirDecel = 1100f;
    [Export] public float MaxFallSpeed = 760f;

    [ExportGroup("Salto")]
    [Export] public float JumpVelocity = -440f;
    [Export] public float JumpCutMultiplier = 0.5f;
    [Export] public float CoyoteTime = 0.10f;
    [Export] public float JumpBufferTime = 0.12f;

    [ExportGroup("Dash (Historia)")]
    [Export] public float DashSpeed = 640f;
    [Export] public float DashDuration = 0.16f;
    [Export] public float DashCooldown = 0.45f;

    [ExportGroup("Espada y Combo")]
    [Export] public float BaseSwordDamage = 10f;
    [Export] public float ThirdHitDamage = 12.5f;
    [Export] public float AttackDuration = 0.16f;
    [Export] public float AttackCooldown = 0.24f;
    [Export] public float ComboWindow = 0.65f;
    [Export] public float KnockbackForce = 180f;

    private Area2D? _swordHitbox;
    private readonly HashSet<ulong> _hitTargetsThisSwing = new();

    private int _facing = 1;
    private float _coyoteTimer;
    private float _jumpBufferTimer;

    private float _dashTimer;
    private float _dashCooldownTimer;

    private int _comboStep; // 0 = sin racha, 1 = tras 1er golpe, 2 = tras 2do golpe, 3 = remate (12.5)
    private float _comboResetTimer;
    private float _attackTimer;
    private float _attackCooldownTimer;
    private float _currentSwingDamage;

    public override void _Ready()
    {
        _swordHitbox = GetNodeOrNull<Area2D>("SwordHitbox");
        if (_swordHitbox != null)
        {
            _swordHitbox.Monitoring = false;
            _swordHitbox.BodyEntered += OnSwordHitboxBodyEntered;
            _swordHitbox.AreaEntered += OnSwordHitboxAreaEntered;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Vector2 velocity = Velocity;

        UpdateTimers(dt, ref velocity);

        if (_dashTimer > 0f)
        {
            velocity.X = _facing * DashSpeed;
            velocity.Y = 0f;
            Velocity = velocity;
            MoveAndSlide();
            return;
        }

        // Movimiento horizontal
        float inputX = Input.GetAxis("move_left", "move_right");
        if (!Mathf.IsZeroApprox(inputX) && _attackTimer <= 0f)
        {
            _facing = inputX > 0f ? 1 : -1;
        }

        float targetSpeedX = inputX * MoveSpeed;
        float accel = IsOnFloor()
            ? (!Mathf.IsZeroApprox(inputX) ? GroundAccel : GroundDecel)
            : (!Mathf.IsZeroApprox(inputX) ? AirAccel : AirDecel);

        velocity.X = Mathf.MoveToward(velocity.X, targetSpeedX, accel * dt);

        // Gravedad, coyote y jump buffer
        if (!IsOnFloor())
        {
            velocity.Y = Mathf.Min(MaxFallSpeed, velocity.Y + GetGravity().Y * dt);
        }

        if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
        {
            velocity.Y = JumpVelocity;
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
        }

        if (Input.IsActionJustReleased("jump") && velocity.Y < 0f)
        {
            velocity.Y *= JumpCutMultiplier;
        }

        // Dash solo si está desbloqueado en historia
        if (Input.IsActionJustPressed("dash") && _dashCooldownTimer <= 0f && IsDashUnlocked())
        {
            _dashTimer = DashDuration;
            _dashCooldownTimer = DashCooldown;
            velocity.Y = 0f;
        }

        // Ataque básico con combo (10 -> 10 -> 12.5)
        if (Input.IsActionJustPressed("attack") && _attackCooldownTimer <= 0f)
        {
            StartSwordAttack();
        }

        Velocity = velocity;
        MoveAndSlide();
    }

    private void UpdateTimers(float dt, ref Vector2 velocity)
    {
        if (IsOnFloor())
        {
            _coyoteTimer = CoyoteTime;
        }
        else
        {
            _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);
        }

        if (Input.IsActionJustPressed("jump"))
        {
            _jumpBufferTimer = JumpBufferTime;
        }
        else
        {
            _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);
        }

        if (_dashTimer > 0f)
        {
            _dashTimer = Mathf.Max(0f, _dashTimer - dt);
        }

        if (_dashCooldownTimer > 0f)
        {
            _dashCooldownTimer = Mathf.Max(0f, _dashCooldownTimer - dt);
        }

        if (_comboResetTimer > 0f)
        {
            _comboResetTimer = Mathf.Max(0f, _comboResetTimer - dt);
            if (_comboResetTimer == 0f)
            {
                _comboStep = 0;
            }
        }

        if (_attackCooldownTimer > 0f)
        {
            _attackCooldownTimer = Mathf.Max(0f, _attackCooldownTimer - dt);
        }

        if (_attackTimer > 0f)
        {
            _attackTimer = Mathf.Max(0f, _attackTimer - dt);
            if (_attackTimer == 0f)
            {
                EndSwordAttack();
            }
        }

        // Mantener un pequeño freno en ataque si está en suelo
        if (_attackTimer > 0f && IsOnFloor())
        {
            velocity.X *= 0.85f;
        }
    }

    private void StartSwordAttack()
    {
        int nextHit = (_comboResetTimer > 0f ? _comboStep : 0) + 1;
        if (nextHit > 3)
        {
            nextHit = 1;
        }

        _comboStep = nextHit;
        _comboResetTimer = ComboWindow;
        _attackTimer = AttackDuration;
        _attackCooldownTimer = AttackCooldown;
        _currentSwingDamage = (nextHit == 3) ? ThirdHitDamage : BaseSwordDamage;

        _hitTargetsThisSwing.Clear();

        if (_swordHitbox != null)
        {
            Vector2 pos = _swordHitbox.Position;
            pos.X = Mathf.Abs(pos.X) * _facing;
            _swordHitbox.Position = pos;
            _swordHitbox.Monitoring = true;
        }

        GD.Print($"Combo golpe {nextHit}/3 -> Daño: {_currentSwingDamage}");
    }

    private void EndSwordAttack()
    {
        if (_swordHitbox != null)
        {
            _swordHitbox.Monitoring = false;
        }
        _hitTargetsThisSwing.Clear();
    }

    private void OnSwordHitboxBodyEntered(Node2D body)
    {
        TryApplyDamage(body);
    }

    private void OnSwordHitboxAreaEntered(Area2D area)
    {
        TryApplyDamage(area.GetParent() ?? area);
    }

    private void TryApplyDamage(Node target)
    {
        if (target == this || target is not IDamageable damageable)
        {
            return;
        }

        ulong id = target.GetInstanceId();
        if (!_hitTargetsThisSwing.Add(id))
        {
            return;
        }

        Vector2 knockback = new Vector2(_facing * KnockbackForce, -40f);
        int roundedDamage = Mathf.RoundToInt(_currentSwingDamage);
        damageable.TakeDamage(roundedDamage, knockback);
    }

    private bool IsDashUnlocked()
    {
        return GetNodeOrNull<GameState>("/root/GameState")?.DashUnlocked ?? false;
    }
}