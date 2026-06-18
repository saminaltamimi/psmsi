using System.Management.Automation;

namespace PSMSI
{
    /// <summary>
    /// Opens a Windows Firewall rule during install, removed on uninstall (issue #4). Place the
    /// result inside a <c>New-Installer</c> or <c>New-InstallerDirectory</c> Content block. Specify
    /// a port (with protocol) or a program to scope the rule. Inbound rules only (WiX v3).
    /// </summary>
    [Cmdlet(VerbsCommon.New, "InstallerFirewallException")]
    public class NewInstallerFirewallExceptionCommand : PSCmdlet
    {
        [Parameter(Mandatory = true)]
        public string Name { get; set; }

        [Parameter()]
        public string Port { get; set; }

        [Parameter()]
        [ValidateSet("tcp", "udp")]
        public string Protocol { get; set; }

        [Parameter()]
        public string Program { get; set; }

        [Parameter()]
        [ValidateSet("any", "localSubnet")]
        public string Scope { get; set; } = "any";

        [Parameter()]
        [ValidateSet("all", "domain", "private", "public")]
        public string Profile { get; set; } = "all";

        [Parameter()]
        public SwitchParameter IgnoreFailure { get; set; }

        protected override void ProcessRecord()
        {
            if (string.IsNullOrEmpty(Port) && string.IsNullOrEmpty(Program))
            {
                throw new PSArgumentException("Specify -Port (with -Protocol) or -Program to scope the firewall rule.");
            }
            if (!string.IsNullOrEmpty(Program))
            {
                Program = base.GetUnresolvedProviderPathFromPSPath(Program);
            }

            WriteObject(new Models.FirewallException
            {
                Name = Name,
                Port = Port,
                Protocol = Protocol,
                Program = Program,
                Scope = Scope,
                Profile = Profile,
                IgnoreFailure = IgnoreFailure.IsPresent
            });
        }
    }
}
