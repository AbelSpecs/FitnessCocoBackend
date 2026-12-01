using InsightCore.Transversal.Common;
using MediatR;

namespace InsightCore.Application.UseCases.Users.Commands.UpdatePreferredLanguageCommand
{
    public sealed record UpdatePreferredLanguageCommand : IRequest<Response<string>>
    {
        public int UserId { get; set; }
        public string? Language { get; set; }
    }
}

