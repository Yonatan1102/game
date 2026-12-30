using Godot;

namespace CronicasTresDeidades;

public partial class GameState : Node
{
    [Signal]
    public delegate void HpChangedEventHandler(int currentHp, int maxHp);

    [Signal]
    public delegate void ActiveRelicChangedEventHandler(string relicId);

    [Signal]
    public delegate void DashUnlockedEventHandler();

    [Export] public int MaxHp { get; set; } = 6;
    [Export] public int CurrentHp { get; private set; } = 6;
    [Export] public string ActiveRelic { get; private set; } = "relic_0";
    [Export] public bool IsDashUnlocked { get; private set; }

    public override void _Ready()
    {
        GD.Print("GameState listo.");
    }


    public void SetHp(int value)
    {
        int previousHp = CurrentHp;
        CurrentHp = Mathf.Clamp(value, 0, MaxHp);
        if (previousHp != CurrentHp)
        {
            EmitSignal("HpChanged", CurrentHp, MaxHp);
        }
    }

    public void TakeDamage(int amount)
    {
        if (amount > 0)
        {
            SetHp(CurrentHp - amount);
        }
    }

    public void Heal(int amount)
    {
        if (amount > 0)
        {
            SetHp(CurrentHp + amount);
        }
    }

    public bool SetActiveRelic(string relicId)
    {
        if (relicId is not ("relic_0" or "relic_1" or "relic_2" or "relic_3"))
        {
            return false;
        }

        if (ActiveRelic == relicId)
        {
            return true;
        }

        ActiveRelic = relicId;
        EmitSignal("ActiveRelicChanged", ActiveRelic);
        return true;
    }

    public void UnlockDash()
    {
        if (IsDashUnlocked)
        {
            return;
        }

        IsDashUnlocked = true;
        EmitSignal("DashUnlocked");
    }
}