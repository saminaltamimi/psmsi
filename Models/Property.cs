namespace PSMSI.Models
{
    /// <summary>
    /// A public MSI property (issue #6) that can be set on the msiexec command line
    /// (<c>msiexec /i app.msi NAME=value</c>) for silent / MECM / Intune deployments. Public
    /// properties are uppercase; <see cref="Secure"/> adds the property to
    /// <c>SecureCustomProperties</c> so it survives into the (elevated) execute sequence.
    /// </summary>
    public class Property
    {
        /// <summary>Uppercase property name (public, command-line settable).</summary>
        public string Name { get; set; }

        /// <summary>Default value used when the property is not supplied on the command line.</summary>
        public string Value { get; set; }

        /// <summary>Add to SecureCustomProperties so it crosses to the server-side execute sequence.</summary>
        public bool Secure { get; set; }
    }
}
