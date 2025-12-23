using System;

[Flags]
public enum PhysicsLayer : uint
{
    World = 1 << 0, // 1
    Player = 1 << 1, // 2
    Items = 1 << 2, // 4
    Pickup = 1 << 3, // 8
}
