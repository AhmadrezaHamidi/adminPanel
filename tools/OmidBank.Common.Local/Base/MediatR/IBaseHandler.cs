using MediatR;

namespace OmidBank.Common.Base.MediatR;

public interface IBaseHandler<in TRequest, TResponse> : IRequestHandler<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
}
