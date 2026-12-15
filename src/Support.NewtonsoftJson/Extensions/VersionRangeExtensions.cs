using ExRam.Gremlinq.Core;

namespace ExRam.Gremlinq.Support.NewtonsoftJson
{
    internal static class VersionRangeExtensions
    {
        // A copy of Core's VersionRange.HighestIsAtLeast, which is internal to Core: whether the highest version of the range
        // is at least the version given. The versions are compared as a whole; a missing component counts as 0.
        public static bool HighestIsAtLeast(this VersionRange range, Version version) => (range.Highest.Major, range.Highest.Minor, Math.Max(range.Highest.Build, 0), Math.Max(range.Highest.Revision, 0))
            .CompareTo((version.Major, version.Minor, Math.Max(version.Build, 0), Math.Max(version.Revision, 0))) >= 0;
    }
}
