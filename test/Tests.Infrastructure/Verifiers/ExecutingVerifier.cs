using System.Runtime.CompilerServices;

using ExRam.Gremlinq.Core;
using ExRam.Gremlinq.Core.Execution;

namespace ExRam.Gremlinq.Tests.Infrastructure
{
    public class ExecutingVerifier : GremlinQueryVerifier
    {
        public ExecutingVerifier([CallerFilePath] string sourceFile = "") : base(sourceFile)
        {
        }

        public override SettingsTask Verify<TElement>(IGremlinQueryBase<TElement> query) => InnerVerify(Execute(query));

        protected override SettingsTask ModifySettingsTask(SettingsTask task) => base
            .ModifySettingsTask(task)
            .DontScrubDateTimes()
            .DontIgnoreEmptyCollections()
            .DontScrubGuids()
            .ScrubGuidsWithConstant()
            .IgnoreStackTrace()
            .IgnoreMember("stackTrace");

        private static async Task<object> Execute<TElement>(IGremlinQueryBase<TElement> query)
        {
            try
            {
                var array = await query
                    .ToAsyncEnumerable()
                    .ToArrayAsync();

                // The runtime lets an sbyte[] pass for a byte[], which Verify writes as a binary file. Boxed, the numbers stay readable.
                return array is sbyte[] sbytes
                    ? sbytes.Cast<object>().ToArray()
                    : array;
            }
            catch (GremlinQueryExecutionException ex)
            {
                return ex;
            }
        }
    }
}
