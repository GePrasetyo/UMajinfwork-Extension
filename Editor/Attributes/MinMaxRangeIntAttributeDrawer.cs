using UnityEditor;
using UnityEngine;

namespace Majinfwork.Toolkit.Inspector {
    [CustomPropertyDrawer(typeof(MinMaxRangeAttribute))]
    public class MinMaxRangeIntAttributeDrawer : PropertyDrawer {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            SerializedProperty minProp = property.FindPropertyRelative("Min");
            SerializedProperty maxProp = property.FindPropertyRelative("Max");
            if (minProp == null || maxProp == null) {
                Debug.LogWarning("MinMaxRangeAttribute used on <color=brown>" +
                                 property.name +
                                 "</color>. Must be used on types with Min and Max fields",
                    property.serializedObject.targetObject);

                return;
            }

            var minValid = minProp.propertyType == SerializedPropertyType.Integer || minProp.propertyType == SerializedPropertyType.Float;
            var maxValid = maxProp.propertyType == SerializedPropertyType.Integer || maxProp.propertyType == SerializedPropertyType.Float;
            if (!maxValid || !minValid || minProp.propertyType != maxProp.propertyType) {
                Debug.LogWarning("MinMaxRangeAttribute used on <color=brown>" +
                                 property.name +
                                 "</color>. Min and Max fields must be of int or float type",
                    property.serializedObject.targetObject);

                return;
            }

            EditorGUI.indentLevel = 0;
            MinMaxRangeAttribute rangeAttribute = (MinMaxRangeAttribute)attribute;
            label = EditorGUI.BeginProperty(position, label, property);
            position = EditorGUI.PrefixLabel(position, label);

            bool isInt = minProp.propertyType == SerializedPropertyType.Integer;
            var minValue = isInt ? minProp.intValue : minProp.floatValue;
            var maxValue = isInt ? maxProp.intValue : maxProp.floatValue;
            var rangeMin = rangeAttribute.Min;
            var rangeMax = rangeAttribute.Max;

            const float rangeBoundsLabelWidth = 30f;

            var rangeBoundsLabel1Rect = new Rect(position);
            rangeBoundsLabel1Rect.width = rangeBoundsLabelWidth;
            position.xMin += rangeBoundsLabelWidth;

            var rangeBoundsLabel2Rect = new Rect(position);
            rangeBoundsLabel2Rect.xMin = rangeBoundsLabel2Rect.xMax - rangeBoundsLabelWidth;
            position.xMax -= rangeBoundsLabelWidth;

            EditorGUI.BeginChangeCheck();

            if (isInt) {
                minValue = EditorGUI.IntField(rangeBoundsLabel1Rect, (int)minValue);
                maxValue = EditorGUI.IntField(rangeBoundsLabel2Rect, (int)maxValue);
            }
            else {
                minValue = EditorGUI.FloatField(rangeBoundsLabel1Rect, minValue);
                maxValue = EditorGUI.FloatField(rangeBoundsLabel2Rect, maxValue);
            }

            EditorGUI.MinMaxSlider(position, ref minValue, ref maxValue, rangeMin, rangeMax);

            if (minValue < rangeMin) {
                minValue = rangeMin;
            }

            if (maxValue > rangeMax) {
                maxValue = rangeMax;
            }

            if (EditorGUI.EndChangeCheck()) {
                if (isInt) {
                    minProp.intValue = Mathf.RoundToInt(minValue);
                    maxProp.intValue = Mathf.RoundToInt(maxValue);
                }
                else {
                    minProp.floatValue = minValue;
                    maxProp.floatValue = maxValue;
                }
            }

            EditorGUI.EndProperty();
        }
    }
}
