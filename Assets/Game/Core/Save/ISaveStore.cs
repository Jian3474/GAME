namespace Riftborn.Core.Save
{
    /// <summary>
    /// Where save bytes physically live.
    /// </summary>
    /// <remarks>
    /// Core defines the contract; the Unity layer supplies a file-backed implementation and,
    /// later, a cloud-backed one. Because the rules layer only ever sees this interface,
    /// moving to a backend is an implementation swap rather than a migration project.
    /// </remarks>
    public interface ISaveStore
    {
        bool Exists { get; }

        string Load();

        void Save(string payload);

        void Delete();
    }

    /// <summary>Keeps the payload in memory. Used by tests and by the editor's fresh-profile mode.</summary>
    public sealed class InMemorySaveStore : ISaveStore
    {
        private string _payload;

        public bool Exists => _payload != null;

        public string Load()
        {
            return _payload;
        }

        public void Save(string payload)
        {
            _payload = payload;
        }

        public void Delete()
        {
            _payload = null;
        }
    }

    /// <summary>
    /// Converts <see cref="SaveData"/> to and from text.
    /// Abstracted so Core stays free of any particular JSON library.
    /// </summary>
    public interface ISaveSerializer
    {
        string Serialize(SaveData data);

        SaveData Deserialize(string payload);
    }
}
