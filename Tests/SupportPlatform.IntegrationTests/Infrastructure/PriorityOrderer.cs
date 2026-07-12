using Xunit.Abstractions;
using Xunit.Sdk;

namespace SupportPlatform.IntegrationTests.Infrastructure;

public sealed class PriorityOrderer : ITestCaseOrderer
{
    public IEnumerable<TTestCase> OrderTestCases<TTestCase>(IEnumerable<TTestCase> testCases)
        where TTestCase : ITestCase
    {
        var sorted = new SortedDictionary<int, List<TTestCase>>();
        foreach (var testCase in testCases)
        {
            var priority = int.MaxValue;

            var attribute = testCase.TestMethod.Method
                .GetCustomAttributes(typeof(PriorityAttribute).AssemblyQualifiedName)
                .FirstOrDefault();

            if (attribute is not null)
            {
                priority = attribute.GetNamedArgument<int>(nameof(PriorityAttribute.Priority));
            }

            if (!sorted.TryGetValue(priority, out var list))
            {
                list = new List<TTestCase>();
                sorted[priority] = list;
            }

            list.Add(testCase);
        }

        foreach (var list in sorted.Values)
        {
            foreach (var testCase in list)
            {
                yield return testCase;
            }
        }
    }
}
