

using CSharpFunctionalExtensions;
using MediatR;

namespace BookLibraryCleanArchitecture.Application.Books.Commands.ReturnBook
{
    public record ReturnBookCommand(int BookId, string AppUserId) : IRequest<Result<bool>>;

}
