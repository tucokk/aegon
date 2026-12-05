using Aegon.Common.Domain;

namespace Aegon.Common.Application.Exceptions;

public sealed class AegonException : Exception
{
    public AegonException(string requestName, Error? error = default, Exception? innerException = default)
        : base("Application exception", innerException)
    {
        RequestName = requestName;
        Error = error;
    }

    public string RequestName { get; }

    public Error? Error { get; }
}