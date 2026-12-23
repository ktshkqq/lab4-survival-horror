using Godot;

/// Патроны для пистолета. Реализуют только ICollectible и ничего более.
/// При подборе пополняют боезапас пистолета подобравшего.
[GlobalClass]
public partial class AmmoPickup : Area3D, ICollectible
{
    // Название для подсказки в центре экрана
    [Export] public string ItemName { get; set; } = "Патроны";

    // Сколько патронов даёт подбор
    [Export] public int AmmoAmount { get; set; } = 6;

    // Последствия подбора: патроны уходят в пистолет, предмет исчезает со сцены
    public void OnCollect(Node collector)
    {
        PistolComponent pistol = collector.GetChildOfType<PistolComponent>();
        if (pistol == null) return;

        pistol.AddAmmo(AmmoAmount);
        QueueFree();
    }
}