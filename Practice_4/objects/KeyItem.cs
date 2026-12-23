using Godot;
using System;

/// Ключ. Реализует только ICollectible: его нельзя прочитать или сломать, только подобрать.
/// KeyId должен совпадать с RequiredKeyId запертого объекта (двери или дневника).
[GlobalClass]
public partial class KeyItem : Area3D, ICollectible
{
    // Название для подсказки в центре экрана
    [Export] public string ItemName { get; set; } = "Ключ";

    // Идентификатор ключа: определяет, к какому объекту он подходит
    [Export] public string KeyId { get; set; } = "door_key";

    // Последствия подбора: ключ попадает в инвентарь подобравшего и исчезает со сцены
    public void OnCollect(Node collector)
    {
        InventoryComponent inventory = collector.GetChildOfType<InventoryComponent>();
        if (inventory == null) return;

        inventory.AddItem(KeyId);
        GameManager.Instance?.ShowMessage($"Подобрано: {ItemName}");
        QueueFree();
    }
}