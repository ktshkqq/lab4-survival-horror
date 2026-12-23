using Godot;
using System.Collections.Generic;

// Компонент видимости.
[GlobalClass]
public partial class VisibilityComponent : Area3D
{
    // Группы, объекты из которых считаются целями (например, "Player")
    [Export]
    public string[] TargetGroups = { "Player" };

    // Считать ли целями любые объекты, реализующие IDamageable (мебель и т.п.)
    [Export]
    public bool AcceptDamageables = true;

    // Слои коллизий, которые блокируют обзор (стены, мебель, игрок). Призрак сюда не входит
    [Export(PropertyHint.Layers3DPhysics)]
    public uint SightMask = 1;

    // Высота точки на цели (над её позицией), в которую смотрит луч
    [Export]
    public float TargetHeight = 0.7f;

    // Цели, которые сейчас в зоне и не загорожены препятствием
    public IReadOnlyList<Node3D> VisibleTargets => _visibleTargets;

    private readonly List<Node3D> _visibleTargets = new List<Node3D>();

    // Для каждой цели в зоне свой луч
    private readonly Dictionary<Node3D, RayCast3D> _rays = new Dictionary<Node3D, RayCast3D>();

    // Тело-владелец компонента (себя целью не считаем)
    private Node3D _parentBody;

    public override void _Ready()
    {
        _parentBody = GetParent<Node3D>();

        BodyEntered += OnBodyEntered;
        BodyExited += OnBodyExited;

        // Учитываем тела, которые уже находятся в зоне при создании
        foreach (Node3D body in GetOverlappingBodies())
            OnBodyEntered(body);
    }

    // Подходит ли тело в качестве цели: состоит в целевой группе или реализует IDamageable
    private bool IsTarget(Node3D body)
    {
        foreach (string group in TargetGroups)
        {
            if (body.IsInGroup(group))
                return true;
        }

        return AcceptDamageables && body is IDamageable;
    }

    // Вход тела в зону: если оно подходит, создаём для него луч
    private void OnBodyEntered(Node3D body)
    {
        if (body == _parentBody || _rays.ContainsKey(body))
            return;

        if (!IsTarget(body))
            return;

        RayCast3D ray = new RayCast3D();
        ray.CollisionMask = SightMask;
        ray.CollideWithBodies = true;
        ray.CollideWithAreas = false;
        AddChild(ray);

        // Луч не должен упираться в самого владельца
        if (_parentBody is CollisionObject3D self)
            ray.AddException(self);

        _rays[body] = ray;
    }

    // Выход тела из зоны: убираем луч и цель
    private void OnBodyExited(Node3D body)
    {
        RemoveBody(body);
    }

    private void RemoveBody(Node3D body)
    {
        if (_rays.TryGetValue(body, out RayCast3D ray))
        {
            if (GodotObject.IsInstanceValid(ray))
                ray.QueueFree();

            _rays.Remove(body);
        }

        _visibleTargets.Remove(body);
    }

    // Каждый физический кадр наводим луч на каждую цель (направление меняется каждый тик)
    // и проверяем, что первым на пути оказалась именно цель, а не препятствие
    public override void _PhysicsProcess(double delta)
    {
        _visibleTargets.Clear();
        List<Node3D> removed = null;

        foreach (KeyValuePair<Node3D, RayCast3D> pair in _rays)
        {
            Node3D body = pair.Key;
            RayCast3D ray = pair.Value;

            // Цель могла быть удалена со сцены
            if (!GodotObject.IsInstanceValid(body))
            {
                removed ??= new List<Node3D>();
                removed.Add(body);
                continue;
            }

            // Направляем луч на цель
            ray.TargetPosition = ray.ToLocal(body.GlobalPosition + Vector3.Up * TargetHeight);
            ray.ForceRaycastUpdate();

            // Что первым встретил луч: ничего (путь свободен), сама цель (или её часть)
            // — цель видна; любой другой объект — это препятствие, цель скрыта
            GodotObject hit = ray.GetCollider();
            bool isVisible = hit == null
                             || hit == body
                             || (hit is Node hitNode && body.IsAncestorOf(hitNode));

            if (isVisible)
                _visibleTargets.Add(body);
        }

        // Удаляем недействительные цели после обхода (словарь нельзя менять во время foreach)
        if (removed != null)
        {
            foreach (Node3D body in removed)
                RemoveBody(body);
        }
    }
}