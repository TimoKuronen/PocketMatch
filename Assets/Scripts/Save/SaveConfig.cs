using System;

namespace PocketMatch.Save
{
    [Serializable]
    public class SaveConfig
    {
        public string encryptionKey;

        public bool IsValid =>
            !string.IsNullOrWhiteSpace(encryptionKey) &&
            encryptionKey.Length == 32;
    }
}
