using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using Unity.VisualScripting.FullSerializer;
using UnityEngine;

namespace ListExtensions
{
    // extension method to allow vector3 lists to compare values
    public static class ListExtensions
    {
        public static bool ContainsValue(this List<Vector2> list, Vector2 value)
        {
            foreach (Vector2 vector in list)
                if (vector == value)
                    return true;
            return false;
        }

        public static bool ContainsValue(this List<Vector3> list, Vector3 value)
        {
            foreach (Vector3 vector in list)
                if (vector == value)
                    return true;
            return false;
        }
        public static bool ContainsObjectWithPosition(this List<GameObject> list, GameObject other)
        {
            foreach (GameObject obj in list)
                if (obj.transform.position == other.transform.position)
                    return true;
            return false;
        }
        public static bool ContainsObjectWithPosition(this List<GameObject> list, Transform trans)
        {
            foreach (GameObject obj in list)
                if (obj.transform.position == trans.position)
                    return true;
            return false;
        }
    }

}
