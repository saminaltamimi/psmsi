using System;
using System.Management.Automation;

namespace PSMSI
{
    /// <summary>
    /// Installs and controls a Windows service (issue #2). The supplied executable is installed
    /// and registered with the SCM, and started/stopped/removed transactionally during
    /// install/uninstall. Place the result inside a <c>New-Installer</c> or
    /// <c>New-InstallerDirectory</c> Content block.
    /// </summary>
    [Cmdlet(VerbsCommon.New, "InstallerService")]
    public class NewInstallerServiceCommand : PSCmdlet
    {
        [Parameter(Mandatory = true)]
        public string Name { get; set; }

        [Parameter(Mandatory = true)]
        public string Source { get; set; }

        [Parameter()]
        public string DisplayName { get; set; }

        [Parameter()]
        public string Description { get; set; }

        [Parameter()]
        public string Id { get; set; }

        [Parameter()]
        [ValidateSet("auto", "demand", "disabled")]
        public string Start { get; set; } = "auto";

        [Parameter()]
        public string Account { get; set; }

        [Parameter()]
        public string Password { get; set; }

        [Parameter()]
        public string Arguments { get; set; }

        [Parameter()]
        [ValidateSet("ignore", "normal", "critical")]
        public string ErrorControl { get; set; } = "normal";

        [Parameter()]
        public string[] Dependencies { get; set; }

        [Parameter()]
        public SwitchParameter Interactive { get; set; }

        /// <summary>Do not start the service automatically when the product is installed.</summary>
        [Parameter()]
        public SwitchParameter NoStartOnInstall { get; set; }

        protected override void ProcessRecord()
        {
            Source = base.GetUnresolvedProviderPathFromPSPath(Source);

            if (string.IsNullOrEmpty(Id))
            {
                Id = "svcfile" + Guid.NewGuid().ToString("n");
            }

            WriteObject(new Models.Service
            {
                Name = Name,
                DisplayName = string.IsNullOrEmpty(DisplayName) ? Name : DisplayName,
                Description = Description,
                Source = Source,
                FileId = Id,
                Start = Start,
                Account = Account,
                Password = Password,
                Arguments = Arguments,
                ErrorControl = ErrorControl,
                Dependencies = Dependencies,
                Interactive = Interactive.IsPresent,
                StartOnInstall = !NoStartOnInstall.IsPresent
            });
        }
    }
}
