using Aegon.Common.Domain;
using MediatR;

namespace Aegon.Common.Application.Messaging;

public interface IQuery<TResponse> : IRequest<Result<TResponse>>;