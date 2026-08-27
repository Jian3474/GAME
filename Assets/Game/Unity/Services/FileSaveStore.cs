using System;
using System.IO;
using Riftborn.Core.Save;
using UnityEngine;

namespace Riftborn.Unity.Services
{
    /// <summary>
    /// Stores the profile as a file under <c>Application.persistentDataPath</c>.
    /// </summary>
    /// <remarks>
    /// Writes go to a temporary file first and are then moved into place. Mobile processes get
    /// killed mid-write routinely — without the temp-and-replace dance, a save interrupted by
    /// the OS leaves a truncated file and the player loses everything.
    /// </remarks>
    public sealed class FileSaveStore : ISaveStore
    {
        private readonly string _path;
        private readonly string _temporaryPath;

        public FileSaveStore(string fileName = "riftborn.save")
        {
            _path = System.IO.Path.Combine(Application.persistentDataPath, fileName);
            _temporaryPath = _path + ".tmp";
        }

        public string FilePath => _path;

        public bool Exists => File.Exists(_path);

        public string Load()
        {
            try
            {
                return File.Exists(_path) ? File.ReadAllText(_path) : null;
            }
            catch (Exception exception)
            {
                Debug.LogError("[Riftborn save] Could not read profile: " + exception.Message);
                return null;
            }
        }

        public void Save(string payload)
        {
            try
            {
                File.WriteAllText(_temporaryPath, payload);

                if (File.Exists(_path))
                {
                    File.Delete(_path);
                }

                File.Move(_temporaryPath, _path);
            }
            catch (Exception exception)
            {
                Debug.LogError("[Riftborn save] Could not write profile: " + exception.Message);
            }
        }

        public void Delete()
        {
            try
            {
                if (File.Exists(_path))
                {
                    File.Delete(_path);
                }

                if (File.Exists(_temporaryPath))
                {
                    File.Delete(_temporaryPath);
                }
            }
            catch (Exception exception)
            {
                Debug.LogError("[Riftborn save] Could not delete profile: " + exception.Message);
            }
        }
    }
}
