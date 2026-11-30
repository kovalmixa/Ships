using System;
using UnityEngine;

namespace Assets.Resources_moved.Common.ContainerComponents
{
    [Serializable]
    public struct GeneralOptions
    {
        public string nameId;
        public string description;
        public Texture icon;

        #region Compare

        public static bool operator ==(GeneralOptions left, GeneralOptions right)
        {
            return left.nameId == right.nameId &&
                   left.description == right.description &&
                   left.icon == right.icon;
        }

        public static bool operator !=(GeneralOptions left, GeneralOptions right) => !(left == right);

        public bool Equals(GeneralOptions other) => this == other;

        public override bool Equals(object obj) => obj is GeneralOptions options && Equals(options);

        public override int GetHashCode() => HashCode.Combine(nameId, description, icon);

        #endregion
    }
}