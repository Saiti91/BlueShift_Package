using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BlueShift.Feedback.Editor
{
    /// <summary>
    /// Dessine un bouton "type" à droite du libellé d'un champ [SerializeReference, SubclassSelector].
    /// Un clic ouvre un menu avec toutes les classes concrètes qui héritent du type du champ.
    /// Les nouvelles classes (ex. une sortie ajoutée par l'utilisateur) apparaissent toutes seules :
    /// c'est ce qui rend le package extensible sans toucher à l'éditeur.
    /// </summary>
    [CustomPropertyDrawer(typeof(SubclassSelectorAttribute))]
    public class SubclassSelectorDrawer : PropertyDrawer
    {
        // Cache : type de base → classes concrètes possibles (TypeCache est rapide, mais OnGUI est appelé souvent).
        static readonly Dictionary<Type, Type[]> s_TypesCache = new Dictionary<Type, Type[]>();

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            return EditorGUI.GetPropertyHeight(property, label, true);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            // Sécurité : l'attribut ne sert à rien sans [SerializeReference].
            if (property.propertyType != SerializedPropertyType.ManagedReference)
            {
                EditorGUI.PropertyField(position, property, label, true);
                return;
            }

            EditorGUI.BeginProperty(position, label, property);

            // Le bouton occupe la première ligne, à droite du libellé.
            Rect buttonRect = new Rect(
                position.x + EditorGUIUtility.labelWidth + 2f,
                position.y,
                position.width - EditorGUIUtility.labelWidth - 2f,
                EditorGUIUtility.singleLineHeight);

            // Le bouton est dessiné AVANT le champ : il reçoit le clic en premier.
            if (EditorGUI.DropdownButton(buttonRect, new GUIContent(GetTypeLabel(property)), FocusType.Keyboard))
            {
                ShowMenu(property, GetBaseType());
            }

            // Puis le champ normal : libellé repliable + réglages de la classe choisie.
            EditorGUI.PropertyField(position, property, label, true);

            EditorGUI.EndProperty();
        }

        /// <summary>Type déclaré du champ. Pour une liste, le type des éléments.</summary>
        Type GetBaseType()
        {
            Type type = fieldInfo.FieldType;
            if (type.IsArray)
            {
                return type.GetElementType();
            }
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                return type.GetGenericArguments()[0];
            }
            return type;
        }

        static string GetTypeLabel(SerializedProperty property)
        {
            object value = property.managedReferenceValue;
            if (value == null)
            {
                return "(Aucun) — choisir…";
            }
            return ObjectNames.NicifyVariableName(value.GetType().Name);
        }

        static Type[] GetConcreteTypes(Type baseType)
        {
            if (s_TypesCache.TryGetValue(baseType, out Type[] cached))
            {
                return cached;
            }

            Type[] types = TypeCache.GetTypesDerivedFrom(baseType)
                .Where(t => !t.IsAbstract
                            && !t.IsGenericType
                            && !typeof(UnityEngine.Object).IsAssignableFrom(t)
                            && t.IsDefined(typeof(SerializableAttribute), false)
                            && t.GetConstructor(Type.EmptyTypes) != null)
                .OrderBy(t => t.Name)
                .ToArray();

            s_TypesCache[baseType] = types;
            return types;
        }

        static void ShowMenu(SerializedProperty property, Type baseType)
        {
            // On garde l'objet et le chemin, pas la propriété : elle n'est plus valide quand le menu répond.
            SerializedObject serializedObject = property.serializedObject;
            string path = property.propertyPath;
            Type current = property.managedReferenceValue?.GetType();

            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("(Aucun)"), current == null, () => SetValue(serializedObject, path, null));
            menu.AddSeparator("");

            foreach (Type type in GetConcreteTypes(baseType))
            {
                Type chosen = type;
                menu.AddItem(
                    new GUIContent(ObjectNames.NicifyVariableName(type.Name)),
                    type == current,
                    () => SetValue(serializedObject, path, chosen));
            }

            menu.ShowAsContext();
        }

        static void SetValue(SerializedObject serializedObject, string path, Type type)
        {
            serializedObject.Update();
            SerializedProperty property = serializedObject.FindProperty(path);
            if (property == null)
            {
                return;
            }

            // Nouvelle instance à chaque fois : deux éléments ne partagent jamais le même objet.
            property.managedReferenceValue = type != null ? Activator.CreateInstance(type) : null;
            serializedObject.ApplyModifiedProperties();
        }
    }
}
