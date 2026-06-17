using System.Management.Automation;

namespace PSMSI
{
    /// <summary>
    /// Creates a launch condition (issue #5). Pass the result(s) to the <c>-LaunchCondition</c>
    /// parameter of <c>New-Installer</c>. The install fails fast with the given message when the
    /// condition expression is not satisfied.
    /// </summary>
    [Cmdlet(VerbsCommon.New, "InstallerCondition")]
    public class NewInstallerConditionCommand : PSCmdlet
    {
        /// <summary>
        /// The MSI condition that must be TRUE to allow the install, e.g.
        /// <c>VersionNT >= 603</c> (Windows 8.1+), <c>VersionNT64</c> (64-bit OS) or
        /// <c>Installed OR POWERSHELL</c>.
        /// </summary>
        [Parameter(Mandatory = true, Position = 0)]
        public string Condition { get; set; }

        [Parameter(Mandatory = true, Position = 1)]
        public string Message { get; set; }

        protected override void ProcessRecord()
        {
            WriteObject(new Models.Condition
            {
                Expression = Condition,
                Message = Message
            });
        }
    }
}
