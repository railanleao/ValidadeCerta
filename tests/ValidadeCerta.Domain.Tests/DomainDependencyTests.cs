using ValidadeCerta.Domain.Entities;

namespace ValidadeCerta.Domain.Tests;

public class DomainDependencyTests
{
    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Npgsql")]
    public void Domain_does_not_reference_infrastructure_or_web(string forbiddenPrefix)
    {
        var references = typeof(Product).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(references, r => r.Name!.StartsWith(forbiddenPrefix, StringComparison.Ordinal));
    }
}
