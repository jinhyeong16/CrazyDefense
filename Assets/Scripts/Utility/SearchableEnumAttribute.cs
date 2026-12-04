using System;
using UnityEngine;

namespace Game.Utility
{
    public class SearchableEnumAttribute : PropertyAttribute
    {
        public Type NameType { get; }

        public SearchableEnumAttribute()
        {
        }

        public SearchableEnumAttribute(Type nameType)
        {
            NameType = nameType;
        }
    }
}
