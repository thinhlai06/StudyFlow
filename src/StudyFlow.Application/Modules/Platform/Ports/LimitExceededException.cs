namespace StudyFlow.Application.Modules.Platform.Ports;

/// <summary>Vuot tran tai nguyen cua khong gian (R9). Web chuyen thanh ProblemDetails 422; message la thong bao tieng Viet hien cho nguoi dung.</summary>
public sealed class LimitExceededException : Exception
{
    public LimitExceededException()
    {
    }

    public LimitExceededException(string message)
        : base(message)
    {
    }

    public LimitExceededException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
