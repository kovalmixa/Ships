using System;
using UnityEngine;

namespace Assets.Resources_moved.Common.ContainerComponents
{
    public enum StackSize { S1 = 1, S16 = 16, S64 = 64 }

    [Serializable]
    public struct InventoryOptions
    {
        [field: SerializeField] public Vector2Int SlotSize { get; private set; }
        [field: SerializeField] public StackSize StackSize { get; private set; }

        public int MaxStackSize => Mathf.Max(1, (int)StackSize);
    }
}
