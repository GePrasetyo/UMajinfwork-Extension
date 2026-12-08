using System;
using UnityEngine;

namespace Majinfwork.Toolkit {
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = true)]
    public class ConditionalFieldAttribute : PropertyAttribute {
        public readonly string FieldToCheck;
        public readonly bool Inverse;
        public readonly object[] CompareValues;

        // Applied to a list or array as a whole, so the whole list hides, not each element.
        public ConditionalFieldAttribute(string fieldToCheck, bool inverse = false, params object[] compareValues) : base(true) {
            FieldToCheck = fieldToCheck;
            Inverse = inverse;
            CompareValues = compareValues;
        }
    }
}
