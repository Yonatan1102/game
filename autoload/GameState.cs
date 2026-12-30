using Godot;

namespace CronicasTresDeidades;

public partial class GameState : Node
{
    [Signal]
    public delegate void PlayerHealthChangedEventHandler(float currentHp, float maxHp);

    [Signal]
    public delegate void DashUnlockedChangedEventHandler(bool unlocked);

    [Signal]
    public delegate void ActiveRelicChangedEventHandler(int relicIndex);

    [Export] public float MaxPlayerHp = 100f;
    [Export] public float StartingPlayerHp = 50f;

    public float PlayerHp { get; private set; }
    public bool DashUnlocked { get; private set; }
    public int ActiveRelicIndex { get; private set; }

    public override void _Ready()
    {
        PlayerHp = Mathf.Clamp(StartingPlayerHp, 0f, MaxPlayerHp);
        GD.Print($"GameState listo. HP: {PlayerHp}/{MaxPlayerHp} | DashUnlocked: {DashUnlocked}");
    }

    public void DamagePlayer(float amount)
    {
        float clamped = Mathf.Max(0f, amount);
        PlayerHp = Mathf.Max(0f, PlayerHp - clamped);
        EmitSignal(SignalName.PlayerHealthChanged, PlayerHp, MaxPlayerHp);
    }

    public void HealPlayer(float amount)
    {
        float clamped = Mathf.Max(0f, amount);
        PlayerHp = Mathf.Min(MaxPlayerHp, PlayerHp + clamped);
        EmitSignal(SignalName.PlayerHealthChanged, PlayerHp, MaxPlayerHp);
    }

    public void UnlockDash()
    {
        if (DashUnlocked)
        {
            return;
        }

        DashUnlocked = true;
        EmitSignal(SignalName.DashUnlockedChanged, true);
    }

    public void SelectRelic(int relicIndex)
    {
        ActiveRelicIndex = Mathf.Clamp(relicIndex, 0, 3);
        EmitSignal(SignalName.ActiveRelicChanged, ActiveRelicIndex);
    }
}