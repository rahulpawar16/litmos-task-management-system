using TaskManagement.Application.Common.Exceptions;

namespace TaskManagement.UnitTests.Application;

public class ValidationExceptionTests
{
    [Fact]
    public void Constructor_WithFieldAndMessage_ExposesFieldErrors()
    {
        var ex = new ValidationException("title", "Title is required.");

        Assert.Equal(["Title is required."], ex.Errors["title"]);
    }
}
