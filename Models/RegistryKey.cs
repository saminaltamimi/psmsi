namespace PSMSI.Models
{
    /// <summary>
    /// A registry key/value written transactionally as part of the MSI component model
    /// (issue #1). Emits a WiX <c>RegistryKey</c>/<c>RegistryValue</c>, so the write is
    /// installed, repaired and removed by Windows Installer — no custom action required.
    /// </summary>
    public class RegistryKey
    {
        /// <summary>Registry hive: HKLM, HKCU, HKMU (per-install-scope), HKCR or HKU.</summary>
        public string Root { get; set; }

        /// <summary>Key path under the hive, e.g. <c>Software\MyCompany\MyApp</c>.</summary>
        public string Key { get; set; }

        /// <summary>Value name. When null/empty the key's default value is written.</summary>
        public string Name { get; set; }

        /// <summary>The data to write. When null only the key is created.</summary>
        public string Value { get; set; }

        /// <summary>Value type: string, integer, binary, expandable or multiString.</summary>
        public string Type { get; set; } = "string";
    }
}
