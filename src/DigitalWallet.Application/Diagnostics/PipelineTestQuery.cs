using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using MediatR;

namespace DigitalWallet.Application.Diagnostics;

public sealed record PipelineTestQuery(string Message) : IRequest<string>;

public sealed class PipelineTestQueryValidator : AbstractValidator<PipelineTestQuery>
{
    public PipelineTestQueryValidator()
    {
        RuleFor(x => x.Message)
            .NotEmpty().WithMessage("Mesaj alanı boş olamaz.")
            .MinimumLength(3).WithMessage("Mesaj en az 3 karakter olmalıdır.");
    }
}

public sealed class PipelineTestQueryHandler : IRequestHandler<PipelineTestQuery, string>
{
    public Task<string> Handle(PipelineTestQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult($"MediatR pipeline başarıyla çalıştı: {request.Message}");
    }
}