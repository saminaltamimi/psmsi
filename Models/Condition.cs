namespace PSMSI.Models
{
    /// <summary>
    /// A launch condition (issue #5). Emits a top-level WiX <c>Condition</c> so the install is
    /// blocked up front — before any change is made — when the environment is unsupported, with a
    /// clear message instead of a partway transaction failure.
    /// </summary>
    public class Condition
    {
        /// <summary>The condition that MUST be true for the install to proceed (WiX/MSI expression).</summary>
        public string Expression { get; set; }

        /// <summary>Message shown to the user when the condition is not met.</summary>
        public string Message { get; set; }
    }
}
