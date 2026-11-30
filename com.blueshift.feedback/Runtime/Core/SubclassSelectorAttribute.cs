using System;
using UnityEngine;

namespace BlueShift.Feedback
{
    /// <summary>
    /// À mettre sur un champ [SerializeReference] (ou une liste) : l'Inspector affiche un menu
    /// pour choisir la classe concrète (ex. RigidbodyVelocitySource, StretchOutput…).
    /// Sans lui, Unity n'offre aucun moyen de choisir le type d'un champ [SerializeReference].
    /// Le dessin est fait par SubclassSelectorDrawer, dans l'assembly Editor.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class SubclassSelectorAttribute : PropertyAttribute
    {
    }
}
