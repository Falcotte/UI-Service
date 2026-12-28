using UnityEditor;

namespace AngryKoala.UI
{
    public sealed class ScreenRegistryIssue
    {
        public ScreenRegistryIssueCode Code { get; }
        public MessageType Severity { get; }
        public int Row { get; }
        public string Key { get; }
        public string Address { get; }
        public string AssetPath { get; }
        public string Message { get; }

        internal ScreenRegistryIssue(ScreenRegistryIssueCode code, int row, ScreenRegistration registration,
            string detail, string assetPath = null, MessageType severity = MessageType.Error)
        {
            Code = code;
            Severity = severity;
            Row = row;
            Key = registration.Key;
            Address = registration.Address;
            AssetPath = assetPath;
            Message = $"Row {row} (key '{Key}', address '{Address}'). {detail}";
        }
    }
}
