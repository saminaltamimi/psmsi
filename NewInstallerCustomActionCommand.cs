using System.Management.Automation;

namespace PSMSI
{
    [Cmdlet(VerbsCommon.New, "InstallerCustomAction")]
    public class NewInstallerCustomActionCommand : PSCmdlet
    {
        [Parameter(Mandatory = true, ParameterSetName = "fileid")]
        public string FileId { get; set; }
        [Parameter]
        public SwitchParameter CheckReturnValue { get; set; }
        [Parameter]
        public SwitchParameter RunOnInstall { get; set; }
        [Parameter]
        public SwitchParameter RunOnUninstall { get; set; }
        [Parameter]
        public string Arguments { get; set; }
        [Parameter]
        public string ScriptArguments { get; set; }

        // --- STIG / constrained-language hardening (issue #9) ---

        /// <summary>
        /// PowerShell execution policy for the deferred action. Defaults to RemoteSigned.
        /// Avoid Bypass on STIG/WDAC-managed hosts; sign your scripts and keep this restrictive.
        /// </summary>
        [Parameter]
        [ValidateSet("Restricted", "AllSigned", "RemoteSigned", "Unrestricted", "Bypass", "Default", "Undefined")]
        public string ExecutionPolicy { get; set; } = "RemoteSigned";

        /// <summary>FileId of a script that reverts this action; schedules a paired rollback action.</summary>
        [Parameter]
        public string RollbackFileId { get; set; }

        /// <summary>Arguments passed to the rollback script.</summary>
        [Parameter]
        public string RollbackScriptArguments { get; set; }

        /// <summary>
        /// Force impersonation of the installing user. Omit to let the generator choose:
        /// system context for elevated/per-machine installs, impersonated for per-user.
        /// </summary>
        [Parameter]
        public SwitchParameter Impersonate { get; set; }

        protected override void ProcessRecord()
        {
            if (ExecutionPolicy == "Bypass")
            {
                WriteWarning("ExecutionPolicy 'Bypass' relaxes code-signing enforcement and is a STIG/WDAC " +
                             "red flag. Prefer 'RemoteSigned' or 'AllSigned' and sign your custom-action scripts.");
            }

            WriteObject(new Models.CustomAction
            {
                FileId = FileId,
                RunOnInstall = RunOnInstall,
                RunOnUninstall = RunOnUninstall,
                CheckReturnValue = CheckReturnValue,
                Arguments = Arguments,
                ScriptArguments = ScriptArguments,
                ExecutionPolicy = ExecutionPolicy,
                RollbackFileId = RollbackFileId,
                RollbackScriptArguments = RollbackScriptArguments,
                Impersonate = MyInvocation.BoundParameters.ContainsKey("Impersonate") ? (bool?)Impersonate.ToBool() : null
            });
        }
    }
}
