using Godot;
using System;

/// Менеджер игры. Отвечает за счётчик записок и победу при сборе всех, поражение,
/// короткие сообщения игроку внизу экрана.
/// Интерфейс создаётся из кода.
[GlobalClass]
public partial class GameManager : Node
{
    // Доступ к менеджеру из других скриптов
    public static GameManager Instance { get; private set; }

    // Сигнал: изменилось количество собранных записок
    [Signal]
    public delegate void NotesChangedEventHandler(int collected, int total);

    // Сколько записок нужно собрать для победы
    [Export] public int TotalNotes = 8;

    // Сколько секунд сообщение остаётся на экране
    [Export] public float MessageDuration = 2.5f;

    // Сколько записок собрано
    public int NotesCollected { get; private set; }

    // Закончилась ли игра (победой или поражением)
    public bool IsGameOver { get; private set; }

    private Label _messageLabel;
    private Tween _messageTween;

    // Вызывается при входе в дерево: делаем менеджер доступным через Instance
    public override void _EnterTree()
    {
        Instance = this;
    }

    // Вызывается при выходе из дерева (например, при перезапуске сцены)
    public override void _ExitTree()
    {
        if (Instance == this)
            Instance = null;
    }

    public override void _Ready()
    {
        BuildHud();
    }

    // Засчитывает одну собранную записку. Вызывается из Note.OnCollect
    public void AddNote()
    {
        if (IsGameOver) return;

        NotesCollected++;
        EmitSignal(SignalName.NotesChanged, NotesCollected, TotalNotes);
        ShowMessage($"Записка найдена: {NotesCollected}/{TotalNotes}");

        if (NotesCollected >= TotalNotes)
            Win();
    }

    // Победа: собраны все записки
    public void Win()
    {
        EndGame("ПОБЕДА!", "Вы собрали все записки");
    }

    // Поражение: Призрак поймал игрока
    public void Lose()
    {
        EndGame("ПОРАЖЕНИЕ", "Призрак вас поймал");
    }

    // Показывает сообщение внизу экрана, оно плавно исчезает
    public void ShowMessage(string text)
    {
        if (_messageLabel == null) return;

        _messageLabel.Text = text;
        _messageLabel.Modulate = Colors.White;

        _messageTween?.Kill();
        _messageTween = CreateTween();
        _messageTween.TweenInterval(MessageDuration);
        _messageTween.TweenProperty(_messageLabel, "modulate:a", 0f, 0.5);
    }

    // Создаёт надпись для сообщений
    private void BuildHud()
    {
        CanvasLayer layer = new CanvasLayer();
        AddChild(layer);

        _messageLabel = new Label();
        _messageLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _messageLabel.AddThemeFontSizeOverride("font_size", 28);
        _messageLabel.Modulate = new Color(1f, 1f, 1f, 0f); // сначала невидима
        layer.AddChild(_messageLabel);

        // Растягиваем по ширине экрана у нижнего края
        _messageLabel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        _messageLabel.OffsetTop = -150;
        _messageLabel.OffsetBottom = -100;
    }

    // Завершает игру: затемнение, заголовок, кнопки и пауза.
    // После этого игрок, враги и взаимодействия не обрабатываются.
    private void EndGame(string title, string subtitle)
    {
        if (IsGameOver) return;
        IsGameOver = true;

        // Возвращаем курсор, чтобы можно было нажать кнопки
        Input.MouseMode = Input.MouseModeEnum.Visible;

        // ProcessMode.Always: экран и кнопки работают, пока игра на паузе
        CanvasLayer layer = new CanvasLayer();
        layer.Layer = 100;
        layer.ProcessMode = ProcessModeEnum.Always;
        AddChild(layer);

        ColorRect dim = new ColorRect();
        dim.Color = new Color(0f, 0f, 0f, 0.7f);
        dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(dim);

        CenterContainer center = new CenterContainer();
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(center);

        VBoxContainer box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 20);
        center.AddChild(box);

        Label titleLabel = new Label();
        titleLabel.Text = title;
        titleLabel.HorizontalAlignment = HorizontalAlignment.Center;
        titleLabel.AddThemeFontSizeOverride("font_size", 72);
        box.AddChild(titleLabel);

        Label subtitleLabel = new Label();
        subtitleLabel.Text = subtitle;
        subtitleLabel.HorizontalAlignment = HorizontalAlignment.Center;
        subtitleLabel.AddThemeFontSizeOverride("font_size", 32);
        box.AddChild(subtitleLabel);

        Button restart = new Button();
        restart.Text = "Играть снова";
        restart.Pressed += OnRestartPressed;
        box.AddChild(restart);

        Button quit = new Button();
        quit.Text = "Выйти";
        quit.Pressed += () => GetTree().Quit();
        box.AddChild(quit);

        GetTree().Paused = true;
    }

    // Перезапуск уровня
    private void OnRestartPressed()
    {
        GetTree().Paused = false;
        GetTree().ReloadCurrentScene();
    }
}