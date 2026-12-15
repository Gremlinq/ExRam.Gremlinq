using ExRam.Gremlinq.Core;

namespace ExRam.Gremlinq.Providers.Core
{
    internal static class VersionRangeExtensions
    {
        // A copy of Core's VersionRange.LowestIsAtLeast, which is internal to Core: whether the lowest version of the range
        // is at least the version given. The versions are compared as a whole; a missing component counts as 0.
        public static bool LowestIsAtLeast(this VersionRange range, Version version) => (range.Lowest.Major, range.Lowest.Minor, Math.Max(range.Lowest.Build, 0), Math.Max(range.Lowest.Revision, 0))
            .CompareTo((version.Major, version.Minor, Math.Max(version.Build, 0), Math.Max(version.Revision, 0))) >= 0;
    }
}
