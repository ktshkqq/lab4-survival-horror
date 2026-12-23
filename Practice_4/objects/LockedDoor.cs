using Godot;

/// Запертая дверь: реализует ILockable. Пока заперта, не открывается;
/// после отпирания ключом её можно открывать и закрывать (анимация Open).
[GlobalClass]
public partial class LockedDoor : Node3D, ILockable
{
    // Название для подсказки в центре экрана (меняется после отпирания)
    [Export] public string ItemName { get; set; } = "Запертая дверь";

    // Идентификатор подходящего ключа
    [Export] public string RequiredKeyId { get; set; } = "door_key";

    // Заперта ли дверь на старте
    [Export] public bool StartLocked { get; set; } = true;

    // Проигрыватель с анимацией Open (если не назначен, ищется узел AnimationPlayer)
    [Export] public AnimationPlayer DoorAnimation;

    // Состояние блокировки (ILockable)
    public bool IsLocked { get; private set; }

    // Открыта ли дверь
    private bool _isOpen = false;

    public override void _Ready()
    {
        DoorAnimation ??= GetNodeOrNull<AnimationPlayer>("AnimationPlayer");
        IsLocked = StartLocked;
    }

    // Попытка отпереть дверь. Повторная проверка ключа после отпирания не нужна
    public bool TryUnlock(string keyId)
    {
        if (!IsLocked)
            return true;

        if (keyId != RequiredKeyId)
            return false;

        IsLocked = false;
        ItemName = "Дверь";
        return true;
    }

    // По нажатию E: запертая дверь не открывается, отпертая открывается или закрывается
    public void Interact()
    {
        if (IsLocked)
        {
            GameManager.Instance?.ShowMessage("Дверь заперта. Нужен ключ.");
            return;
        }

        if (DoorAnimation == null)
            return;

        if (_isOpen)
            DoorAnimation.PlayBackwards("Open");
        else
            DoorAnimation.Play("Open");

        _isOpen = !_isOpen;
    }
}