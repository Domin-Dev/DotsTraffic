using System;

[Flags]
public enum Visibility
{
    PositionHandle = 1 << 0,
    ConnectionHandles = 1 << 1,
    NodeHandles = 1 << 2,
    DirectionArrows = 1 << 3,
    Connections = 1 << 4,
    IntersectionHandles = 1 << 5,
    All = ~0
}