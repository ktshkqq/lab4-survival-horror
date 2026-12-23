using Godot;

/// Запертый дневник: реализует ILockable и IReadable. Пока заперт, текст 
/// прочитать нельзя;
/// после отпирания ключом его можно читать.
[GlobalClass]
public partial class LockedDiary : Area3D, IReadable, ILockable
{
    // Название для подсказки в центре экрана (меняется после отпирания)
    [Export] public string ItemName { get; set; } = "Запертый дневник";

    // Текст дневника
    [Export(PropertyHint.MultilineText)] public string Text { get; set; }

    // Идентификатор подходящего ключа
    [Export] public string RequiredKeyId { get; set; } = "diary_key";

    // Заперт ли дневник на старте
    [Export] public bool StartLocked { get; set; } = true;

    // Узлы интерфейса с текстом (если не назначены, ищутся по пути в сцене)
    [Export] public CanvasLayer TextLayer;
    [Export] public RichTextLabel TextLabel;

    // Состояние блокировки (ILockable)
    public bool IsLocked { get; private set; }

    // Открыт ли дневник сейчас
    private bool _isOpen = false;

    public override void _Ready()
    {
        TextLayer ??= GetNode<CanvasLayer>("CanvasLayer");
        TextLabel ??= GetNode<RichTextLabel>("CanvasLayer/RichTextLabel");

        IsLocked = StartLocked;
        TextLabel.Text = Text;
        TextLayer.Visible = false;
    }

    // Попытка отпереть дневник
    public bool TryUnlock(string keyId)
    {
        if (!IsLocked)
            return true;

        if (keyId != RequiredKeyId)
            return false;

        IsLocked = false;
        ItemName = "Дневник";
        return true;
    }

    // По нажатию E: запертый дневник не открывается, отпертый читается
    public void Interact()
    {
        if (IsLocked)
        {
            GameManager.Instance?.ShowMessage("Дневник заперт. Нужен ключ.");
            return;
        }

        if (_isOpen)
            Close();
        else
            Open();
    }

    // Показывает панель с текстом
    public void Open()
    {
        _isOpen = true;
        TextLayer.Visible = true;
    }

    // Скрывает панель с текстом
    public void Close()
    {
        _isOpen = false;
        TextLayer.Visible = false;
    }
}