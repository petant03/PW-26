using Crm.Models;

namespace Crm.Tests.Models;

public class ServiceResultTests
{
    [Fact]
    public void Ok_HasValueAndNoError()
    {
        var result = ServiceResult<int>.Ok(42);
        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Fail_HasErrorAndValueThrows()
    {
        var result = ServiceResult<int>.Fail(ErrorCode.NotFound, "missing");
        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorCode.NotFound, result.Error!.Code);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void NonGeneric_OkAndFail()
    {
        Assert.True(ServiceResult.Ok().IsSuccess);
        Assert.Equal("boom", ServiceResult.Fail(ErrorCode.ValidationError, "boom").Error!.Message);
    }

    [Theory]
    [InlineData(ErrorCode.NotFound, "NOT_FOUND")]
    [InlineData(ErrorCode.ValidationError, "VALIDATION_ERROR")]
    [InlineData(ErrorCode.TechnicianUnavailable, "TECHNICIAN_UNAVAILABLE")]
    [InlineData(ErrorCode.SkillMismatch, "SKILL_MISMATCH")]
    [InlineData(ErrorCode.ExpirationDateExceeded, "EXPIRATION_DATE_EXCEEDED")]
    [InlineData(ErrorCode.ContractExpired, "CONTRACT_EXPIRED")]
    [InlineData(ErrorCode.InvalidStatusTransition, "INVALID_STATUS_TRANSITION")]
    public void ToWireCode_IsUpperSnakeCase(ErrorCode code, string expected) =>
        Assert.Equal(expected, code.ToWireCode());
}
