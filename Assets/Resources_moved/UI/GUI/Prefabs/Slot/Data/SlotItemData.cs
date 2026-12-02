using Assets.Common.Interfaces;
using Assets.Resources_moved.Common.ContainerComponents;
using System;
using UnityEngine;

namespace Assets.Resources_moved.UI.GUI.Prefabs.Slot.Data
{
    [Serializable]
    public class SlotItemData : IGeneralDataContainer
    {
        [SerializeField] private GeneralOptions general;
        public GeneralOptions General => general;

        public SlotItemData() { }

        public SlotItemData(GeneralOptions general)
        {
            this.general = general;
        }

        public virtual bool IsSameType(SlotItemData other)
        {
            if (other == null) return false;
            return general.nameId == other.general.nameId;
        }
    }
}
