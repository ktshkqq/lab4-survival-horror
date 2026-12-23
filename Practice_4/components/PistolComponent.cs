using Godot;
using System;
/// Пистолет игрока. Отдельное действие "shoot" и отдельный
/// RayCast3D из камеры, дальность которого больше дальности взаимодействия..
/// Хранит боезапас и обновляет индикатор патронов на экране.
[GlobalClass]
public partial class PistolComponent : Node
{
    // Максимальный боезапас
    [Export] public int MaxAmmo = 12;

    // Сколько патронов у игрока на старте
    [Export] public int StartAmmo = 6;

    // Урон от одного выстрела
    [Export] public float Damage = 25f;

    // Пауза между выстрелами, секунд
    [Export] public float FireCooldown = 0.35f;

    // Луч выстрела
    [Export] public RayCast3D ShootRay;

    // Надпись с количеством патронов на экране
    [Export] public Label AmmoLabel;

    // Эффект выстрела
    [ExportGroup("Эффект выстрела")]
    // Цвет светящегося следа пули
    [Export] public Color TracerColor = new Color(1f, 0.9f, 0.3f);

    // Толщина следа
    [Export] public float TracerWidth = 0.03f;

    // Сколько секунд след и вспышка остаются видны
    [Export] public float TracerDuration = 0.15f;

    // Откуда вылетает пуля относительно луча (совпадает с положением модели пистолета)
    [Export] public Vector3 MuzzleOffset = new Vector3(0.25f, -0.2f, -0.5f);

    // Текущее количество патронов
    public int Ammo { get; private set; }

    private float _cooldownLeft = 0f;
    private Player _player;

    public override void _Ready()
    {
        Ammo = Mathf.Clamp(StartAmmo, 0, MaxAmmo);
        _player = GetParent<Player>();

        // Луч не должен попадать в самого игрока
        if (ShootRay != null && _player != null)
            ShootRay.AddException(_player);

        UpdateLabel();
    }

    public override void _Process(double delta)
    {
        _cooldownLeft -= (float)delta;
    }

    // Выстрел по отдельному действию "shoot"
    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("shoot"))
            TryShoot();
    }

    // Добавляет патроны, не больше MaxAmmo
    public void AddAmmo(int amount)
    {
        Ammo = Mathf.Min(Ammo + amount, MaxAmmo);
        UpdateLabel();
        GameManager.Instance?.ShowMessage($"Патроны: +{amount}");
    }

    // Пытается выстрелить: проверяет блокировку, перезарядку и патроны
    private void TryShoot()
    {
        if (_player != null && _player.IsControlBlocked)
            return;

        if (_cooldownLeft > 0f || ShootRay == null)
            return;

        // При нуле патронов выстрел блокируется
        if (Ammo <= 0)
        {
            GameManager.Instance?.ShowMessage("Нет патронов!");
            return;
        }

        Ammo--;
        _cooldownLeft = FireCooldown;
        UpdateLabel();

        // Берём первый объект на пути луча и бьём его через IDamageable
        ShootRay.ForceRaycastUpdate();
        Node collider = ShootRay.GetCollider() as Node;
        IDamageable target = collider as IDamageable ?? collider?.GetParentOfType<IDamageable>();

        target?.ReceiveDamage(Damage);

        // Показываем выстрел: след от дула до точки попадания (или до конца луча)
        bool hasHit = ShootRay.IsColliding();
        Vector3 end = hasHit ? ShootRay.GetCollisionPoint() : ShootRay.ToGlobal(ShootRay.TargetPosition);

        SpawnTracer(ShootRay.ToGlobal(MuzzleOffset), end);
        if (hasHit)
            SpawnImpact(end);
    }

    // Рисует светящуюся линию от start до end, которая быстро исчезает
    private void SpawnTracer(Vector3 start, Vector3 end)
    {
        float length = start.DistanceTo(end);
        if (length < 0.05f) return;

        StandardMaterial3D material = new StandardMaterial3D();
        material.AlbedoColor = TracerColor;
        material.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        material.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;

        MeshInstance3D tracer = new MeshInstance3D();
        tracer.Mesh = new BoxMesh { Size = new Vector3(TracerWidth, TracerWidth, length) };
        tracer.MaterialOverride = material;
        tracer.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

        GetTree().CurrentScene.AddChild(tracer);
        tracer.GlobalPosition = (start + end) / 2f;

        // Поворачиваем вдоль выстрела (запасная "верхняя" ось на случай выстрела строго вверх/вниз)
        Vector3 direction = (end - start).Normalized();
        Vector3 up = Mathf.Abs(direction.Dot(Vector3.Up)) > 0.99f ? Vector3.Right : Vector3.Up;
        tracer.LookAt(end, up);

        // След плавно исчезает и удаляется
        Tween tween = tracer.CreateTween();
        tween.TweenProperty(material, "albedo_color:a", 0f, TracerDuration);
        tween.TweenCallback(Callable.From(tracer.QueueFree));
    }

    // Рисует вспышку в точке попадания: сфера быстро растёт и исчезает
    private void SpawnImpact(Vector3 point)
    {
        StandardMaterial3D material = new StandardMaterial3D();
        material.AlbedoColor = new Color(1f, 0.5f, 0.1f);
        material.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        material.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;

        MeshInstance3D flash = new MeshInstance3D();
        flash.Mesh = new SphereMesh { Radius = 0.1f, Height = 0.2f };
        flash.MaterialOverride = material;
        flash.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

        GetTree().CurrentScene.AddChild(flash);
        flash.GlobalPosition = point;

        Tween tween = flash.CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(flash, "scale", Vector3.One * 2.5f, TracerDuration);
        tween.TweenProperty(material, "albedo_color:a", 0f, TracerDuration);
        tween.Chain().TweenCallback(Callable.From(flash.QueueFree));
    }

    // Обновляет индикатор патронов
    private void UpdateLabel()
    {
        if (AmmoLabel != null)
            AmmoLabel.Text = $"Патроны: {Ammo}/{MaxAmmo}";
    }
}