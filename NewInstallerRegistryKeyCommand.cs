using System.Management.Automation;

namespace PSMSI
{
    /// <summary>
    /// Adds a registry key/value to the installer (issue #1). Place the result inside a
    /// <c>New-Installer</c> or <c>New-InstallerDirectory</c> Content block.
    /// </summary>
    [Cmdlet(VerbsCommon.New, "InstallerRegistryKey")]
    public class NewInstallerRegistryKeyCommand : PSCmdlet
    {
        [Parameter(Mandatory = true)]
        [ValidateSet("HKLM", "HKCU", "HKMU", "HKCR", "HKU")]
        public string Root { get; set; }

        [Parameter(Mandatory = true)]
        public string Key { get; set; }

        [Parameter()]
        public string Name { get; set; }

        [Parameter()]
        public string Value { get; set; }

        [Parameter()]
        [ValidateSet("string", "integer", "binary", "expandable", "multiString")]
        public string Type { get; set; } = "string";

        protected override void ProcessRecord()
        {
            WriteObject(new Models.RegistryKey
            {
                Root = Root,
                Key = Key,
                Name = Name,
                Value = Value,
                Type = Type
            });
        }
    }
}
