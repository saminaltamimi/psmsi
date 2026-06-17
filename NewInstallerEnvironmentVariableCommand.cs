using System.Management.Automation;

namespace PSMSI
{
    /// <summary>
    /// Sets, appends to or prepends an environment variable (issue #3), including PATH. The change
    /// is applied on install and reverted on uninstall through the MSI component model. Place the
    /// result inside a <c>New-Installer</c> or <c>New-InstallerDirectory</c> Content block.
    /// </summary>
    [Cmdlet(VerbsCommon.New, "InstallerEnvironmentVariable")]
    public class NewInstallerEnvironmentVariableCommand : PSCmdlet
    {
        [Parameter(Mandatory = true)]
        public string Name { get; set; }

        [Parameter()]
        public string Value { get; set; }

        [Parameter()]
        [ValidateSet("set", "create", "remove")]
        public string Action { get; set; } = "set";

        /// <summary>Whole value (all), prepend (first) or append (last). Use first/last for PATH.</summary>
        [Parameter()]
        [ValidateSet("all", "first", "last")]
        public string Part { get; set; } = "all";

        /// <summary>Append <see cref="Value"/> to the end of the existing value (e.g. PATH).</summary>
        [Parameter()]
        public SwitchParameter Append { get; set; }

        /// <summary>Prepend <see cref="Value"/> to the start of the existing value (e.g. PATH).</summary>
        [Parameter()]
        public SwitchParameter Prepend { get; set; }

        /// <summary>Machine (system) scope instead of the current user.</summary>
        [Parameter()]
        public SwitchParameter System { get; set; }

        /// <summary>Leave the variable in place on uninstall.</summary>
        [Parameter()]
        public SwitchParameter Permanent { get; set; }

        protected override void ProcessRecord()
        {
            var part = Part;
            if (Append.IsPresent) part = "last";
            else if (Prepend.IsPresent) part = "first";

            WriteObject(new Models.EnvironmentVariable
            {
                Name = Name,
                Value = Value,
                Action = Action,
                Part = part,
                System = System.IsPresent,
                Permanent = Permanent.IsPresent
            });
        }
    }
}
