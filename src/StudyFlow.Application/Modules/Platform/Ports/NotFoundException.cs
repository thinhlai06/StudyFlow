namespace StudyFlow.Application.Modules.Platform.Ports;

/// <summary>Khong tim thay doi tuong, hoac doi tuong thuoc khong gian khac. Web chuyen thanh ProblemDetails 404; message la thong bao tieng Viet hien cho nguoi dung.</summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException()
    {
    }

    public NotFoundException(string message)
        : base(message)
    {
    }

    public NotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
