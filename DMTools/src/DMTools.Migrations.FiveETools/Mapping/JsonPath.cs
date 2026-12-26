using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>Reads and writes a JSON document by a path of property names ("trait", "spellcasting.0"...).</summary>
internal static class JsonPath
{
    /// <summary>The token as an array: itself, a new array holding a copy of it, or an empty array.</summary>
    public static JArray AsArray(JToken? token) => token switch
    {
        null => [],
        JArray array => array,
        _ => [token.DeepClone()],
    };

    /// <summary>The token at the path; the root for no path; null when a property is missing.</summary>
    public static JToken? Get(JObject root, string[]? path)
    {
        if (path == null)
        {
            return root;
        }

        JToken? current = root;
        foreach (string property in path)
        {
            current = current?[property];
            if (current == null)
            {
                return null;
            }
        }

        return current;
    }

    /// <summary>Sets the token at the path, making the objects on the way; nothing for no path.</summary>
    public static void Set(JObject root, string[]? path, JToken? value)
    {
        if (path == null || path.Length == 0)
        {
            return;
        }

        JObject current = root;
        foreach (string property in path[..^1])
        {
            if (current[property] is not JObject next)
            {
                current[property] = next = [];
            }

            current = next;
        }

        current[path[^1]] = value;
    }

    public static void Remove(JObject root, string[] path)
    {
        JObject? parent = path.Length == 1 ? root : Get(root, path[..^1]) as JObject;
        parent?.Remove(path[^1]);
    }

    /// <summary>The object at the path, made when there is none.</summary>
    public static JObject GetOrCreateObject(JObject root, string[]? path)
    {
        if (path == null)
        {
            return root;
        }

        if (Get(root, path) is JObject found)
        {
            return found;
        }

        JObject created = [];
        Set(root, path, created);
        return created;
    }

    /// <summary>Applies the change to every string of the token, in place where it can; returns the token to keep.</summary>
    public static JToken Walk(JToken token, Func<string, string> change)
    {
        switch (token)
        {
            case { Type: JTokenType.String }:
                return change((string)token!);
            case JArray array:
                for (int index = 0; index < array.Count; index++)
                {
                    array[index] = Walk(array[index], change);
                }

                return array;
            case JObject value:
                foreach (JProperty property in value.Properties().ToList())
                {
                    property.Value = Walk(property.Value, change);
                }

                return value;
            default:
                return token;
        }
    }
}
