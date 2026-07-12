namespace SupportPlatform.IntegrationTests.Infrastructure;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class PriorityAttribute : Attribute
{
    public int Priority { get; }

    public PriorityAttribute(int priority)
    {
        Priority = priority;
    }
}
