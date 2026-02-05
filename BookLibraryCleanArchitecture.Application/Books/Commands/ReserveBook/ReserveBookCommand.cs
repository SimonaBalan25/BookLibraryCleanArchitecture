using BookLibraryCleanArchitecture.Application.Entities.DataTransferObjects;
using CSharpFunctionalExtensions;
using MediatR;


namespace BookLibraryCleanArchitecture.Application.Books.Commands.ReserveBook
{
    public record ReserveBookCommand(int BookId, string AppUserId) : IRequest<Result<bool>>;    
}
