using System;
using UnityEngine;

namespace Assets.Resources_moved.Common.ContainerComponents
{
    public enum StackSize { S1 = 1, S16 = 16, S64 = 64 }

    [Serializable]
    public struct InventoryOptions : IEquatable<InventoryOptions>
    {
        [field: SerializeField] public Vector2Int SlotSize { get; private set; }
        [field: SerializeField] public StackSize StackSize { get; private set; }

        public int MaxStackSize => Mathf.Max(1, (int)StackSize);

        public bool Equals(InventoryOptions other)
        {
            return SlotSize.Equals(other.SlotSize) && StackSize == other.StackSize;
        }

        public override bool Equals(object obj)
        {
            return obj is InventoryOptions other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(SlotSize, StackSize);
        }

        public static bool operator ==(InventoryOptions left, InventoryOptions right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(InventoryOptions left, InventoryOptions right)
        {
            return !left.Equals(right);
        }
    }
}