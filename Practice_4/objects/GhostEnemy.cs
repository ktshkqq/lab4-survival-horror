using Godot;
using System;
/// Состояния Призрака
public enum GhostState
{
    // Случайная ходьба между маркерами 
    Wander,
    // Преследование игрока
    ChasePlayer,
    // Подход к предмету (IDamageable) и удары по нему
    AttackObject
}

/// Враг-Призрак. Ходит сквозь стены, всегда виден игроку, любой урон лишь
/// замедляет его. Сам не ищет цели и не двигается.
[GlobalClass]
public partial class GhostEnemy : CharacterBody3D, IDamageable
{
    // Название для подсказки при наведении
    [Export] public string ItemName { get; set; } = "Призрак";

    // Если компоненты не назначены в инспекторе, ищутся автоматически
    [ExportGroup("Компоненты")]
    [Export] public MoveComponent Mover;
    [Export] public VisibilityComponent Vision;
    // Меш Призрака (узел с именем Mesh)
    [Export] public MeshInstance3D BodyMesh;
    // Зона контакта: касание игрока вызывает поражение 
    [Export] public Area3D ContactArea;

    // Замедление
    [ExportGroup("Замедление")]
    // Сколько секунд длится замедление после попадания
    [Export] public float SlowDuration = 3f;
    // Во сколько раз уменьшается скорость (0.3 = 30% от обычной)
    [Export(PropertyHint.Range, "0.05,1,0.05")] public float SlowMultiplier = 0.3f;
    // Цвет Призрака, пока он замедлен
    [Export] public Color SlowedColor = new Color(0.3f, 0.6f, 1f, 0.55f);

    // Атака предметов 
    [ExportGroup("Атака предметов")]
    // Урон по предмету за один удар
    [Export] public float AttackDamage = 10f;
    // Пауза между ударами, секунд
    [Export] public float AttackCooldown = 1f;
    // Дистанция, с которой Призрак бьёт предмет (должна быть больше радиуса остановки MoveComponent)
    [Export] public float AttackRange = 1.5f;

    // Случайная ходьба
    [ExportGroup("Случайная ходьба")]
    // Маркеры, между которыми бродит Призрак (добавляются в инспекторе).
    // Marker3D, потому что Marker2D — узел для 2D-сцен и в 3D-мире не работает
    [Export] public Godot.Collections.Array<Marker3D> PatrolPoints = new Godot.Collections.Array<Marker3D>();
    // Расстояние до маркера, на котором точка считается достигнутой
    // (должно быть больше радиуса остановки MoveComponent)
    [Export] public float ArriveDistance = 1.2f;
    // Сколько секунд Призрак ждёт на месте перед выбором новой точки
    [Export] public float WaitAtPoint = 1.5f;

    // Текущее состояние (для проверки и отладки)
    public GhostState State { get; private set; } = GhostState.Wander;

    // Материал меша, уникальный для этого Призрака
    private StandardMaterial3D _material;
    private Color _baseColor;

    // Оставшееся время замедления и до следующего удара
    private float _slowTimeLeft = 0f;
    private float _attackCooldownLeft = 0f;

    // Случайная ходьба: текущая и предыдущая точки, оставшееся время ожидания
    private Marker3D _currentPoint;
    private Marker3D _lastPoint;
    private float _waitLeft = 0f;

    public override void _Ready()
    {
        Mover ??= this.GetChildOfType<MoveComponent>();
        Vision ??= this.GetChildOfType<VisibilityComponent>();
        BodyMesh ??= GetNodeOrNull<MeshInstance3D>("Mesh");
        ContactArea ??= GetNodeOrNull<Area3D>("ContactArea");

        // Без цели Призрак стоит на месте, а не идёт к центру карты
        Mover.MoveToCenterWithoutTarget = false;

        PrepareMaterial();
        SetAlwaysVisible(); // на старте Призрак постоянно виден

        if (ContactArea != null)
            ContactArea.BodyEntered += OnContactBodyEntered;
    }

    // Делаем копию материала, чтобы изменения не затрагивали другие объекты
    private void PrepareMaterial()
    {
        if (BodyMesh == null) return;

        Material source = BodyMesh.GetActiveMaterial(0);
        _material = source is StandardMaterial3D standard
            ? (StandardMaterial3D)standard.Duplicate()
            : new StandardMaterial3D();

        BodyMesh.MaterialOverride = _material;
        _baseColor = _material.AlbedoColor;
    }

    // ---------- Видимость ----------

    // Призрак виден поверх всей геометрии: depth test отключён
    public void SetAlwaysVisible()
    {
        if (_material != null)
            _material.NoDepthTest = true;
    }

    // Призрак виден как обычный объект: стены его закрывают
    public void SetHidden()
    {
        if (_material != null)
            _material.NoDepthTest = false;
    }

    // ---------- IDamageable ----------

    // Любой урон не убивает Призрака, а замедляет его на SlowDuration секунд
    public void ReceiveDamage(float damage)
    {
        _slowTimeLeft = SlowDuration;
        Mover.SpeedMultiplier = SlowMultiplier;

        if (_material != null)
            _material.AlbedoColor = SlowedColor;
    }

    // Призрак бессмертен: метод нужен только потому, что этого требует IDamageable
    public void Die()
    {
        GD.Print("Призрака нельзя убить");
    }

    // Реакция на E: короткое сообщение
    public void Interact()
    {
        GameManager.Instance?.ShowMessage("Вы чувствуете ледяной холод...");
    }

    // ---------- Поведение ----------

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;

        UpdateSlow(dt);
        _attackCooldownLeft -= dt;

        // Ищем цели среди видимых: игрок важнее предмета
        Node3D player = null;
        Node3D item = null;
        float bestDistance = float.MaxValue;

        foreach (Node3D target in Vision.VisibleTargets)
        {
            if (!GodotObject.IsInstanceValid(target))
                continue;

            if (target.IsInGroup("Player"))
            {
                player = target;
                break;
            }

            float distance = GlobalPosition.DistanceTo(target.GlobalPosition);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                item = target;
            }
        }

        if (player != null)
        {
            SetState(GhostState.ChasePlayer);
            Mover.SetTarget(player);
        }
        else if (item != null)
        {
            SetState(GhostState.AttackObject);
            Mover.SetTarget(item);
            TryAttack(item);
        }
        else
        {
            SetState(GhostState.Wander);
            UpdateWander(dt);
        }
    }

    // Отсчитывает замедление и возвращает обычную скорость и цвет
    private void UpdateSlow(float delta)
    {
        if (_slowTimeLeft <= 0f)
            return;

        _slowTimeLeft -= delta;

        if (_slowTimeLeft <= 0f)
        {
            Mover.SpeedMultiplier = 1f;

            if (_material != null)
                _material.AlbedoColor = _baseColor;
        }
    }

    // Смена состояния. При возвращении к ходьбе Призрак сначала немного ждёт на месте
    private void SetState(GhostState newState)
    {
        if (State == newState)
            return;

        State = newState;

        if (newState == GhostState.Wander)
        {
            _currentPoint = null;
            _waitLeft = WaitAtPoint;
            Mover.SetTarget(null);
        }
    }

    // Бьёт предмет через интерфейс IDamageable, если подошёл достаточно близко
    private void TryAttack(Node3D item)
    {
        if (_attackCooldownLeft > 0f)
            return;

        if (GlobalPosition.DistanceTo(item.GlobalPosition) > AttackRange)
            return;

        IDamageable damageable = item as IDamageable ?? item.GetParentOfType<IDamageable>();
        if (damageable == null)
            return;

        damageable.ReceiveDamage(AttackDamage);
        _attackCooldownLeft = AttackCooldown;
    }

    // Случайная ходьба: ждём, выбираем точку, идём, дошли — снова ждём
    private void UpdateWander(float delta)
    {
        // Ожидание на месте
        if (_waitLeft > 0f)
        {
            _waitLeft -= delta;
            Mover.SetTarget(null);
            return;
        }

        // Ожидание закончилось: выбираем новую точку
        if (_currentPoint == null)
        {
            PickRandomPoint();
            return;
        }

        // Дошли до точки (расстояние по горизонтали): снова ждём
        Vector3 toPoint = _currentPoint.GlobalPosition - GlobalPosition;
        toPoint.Y = 0f;

        if (toPoint.Length() <= ArriveDistance)
        {
            _currentPoint = null;
            _waitLeft = WaitAtPoint;
            Mover.SetTarget(null);
        }
    }

    // Случайно выбирает один из маркеров и направляет к нему Призрака
    public void PickRandomPoint()
    {
        if (PatrolPoints == null || PatrolPoints.Count == 0)
        {
            _currentPoint = null;
            return;
        }

        int index = GD.RandRange(0, PatrolPoints.Count - 1);
        Marker3D next = PatrolPoints[index];

        // Не выбираем ту же точку два раза подряд
        if (next == _lastPoint && PatrolPoints.Count > 1)
            next = PatrolPoints[(index + 1) % PatrolPoints.Count];

        _currentPoint = next;
        _lastPoint = next;
        Mover.SetTarget(_currentPoint);
    }

    // Контакт с игроком означает поражение
    private void OnContactBodyEntered(Node3D body)
    {
        if (body.IsInGroup("Player"))
            GameManager.Instance?.Lose();
    }
}
