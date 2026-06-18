namespace PSMSI.Models
{
    /// <summary>
    /// A Windows service installed and controlled through the MSI component model (issue #2).
    /// Emits a WiX <c>ServiceInstall</c> + <c>ServiceControl</c> in a component that owns the
    /// service executable, so registration and start/stop/remove happen transactionally during
    /// install/uninstall instead of via a non-transactional custom action.
    /// </summary>
    public class Service
    {
        /// <summary>Service (key) name used by the SCM.</summary>
        public string Name { get; set; }

        /// <summary>Friendly display name. Defaults to <see cref="Name"/> when omitted.</summary>
        public string DisplayName { get; set; }

        /// <summary>Optional service description.</summary>
        public string Description { get; set; }

        /// <summary>Path to the service executable that is installed and registered.</summary>
        public string Source { get; set; }

        /// <summary>Id assigned to the underlying File element (auto-generated).</summary>
        public string FileId { get; set; }

        /// <summary>Start type: auto, demand or disabled.</summary>
        public string Start { get; set; } = "auto";

        /// <summary>Run-as account, e.g. <c>LocalSystem</c> or <c>NT AUTHORITY\\NetworkService</c>.</summary>
        public string Account { get; set; }

        /// <summary>Password for <see cref="Account"/> when it is a named user.</summary>
        public string Password { get; set; }

        /// <summary>Command-line arguments passed to the service on start.</summary>
        public string Arguments { get; set; }

        /// <summary>Error handling if the service fails to start: ignore, normal or critical.</summary>
        public string ErrorControl { get; set; } = "normal";

        /// <summary>Names of services this service depends on.</summary>
        public string[] Dependencies { get; set; }

        /// <summary>Whether the service may interact with the desktop.</summary>
        public bool Interactive { get; set; }

        /// <summary>Start the service when the product is installed. Default true.</summary>
        public bool StartOnInstall { get; set; } = true;

        /// <summary>If the SCM cannot register/start the service, fail the install. Default true.</summary>
        public bool Vital { get; set; } = true;
    }
}
