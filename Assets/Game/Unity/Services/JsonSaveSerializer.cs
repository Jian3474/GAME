using Riftborn.Core.Save;
using UnityEngine;

namespace Riftborn.Unity.Services
{
    /// <summary>
    /// Serialises the profile with Unity's built-in <c>JsonUtility</c>.
    /// </summary>
    /// <remarks>
    /// No third-party dependency and no reflection cost on device. The price is that
    /// <see cref="SaveData"/> must stay a plain-field, list-based shape — which it is, by design.
    /// </remarks>
    public sealed class JsonSaveSerializer : ISaveSerializer
    {
        private readonly bool _prettyPrint;

        public JsonSaveSerializer(bool prettyPrint = false)
        {
            _prettyPrint = prettyPrint;
        }

        public string Serialize(SaveData data)
        {
            return JsonUtility.ToJson(data, _prettyPrint);
        }

        public SaveData Deserialize(string payload)
        {
            return string.IsNullOrEmpty(payload) ? null : JsonUtility.FromJson<SaveData>(payload);
        }
    }
}
