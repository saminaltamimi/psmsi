namespace PSMSI.Models
{
    /// <summary>
    /// An environment variable (or PATH segment) managed through the MSI component model
    /// (issue #3). Emits a WiX <c>Environment</c> element so the change is applied on install
    /// and reverted on uninstall transactionally, instead of via a non-transactional custom action.
    /// </summary>
    public class EnvironmentVariable
    {
        /// <summary>Variable name, e.g. <c>PATH</c> or <c>MYAPP_HOME</c>.</summary>
        public string Name { get; set; }

        /// <summary>Value to set / append / prepend. For PATH use the install dir, e.g. <c>[INSTALLDIR]</c>.</summary>
        public string Value { get; set; }

        /// <summary>set (overwrite), create (set only if absent) or remove.</summary>
        public string Action { get; set; } = "set";

        /// <summary>all (whole value), first (prepend) or last (append). Use first/last for PATH.</summary>
        public string Part { get; set; } = "all";

        /// <summary>True = machine (system) scope; false = current user.</summary>
        public bool System { get; set; }

        /// <summary>When true the variable is left in place on uninstall.</summary>
        public bool Permanent { get; set; }
    }
}
