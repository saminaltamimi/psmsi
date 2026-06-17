using System;

namespace PSMSI.Models
{
    public class CustomAction
    {
        public string Id { get; private set; } = "CA" + Guid.NewGuid().ToString("N");
        public string FileId { get; set; }
        public bool CheckReturnValue { get; set; }
        public bool RunOnInstall { get; set; }
        public bool RunOnUninstall { get; set; }
        public string Arguments { get; set; }
        public string ScriptArguments { get; set; }

        // --- STIG / constrained-language hardening (issue #9) ---

        /// <summary>
        /// PowerShell execution policy passed to the deferred action. Defaults to
        /// <c>RemoteSigned</c> instead of <c>Bypass</c> so the action honours code-signing
        /// requirements. Sign your custom-action scripts (issue #8) and keep this at
        /// RemoteSigned/AllSigned to stay inside WDAC / Constrained Language Mode policy.
        /// </summary>
        public string ExecutionPolicy { get; set; } = "RemoteSigned";

        /// <summary>
        /// FileId of a PowerShell script that undoes the work of this action. When set, a paired
        /// rollback custom action is scheduled immediately before the deferred action so a failed
        /// install is reverted transactionally by Windows Installer.
        /// </summary>
        public string RollbackFileId { get; set; }

        /// <summary>Arguments passed to the rollback script.</summary>
        public string RollbackScriptArguments { get; set; }

        /// <summary>
        /// When true, force the deferred action to impersonate the installing user
        /// (Impersonate="yes"). When false, run in the system context (Impersonate="no").
        /// When null (default), the generator picks: system context for per-machine
        /// (elevated) installs, impersonated for per-user installs.
        /// </summary>
        public bool? Impersonate { get; set; }
    }
}
