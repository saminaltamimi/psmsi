using System;
using System.Collections.Generic;
using System.IO;
using System.Management.Automation;

namespace PSMSI
{
    [Cmdlet(VerbsCommon.New, "InstallerFile")]
    public class NewInstallerFileCommand : PSCmdlet
    {
        [Parameter()]
        public string Id { get; set; }
        [Parameter(Mandatory = true, ValueFromPipeline = true, Position = 0)]
        public string Source { get; set; }

        /// <summary>
        /// Recursively harvest a directory (issue #11): emit a file component per file and mirror
        /// the sub-directory structure, instead of enumerating every file by hand. The harvested
        /// contents are added into the surrounding Content block.
        /// </summary>
        [Parameter()]
        public SwitchParameter Recurse { get; set; }

        protected override void ProcessRecord()
        {
            var resolved = base.GetUnresolvedProviderPathFromPSPath(Source);

            if (Directory.Exists(resolved))
            {
                if (!Recurse.IsPresent)
                {
                    throw new PSArgumentException(
                        $"'{Source}' is a directory. Use -Recurse to harvest all files and sub-directories from it.");
                }

                foreach (var item in Harvest(resolved))
                {
                    WriteObject(item);
                }
                return;
            }

            if (!MyInvocation.BoundParameters.ContainsKey("Id"))
            {
                Id = "fil" + Guid.NewGuid().ToString("n");
            }

            WriteObject(new Models.File
            {
                Id = Id,
                Source = resolved
            });
        }

        /// <summary>
        /// Builds File models for every file directly in <paramref name="directory"/> and a nested
        /// Directory model (mirroring the source) for each sub-directory.
        /// </summary>
        private static IEnumerable<object> Harvest(string directory)
        {
            foreach (var file in Directory.GetFiles(directory))
            {
                yield return new Models.File
                {
                    Id = "fil" + Guid.NewGuid().ToString("n"),
                    Source = file
                };
            }

            foreach (var sub in Directory.GetDirectories(directory))
            {
                var content = new List<object>();
                foreach (var item in Harvest(sub))
                {
                    content.Add(item);
                }

                yield return new Models.Directory
                {
                    Name = Path.GetFileName(sub),
                    Id = "dir" + Guid.NewGuid().ToString("n"),
                    Content = content
                };
            }
        }
    }
}
