namespace StudyFlow.Application.Modules.Platform.Ports;

/// <summary>Xung dot voi du lieu hien co (vi du trung ten). Web chuyen thanh ProblemDetails 409; message la thong bao tieng Viet hien cho nguoi dung.</summary>
public sealed class ConflictException : Exception
{
    public ConflictException()
    {
    }

    public ConflictException(string message)
        : base(message)
    {
    }

    public ConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
