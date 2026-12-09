using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Web.Script.Serialization;

namespace AcLightsOut.Core
{
    /// <summary>Small helpers over the JSON serializer that ships with .NET Framework.</summary>
    internal static class Json
    {
        private static JavaScriptSerializer Serializer()
        {
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 256 };
        }

        public static object Parse(string text)
        {
            return string.IsNullOrWhiteSpace(text) ? null : Serializer().DeserializeObject(text);
        }

        public static string Write(object value)
        {
            return Serializer().Serialize(value);
        }

        public static Dictionary<string, object> AsObject(object value)
        {
            return value as Dictionary<string, object>;
        }

        public static IList AsList(object value)
        {
            return value as IList;
        }

        /// <summary>Walks nested objects by key; returns null when any step is missing.</summary>
        public static object Get(object root, params string[] path)
        {
            var current = root;
            foreach (var key in path)
            {
                var obj = AsObject(current);
                if (obj == null || !obj.TryGetValue(key, out current))
                {
                    return null;
                }
            }
            return current;
        }

        public static string GetString(object root, params string[] path)
        {
            var value = Get(root, path);
            return value == null ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        public static double? GetNumber(object root, params string[] path)
        {
            var value = Get(root, path);
            if (value == null || value is string && string.IsNullOrEmpty((string)value))
            {
                return null;
            }
            try
            {
                return Convert.ToDouble(value, CultureInfo.InvariantCulture);
            }
            catch (FormatException)
            {
                return null;
            }
            catch (InvalidCastException)
            {
                return null;
            }
        }

        public static List<string> GetStrings(object root, params string[] path)
        {
            var result = new List<string>();
            var list = AsList(Get(root, path));
            if (list == null)
            {
                return result;
            }
            foreach (var item in list)
            {
                if (item != null)
                {
                    result.Add(Convert.ToString(item, CultureInfo.InvariantCulture));
                }
            }
            return result;
        }

        public static List<object> Items(object root)
        {
            var result = new List<object>();
            var list = AsList(Get(root, "items"));
            if (list != null)
            {
                foreach (var item in list)
                {
                    result.Add(item);
                }
            }
            return result;
        }

        /// <summary>Builds an object from alternating key/value arguments.</summary>
        public static Dictionary<string, object> Obj(params object[] keysAndValues)
        {
            var result = new Dictionary<string, object>();
            for (var i = 0; i + 1 < keysAndValues.Length; i += 2)
            {
                result[(string)keysAndValues[i]] = keysAndValues[i + 1];
            }
            return result;
        }

        public static List<object> Arr(params object[] items)
        {
            return new List<object>(items);
        }
    }
}
