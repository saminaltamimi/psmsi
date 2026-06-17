using System.Management.Automation;

namespace PSMSI
{
    /// <summary>
    /// Declares a public MSI property (issue #6) for command-line / silent installs
    /// (<c>msiexec /i app.msi NAME=value</c>). Pass the result(s) to the <c>-Property</c> parameter
    /// of <c>New-Installer</c>. Names must be uppercase to be public (command-line settable).
    /// </summary>
    [Cmdlet(VerbsCommon.New, "InstallerProperty")]
    public class NewInstallerPropertyCommand : PSCmdlet
    {
        [Parameter(Mandatory = true, Position = 0)]
        [ValidatePattern("^[A-Z][A-Z0-9_]*$")]
        public string Name { get; set; }

        [Parameter(Position = 1)]
        public string Value { get; set; }

        /// <summary>Add to SecureCustomProperties so the value crosses to the elevated execute sequence.</summary>
        [Parameter()]
        public SwitchParameter Secure { get; set; }

        protected override void ProcessRecord()
        {
            WriteObject(new Models.Property
            {
                Name = Name,
                Value = Value,
                Secure = Secure.IsPresent
            });
        }
    }
}
