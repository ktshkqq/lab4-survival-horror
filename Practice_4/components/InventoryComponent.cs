using Godot;
using System;
using System.Collections.Generic;
/// Инвентарь игрока. Хранит идентификаторы 
/// собранных предметов.
/// Решает одну задачу: учёт предметов.
/// Висит дочерним узлом на игроке.
[GlobalClass]
public partial class InventoryComponent : Node
{
    // Сигнал: в инвентарь добавлен новый предмет
    [Signal]
    public delegate void ItemAddedEventHandler(string itemId);

    // Множество идентификаторов собранных предметов
    private readonly HashSet<string> _items = new HashSet<string>();

    // Количество разных предметов в инвентаре
    public int Count => _items.Count;

    // Добавляет предмет в инвентарь
    public void AddItem(string itemId)
    {
        if (_items.Add(itemId))
            EmitSignal(SignalName.ItemAdded, itemId);
    }

    // Есть ли в инвентаре предмет с таким идентификатором
    public bool HasItem(string itemId)
    {
        return _items.Contains(itemId);
    }
}