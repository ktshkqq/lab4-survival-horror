using Godot;
using System;
// Запираемые объекты: имеют состояние блокировки и 
// отпираются ключом
public interface ILockable: IInteractable
{
    // Заперт ли объект сейчас
    bool IsLocked {get; }
    // Идентификатор ключа, который подходит к этому объекту
    string RequiredKeyId {get; }
    // Попытка отпереть объект ключом с идентификатором keyId.
    bool TryUnlock(string keyId); 
}