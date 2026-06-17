namespace PSMSI.Models
{
    /// <summary>
    /// A Windows Firewall rule opened during install and removed on uninstall (issue #4). Emits a
    /// WiX <c>fw:FirewallException</c> (WixFirewallExtension). The pinned WiX v3 firewall extension
    /// authors inbound rules only; outbound rules require WiX v4.
    /// </summary>
    public class FirewallException
    {
        /// <summary>Rule display name shown in Windows Firewall.</summary>
        public string Name { get; set; }

        /// <summary>Port to open (omit when scoping to a program instead).</summary>
        public string Port { get; set; }

        /// <summary>tcp or udp.</summary>
        public string Protocol { get; set; }

        /// <summary>Path to the program the rule applies to (omit when scoping to a port).</summary>
        public string Program { get; set; }

        /// <summary>any or localSubnet.</summary>
        public string Scope { get; set; } = "any";

        /// <summary>Firewall profile: all, domain, private or public.</summary>
        public string Profile { get; set; } = "all";

        /// <summary>Continue the install if the rule cannot be created.</summary>
        public bool IgnoreFailure { get; set; }
    }
}
