using Godot;

/// Компонент движения, используется врагами
/// Не знает ни о видимости, ни о состоянии врага: только идёт к цели.
[GlobalClass]
public partial class MoveComponent : Node
{
    // Ссылка на родительский узел, который мы будем двигать
    protected CharacterBody3D parentNode;

    // Текущая цель, к которой нужно двигаться
    protected Node3D Target;

    // Скорость передвижения
    [Export]
    protected float Speed = 50f;

    // Радиус остановки. Если расстояние до цели меньше этого значения,
    // объект перестанет двигаться
    [Export]
    protected float StopRadius = 0.5f;

    // Что делать без цели: true — идти к центру карты,
    // false — стоять на месте (нужно Призраку)
    [Export]
    public bool MoveToCenterWithoutTarget { get; set; } = true;

    // Множитель скорости. 1 — обычная скорость. Призрак уменьшает его при замедлении
    public float SpeedMultiplier { get; set; } = 1f;

    // Вызывается при инициализации узла.
    public override void _Ready()
    {
        // Проверяем, является ли родительский узел CharacterBody3D.
        // Если да — сохраняем ссылку для дальнейшего использования.
        if (GetParent() is CharacterBody3D p)
            parentNode = p;
    }

    /// Публичный метод для установки текущей цели. Допускается null (цели нет).
    public void SetTarget(Node3D target)
    {
        Target = target;
    }

    // Вызывается каждый физический кадр.
    public override void _PhysicsProcess(double delta)
    {
        // Если родительское тело найдено, пытаемся двигаться
        if (parentNode != null)
            Move(parentNode);
    }

    // Основная логика передвижения.
    private void Move(CharacterBody3D p)
    {
        // Цель могла быть удалена после последнего SetTarget.
        // Обращение к удалённому объекту вызывает ObjectDisposedException,
        // поэтому сбрасываем такую цель.
        if (Target != null && !GodotObject.IsInstanceValid(Target))
            Target = null;

        // Без цели либо идём к центру карты, либо стоим
        if (Target == null && !MoveToCenterWithoutTarget)
        {
            p.Velocity = Vector3.Zero;
            return;
        }

        Vector3 diff;

        // Вычисляем вектор до цели. Если цели нет, движемся к центру карты (0,0,0).
        if (Target == null)
            diff = Vector3.Zero - p.GlobalPosition;
        else
            diff = Target.GlobalPosition - p.GlobalPosition;

        // Ось Y обнуляем: расстояние считаем по горизонтали,
        // чтобы разница высот не мешала остановиться у цели
        diff.Y = 0;

        // Нормализуем вектор, чтобы получить чистое направление
        Vector3 direction = diff.Normalized();

        // Проверяем, находится ли цель дальше, чем радиус остановки
        if (diff.Length() > StopRadius)
        {
            // Скорость по плоскости; Y равна 0, чтобы враг не летал вверх/вниз
            Vector3 velocity = new Vector3(
                direction.X * Speed * SpeedMultiplier,
                0,
                direction.Z * Speed * SpeedMultiplier
            );

            // Применяем скорость к телу и вызываем MoveAndSlide.
            // У Призрака пустая маска коллизий, поэтому он проходит сквозь стены.
            p.Velocity = velocity;
            p.MoveAndSlide();
        }
        // Если цель в пределах радиуса остановки, гасим скорость
        else
            p.Velocity = Vector3.Zero;
    }
}