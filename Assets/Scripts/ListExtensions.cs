using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using Unity.VisualScripting.FullSerializer;
using UnityEngine;

namespace ListExtensions
{
    // extension method to allow vector3 lists to compare values
    public static class ListExtensions
    {
        #region AddRangeUnique
        /// <summary>
        /// Adds a range of only the values that don't already exist
        /// </summary>
        public static List<Vector2> AddRangeUnique(this List<Vector2> list, List<Vector2> range)
        {
            List<Vector2> remainder = new List<Vector2>();
            for (int i = 0; i < range.Count; i++)
            {
                if (!list.ContainsValue(range[i]))
                    list.Add(range[i]);
                else
                    remainder.Add(range[i]);
            }
            return remainder;
        }

        /// <summary>
        /// Adds a range of only the values that don't already exist
        /// </summary>
        public static Vector2[] AddRangeUnique(this List<Vector2> list, Vector2[] range)
        {
            List<Vector2> remainder = new List<Vector2>();
            for (int i = 0; i < range.Length; i++)
            {
                if (!list.ContainsValue(range[i]))
                    list.Add(range[i]);
                else
                    remainder.Add(range[i]);
            }
            return remainder.ToArray();
        }

        /// <summary>
        /// Adds a range of only the values that don't already exist
        /// </summary>
        public static List<Vector3> AddRangeUnique(this List<Vector2> list, List<Vector3> range)
        {
            List<Vector3> remainder = new List<Vector3>();
            for (int i = 0; i < range.Count; i++)
            {
                if (!list.ContainsValue(range[i]))
                    list.Add(range[i]);
                else
                    remainder.Add(range[i]);
            }
            return remainder;
        }

        /// <summary>
        /// Adds a range of only the values that don't already exist
        /// </summary>
        public static Vector3[] AddRangeUnique(this List<Vector2> list, Vector3[] range)
        {
            List<Vector3> remainder = new List<Vector3>();
            for (int i = 0; i < range.Length; i++)
            {
                if (!list.ContainsValue(range[i]))
                    list.Add(range[i]);
                else
                    remainder.Add(range[i]);
            }
            return remainder.ToArray();
        }
        #endregion

        #region RemoveAllValues
        /// <summary>
        /// Removes all values from this list, if they exist
        /// </summary>
        public static void RemoveAllValues(this List<Vector2> list, List<Vector2> values)
        {
            for (int i = 0; i < values.Count; i++)
                if (list.ContainsValue(values[i]))
                    list.Remove(values[i]);
        }

        /// <summary>
        /// Removes all values from this list, if they exist
        /// </summary>
        public static void RemoveAllValues(this List<Vector2> list, Vector2[] values)
        {
            for (int i = 0; i < values.Length; i++)
                if (list.ContainsValue(values[i]))
                    list.Remove(values[i]);
        }

        /// <summary>
        /// Removes all values from this list, if they exist
        /// </summary>
        public static void RemoveAllValues(this List<Vector2> list, List<Vector3> values)
        {
            for (int i = 0; i < values.Count; i++)
                if (list.ContainsValue(values[i]))
                    list.Remove(values[i]);
        }

        /// <summary>
        /// Removes all values from this list, if they exist
        /// </summary>
        public static void RemoveAllValues(this List<Vector2> list, Vector3[] values)
        {
            for (int i = 0; i < values.Length; i++)
                if (list.ContainsValue(values[i]))
                    list.Remove(values[i]);
        }
#endregion

        /// <summary>
        /// This compares values not references within a list
        /// </summary>
        public static bool ContainsValue(this List<Vector2> list, Vector2 value)
        {
            foreach (Vector2 vector in list)
                if (vector == value)
                    return true;
            return false;
        }

        /// <summary>
        /// This compares values not references within a list
        /// </summary>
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
