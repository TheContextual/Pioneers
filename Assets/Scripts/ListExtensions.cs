using System.Collections.Generic;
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
        public static void AddRangeUnique(this List<Vector2> list, List<Vector2> range, out List<Vector2> remainder)
        {
            List<Vector2> leftover = new List<Vector2>();
            for (int i = 0; i < range.Count; i++)
            {
                if (!list.ContainsValue(range[i]))
                    list.Add(range[i]);
                else
                    leftover.Add(range[i]);
            }

            remainder = leftover;
        }

        /// <summary>
        /// Adds a range of only the values that don't already exist
        /// </summary>
        public static void AddRangeUnique(this List<Vector2> list, Vector2[] range, out List<Vector2> remainder)
        {
            List<Vector2> leftover = new List<Vector2>();
            for (int i = 0; i < range.Length; i++)
            {
                if (!list.ContainsValue(range[i]))
                    list.Add(range[i]);
                else
                    leftover.Add(range[i]);
            }
            remainder = leftover;
        }

        /// <summary>
        /// Adds a range of only the values that don't already exist
        /// </summary>
        public static void AddRangeUnique(this List<Vector3> list, List<Vector3> range, out List<Vector3> remainder)
        {
            List<Vector3> leftover = new List<Vector3>();
            for (int i = 0; i < range.Count; i++)
            {
                if (!list.ContainsValue(range[i]))
                    list.Add(range[i]);
                else
                    leftover.Add(range[i]);
            }
            remainder = leftover;
        }

        /// <summary>
        /// Adds a range of only the values that don't already exist
        /// </summary>
        public static void AddRangeUnique(this List<Vector3> list, Vector3[] range, out List<Vector3> remainder)
        {
            List<Vector3> leftover = new List<Vector3>();
            for (int i = 0; i < range.Length; i++)
            {
                if (!list.ContainsValue(range[i]))
                    list.Add(range[i]);
                else
                    leftover.Add(range[i]);
            }
            remainder = leftover;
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
        public static void RemoveAllValues(this List<Vector3> list, List<Vector3> values)
        {
            for (int i = 0; i < values.Count; i++)
                if (list.ContainsValue(values[i]))
                    list.Remove(values[i]);
        }

        /// <summary>
        /// Removes all values from this list, if they exist
        /// </summary>
        public static void RemoveAllValues(this List<Vector3> list, Vector3[] values)
        {
            for (int i = 0; i < values.Length; i++)
                if (list.ContainsValue(values[i]))
                    list.Remove(values[i]);
        }
        #endregion

        /// <summary>
        /// Finds all values and returns their respective indices
        /// </summary>
        public static List<int> FindAllIndex(this List<Vector2> list, List<Vector2> query)
        {
            List<int> indices = new List<int>();

            for (int i = 0; i < query.Count; i++)
            {
                int index = list.IndexOf(query[i]);
                if (index != -1)
                    indices.Add(index);
            }
            return indices;
        }

        /// <summary>
        /// Finds all values and returns their respective indices
        /// </summary>
        public static List<int> FindAllIndex(this List<Vector3> list, List<Vector3> query)
        {
            List<int> indices = new List<int>();

            for (int i = 0; i < query.Count; i++)
            {
                int index = list.IndexOf(query[i]);
                if (index != -1)
                    indices.Add(index);
            }
            return indices;
        }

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
